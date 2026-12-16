//! Bounded decoder used by the card framing room. No file paths or UI state cross the ABI.
//! The rules engine does not depend on this module.
use image::{DynamicImage, ImageDecoder, ImageReader, Limits};
use std::{io::Cursor, ptr, slice};

const MAX_BYTES: usize = 32 * 1024 * 1024;
const MAX_EDGE: u32 = 12000;
const MAX_PIXELS: u64 = 32_000_000;

// The resize filter operates on samples independently. Premultiply first so that
// arbitrary RGB hidden behind transparent PNG/WebP pixels cannot bleed into a proxy.
fn proxy(pic: DynamicImage, edge: u32) -> image::RgbaImage {
    if pic.width().max(pic.height()) <= edge {
        return pic.into_rgba8();
    }
    let filter = image::imageops::FilterType::Lanczos3;
    if !pic.color().has_alpha() {
        return pic.resize(edge, edge, filter).into_rgba8();
    }
    let mut pixels = pic.into_rgba8();
    for px in pixels.pixels_mut() {
        let a = u32::from(px[3]);
        for channel in &mut px.0[..3] {
            *channel = ((u32::from(*channel) * a + 127) / 255) as u8;
        }
    }
    let mut small = DynamicImage::ImageRgba8(pixels)
        .resize(edge, edge, filter)
        .into_rgba8();
    for px in small.pixels_mut() {
        let a = u32::from(px[3]);
        for channel in &mut px.0[..3] {
            *channel = (u32::from(*channel) * 255 + a / 2)
                .checked_div(a)
                .unwrap_or(0)
                .min(255) as u8;
        }
    }
    small
}

fn decode(bytes: &[u8]) -> Result<image::RgbaImage, i32> {
    if bytes.is_empty() || bytes.len() > MAX_BYTES {
        return Err(1);
    }
    let mut reader = ImageReader::new(Cursor::new(bytes))
        .with_guessed_format()
        .map_err(|_| 2)?;
    let mut limits = Limits::default();
    limits.max_image_width = Some(MAX_EDGE);
    limits.max_image_height = Some(MAX_EDGE);
    limits.max_alloc = Some(224 * 1024 * 1024);
    reader.limits(limits);
    let mut decoder = reader.into_decoder().map_err(|_| 2)?;
    let (w, h) = decoder.dimensions();
    if w == 0
        || h == 0
        || u64::from(w) * u64::from(h) > MAX_PIXELS
        || decoder.total_bytes() > 192 * 1024 * 1024
    {
        return Err(3);
    }
    let orientation = decoder.orientation().ok();
    let mut pic = DynamicImage::from_decoder(decoder).map_err(|_| 2)?;
    if let Some(o) = orientation {
        pic.apply_orientation(o);
    }
    // Keep a copy of the complete source file in the save directory. Only limit the GPU proxy.
    let mut pixels = proxy(pic, 4096);
    image::imageops::flip_vertical_in_place(&mut pixels);
    Ok(pixels)
}

/// Decodes an in-memory PNG, WebP or JPEG into bottom-up straight RGBA for a Unity Texture2D.
/// Returns 0 on success, otherwise an error number. The caller must release the output once.
///
/// # Safety
/// `src` covers `size` readable bytes. The three out pointers must be distinct, aligned and writable.
#[no_mangle]
pub unsafe extern "C" fn md_decode(
    src: *const u8,
    size: usize,
    w: *mut u32,
    h: *mut u32,
    pixels: *mut *mut u8,
) -> i32 {
    if src.is_null()
        || w.is_null()
        || h.is_null()
        || pixels.is_null()
        || size == 0
        || size > MAX_BYTES
    {
        return 1;
    }
    unsafe {
        *pixels = ptr::null_mut();
        *w = 0;
        *h = 0;
    }
    let result = std::panic::catch_unwind(|| decode(unsafe { slice::from_raw_parts(src, size) }));
    match result {
        Ok(Ok(img)) => {
            let (x, y) = img.dimensions();
            let raw = img.into_raw().into_boxed_slice();
            unsafe {
                *w = x;
                *h = y;
                *pixels = Box::into_raw(raw).cast::<u8>();
            }
            0
        }
        Ok(Err(code)) => code,
        Err(_) => 4,
    }
}

/// # Safety
/// `ptr` must be null or the unmodified buffer from a successful `md_decode` with its matching
/// width and height. Once released it must never be accessed or released again.
#[no_mangle]
pub unsafe extern "C" fn md_pixels_release(ptr: *mut u8, w: u32, h: u32) {
    if !ptr.is_null() {
        let slice = ptr::slice_from_raw_parts_mut(ptr, (w as usize) * (h as usize) * 4);
        unsafe {
            drop(Box::from_raw(slice));
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use image::{ImageFormat, RgbaImage};
    #[test]
    fn malformed_and_excessive_files_fail_closed() {
        assert!(decode(b"").is_err());
        assert!(decode(b"\x89PNG").is_err());
        assert!(decode(b"GIF89a").is_err());
        let mut w = 0;
        let mut h = 0;
        let mut data = ptr::null_mut();
        unsafe {
            assert_eq!(
                md_decode(b"a".as_ptr(), MAX_BYTES + 1, &mut w, &mut h, &mut data),
                1
            );
            assert!(data.is_null());
            md_pixels_release(data, w, h);
        }
    }
    #[test]
    fn proxy_ignores_hidden_color() {
        let render = |rgb| {
            proxy(
                DynamicImage::ImageRgba8(RgbaImage::from_fn(300, 171, |x, _| {
                    if x < 123 {
                        image::Rgba([rgb, 0, rgb, 0])
                    } else {
                        image::Rgba([4, 182, 128, 255])
                    }
                })),
                100,
            )
        };
        let a = render(0);
        assert_eq!(a.dimensions(), (100, 57));
        assert_eq!(a, render(255));
        assert_eq!(a.get_pixel(88, 30).0, [4, 182, 128, 255]);
    }
    #[test]
    fn all_formats_keep_their_aspect_and_orientation() {
        for fmt in [ImageFormat::Png, ImageFormat::WebP, ImageFormat::Jpeg] {
            let source = RgbaImage::from_fn(18, 34, |_, y| {
                if y < 16 {
                    image::Rgba([255, 0, 0, 255])
                } else {
                    image::Rgba([0, 0, 255, 255])
                }
            });
            let mut bytes = Cursor::new(Vec::new());
            DynamicImage::ImageRgba8(source)
                .write_to(&mut bytes, fmt)
                .unwrap();
            let b = bytes.into_inner();
            let (mut w, mut h, mut p) = (0, 0, ptr::null_mut());
            unsafe {
                assert_eq!(md_decode(b.as_ptr(), b.len(), &mut w, &mut h, &mut p), 0);
                assert_eq!((w, h), (18, 34));
                assert!(*p.add(2) > 245);
                assert!(*p.add(4 * 18 * 33) > 245);
                md_pixels_release(p, w, h);
            }
        }
    }
}
