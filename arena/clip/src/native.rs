//! Unity can report seconds rounded to a nominal frame interval for a VFR
//! movie on Windows. Read the selected sample from the same bytes instead.
//! Only requested while paused, never in a render loop or for continuous play.
use crate::{clip_time, nv12::Picture, orientation};
use std::{
    ptr, slice,
    time::{Duration, Instant},
};
use windows::{
    core::{Result, GUID},
    Win32::{
        Media::MediaFoundation::*,
        System::Com::{
            CoInitializeEx, CoUninitialize, StructuredStorage::PROPVARIANT, COINIT_MULTITHREADED,
        },
        UI::Shell::SHCreateMemStream,
    },
};

const VIDEO: u32 = MF_SOURCE_READER_FIRST_VIDEO_STREAM.0 as u32;
struct Apartment;
impl Drop for Apartment {
    fn drop(&mut self) {
        unsafe { CoUninitialize() }
    }
}
struct Foundation;
impl Drop for Foundation {
    fn drop(&mut self) {
        unsafe {
            let _ = MFShutdown();
        }
    }
}
struct Locked<'a>(&'a IMFMediaBuffer);
impl Drop for Locked<'_> {
    fn drop(&mut self) {
        unsafe {
            let _ = self.0.Unlock();
        }
    }
}

unsafe fn copy(sample: &IMFSample, image: Picture, rgba: &mut [u8]) -> Result<bool> {
    let buffer = sample.ConvertToContiguousBuffer()?;
    let mut len = 0;
    let mut src = ptr::null_mut();
    buffer.Lock(&mut src, None, Some(&mut len))?;
    let _locked = Locked(&buffer);
    if src.is_null() || len == 0 || len > 4096 * 2048 * 3 / 2 {
        return Ok(false);
    }
    // The buffer remains locked for the lifetime of this borrow.
    Ok(image.copy(slice::from_raw_parts(src, len as usize), rgba))
}

unsafe fn read(reader: &IMFSourceReader, initial: bool) -> Result<Option<(i64, IMFSample)>> {
    for _ in 0..8 {
        let mut sample = None;
        let mut flags = 0;
        let mut time = 0;
        reader.ReadSample(
            VIDEO,
            0,
            None,
            Some(&mut flags),
            Some(&mut time),
            Some(&mut sample),
        )?;
        if flags
            & (MF_SOURCE_READERF_ERROR.0
                | if initial {
                    0
                } else {
                    MF_SOURCE_READERF_CURRENTMEDIATYPECHANGED.0
                }
                | MF_SOURCE_READERF_NATIVEMEDIATYPECHANGED.0) as u32
            != 0
        {
            return Ok(None);
        }
        if let Some(pic) = sample {
            return Ok(Some((time, pic)));
        }
        if flags & MF_SOURCE_READERF_ENDOFSTREAM.0 as u32 != 0 {
            return Ok(None);
        }
    }
    Ok(None)
}

