//! Local X1 video timing and optional still-frame access. A separate plugin
//! keeps the game and album usable on Windows without Media Foundation.
mod clip_time;
#[cfg(windows)]
mod native;
#[cfg(any(windows, test))]
mod nv12;
use std::{ptr, slice};

/// Copies a VFR timeline to the caller's buffer, in presentation order.
/// For n frames the caller must reserve n+1 entries. The last entry is the
/// duration. Times are microseconds from zero. Returns n up to 108000, or zero
/// without touching the buffer for CFR, invalid input or insufficient space.
///
/// # Safety
/// `src` covers `size` readable bytes. `us_out` covers `capacity` aligned, writable
/// i64 elements. The two buffers must not overlap.
#[no_mangle]
pub unsafe extern "C" fn md_frame_pts(
    src: *const u8,
    size: usize,
    us_out: *mut i64,
    capacity: usize,
) -> i32 {
    if src.is_null()
        || !(16..=clip_time::MAX_BYTES).contains(&size)
        || us_out.is_null()
        || !us_out.is_aligned()
        || capacity < 4
    {
        return 0;
    }
    let result = std::panic::catch_unwind(|| {
        clip_time::frame_pts_us(unsafe { slice::from_raw_parts(src, size) }, capacity - 1)
    });
    let Ok(Some(times)) = result else {
        return 0;
    };
    if times.len() > capacity {
        return 0;
    }
    unsafe { ptr::copy_nonoverlapping(times.as_ptr(), us_out, times.len()) };
    (times.len() - 1) as i32
}