unsafe fn decode(data: &[u8], us: i64, w: u32, h: u32, rgba: &mut [u8]) -> Result<bool> {
    CoInitializeEx(None, COINIT_MULTITHREADED).ok()?;
    let _com = Apartment;
    MFStartup(MF_VERSION, MFSTARTUP_NOSOCKET)?;
    let _mf = Foundation;
    let Some(raw) = SHCreateMemStream(Some(data)) else {
        return Ok(false);
    };
    let stream = MFCreateMFByteStreamOnStream(&raw)?;
    let reader = MFCreateSourceReaderFromByteStream(&stream, None)?;
    reader.SetStreamSelection(MF_SOURCE_READER_ALL_STREAMS.0 as u32, false)?;
    reader.SetStreamSelection(VIDEO, true)?;
    let source = reader.GetNativeMediaType(VIDEO, 0)?;
    let shape = (u64::from(w) << 32) | u64::from(h);
    // Request native, unprocessed NV12. MF describes the coded rotation,
    // whereas tkhd describes presentation. Leave both pixels and dimensions
    // in coded order for the same GUI transform used during live playback.
    let coded = source.GetUINT32(&MF_MT_VIDEO_ROTATION).unwrap_or(0);
    if source.GetUINT64(&MF_MT_FRAME_SIZE)? != shape
        || source.GetGUID(&MF_MT_SUBTYPE)? != MFVideoFormat_H264
        || !orientation::compatible(orientation::rotation(data), coded)
    {
        return Ok(false);
    }
    let format = MFCreateMediaType()?;
    format.SetGUID(&MF_MT_MAJOR_TYPE, &MFMediaType_Video)?;
    format.SetGUID(&MF_MT_SUBTYPE, &MFVideoFormat_NV12)?;
    reader.SetCurrentMediaType(VIDEO, None, &format)?;
    // The first decoded sample reports the actual stride and colour space.
    let Some((base, first)) = read(&reader, true)? else {
        return Ok(false);
    };
    let out = reader.GetCurrentMediaType(VIDEO)?;
    if out.GetGUID(&MF_MT_SUBTYPE)? != MFVideoFormat_NV12 {
        return Ok(false);
    }
    let storage = out.GetUINT64(&MF_MT_FRAME_SIZE)?;
    if storage != shape {
        // Decoder storage can be rounded up to the next macroblock.
        // Accept only a top-left MFVideoArea matching the original frame.
        let mut area = [0u8; 16];
        let mut used = 0;
        out.GetBlob(&MF_MT_MINIMUM_DISPLAY_APERTURE, &mut area, Some(&mut used))?;
        if used != 16
            || area[..8] != [0; 8]
            || area[8..12] != w.to_le_bytes()
            || area[12..] != h.to_le_bytes()
            || !(w..=w.next_multiple_of(32)).contains(&((storage >> 32) as u32))
            || !(h..=h.next_multiple_of(32)).contains(&(storage as u32))
        {
            return Ok(false);
        }
    }
    let attr = |key: &GUID| {
        out.GetUINT32(key)
            .or_else(|_| source.GetUINT32(key))
            .unwrap_or_default()
    };
    let hd = match attr(&MF_MT_YUV_MATRIX) {
        0 => w.max(h) >= 1280,
        1 => true,
        2 => false,
        _ => return Ok(false),
    };
    let full = match attr(&MF_MT_VIDEO_NOMINAL_RANGE) {
        0 | 2 => false,
        1 => true,
        _ => return Ok(false),
    };
    let image = Picture {
        width: w as usize,
        height: h as usize,
        pitch: out.GetUINT32(&MF_MT_DEFAULT_STRIDE).unwrap_or(w) as usize,
        hd,
        full,
    };
    // Media Foundation sometimes includes the AVC composition delay in
    // sample timestamps, even though SetCurrentPosition expects movie time.
    if us == 0 {
        return copy(&first, image, rgba);
    }
    drop(first);
    if !(0..=100_000_000).contains(&base) {
        return Ok(false);
    }
    let desired = base + us * 10;
    let seek = PROPVARIANT::from((us * 10 - 1000).max(0));
    reader.SetCurrentPosition(&GUID::zeroed(), &seek)?;
    let started = Instant::now();
    // Seeking gives a nearby keyframe. Discard pre-roll up to the selected
    // presentation time. Reject a different picture, including a late seek.
    for _ in 0..600 {
        if started.elapsed() > Duration::from_millis(1800) {
            break;
        }
        let Some((at, sample)) = read(&reader, false)? else {
            break;
        };
        if at < desired - 100 {
            continue;
        }
        if at > desired + 100 {
            break;
        }
        return copy(&sample, image, rgba);
    }
    Ok(false)
}

/// Read a single, exact user-selected picture. No file name crosses the ABI.
/// A zero result leaves the caller free to use the ordinary video backend.
///
/// # Safety
/// Input covers size readable bytes. Output covers width*height*4 writable
/// bytes. Both buffers must remain valid and disjoint until return.
#[no_mangle]
pub unsafe extern "C" fn md_clip_frame(
    src: *const u8,
    size: usize,
    us: i64,
    width: u32,
    height: u32,
    output: *mut u8,
    capacity: usize,
) -> i32 {
    if src.is_null()
        || output.is_null()
        || !(16..=clip_time::MAX_BYTES).contains(&size)
        || !(2..=1920).contains(&width)
        || !(2..=1920).contains(&height)
        || width * height > 1920 * 1080
        || capacity < (width * height * 4) as usize
        || !(0..=86_400_000_000).contains(&us)
    {
        return 0;
    }
    std::panic::catch_unwind(|| {
        let bytes = unsafe { slice::from_raw_parts(src, size) };
        let Some(points) = clip_time::frame_pts_us(bytes, 108_000) else {
            return 0;
        };
        if points[..points.len() - 1].binary_search(&us).is_err() {
            return 0;
        }
        let rgba = unsafe { slice::from_raw_parts_mut(output, (width * height * 4) as usize) };
        i32::from(unsafe { decode(bytes, us, width, height, rgba) }.unwrap_or(false))
    })
    .unwrap_or(0)
}
