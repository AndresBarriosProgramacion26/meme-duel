//! Two-player, private-IPv4 transport over an authenticated Noise channel.
//! The authoritative room lives on the host. All network work runs on a bounded
//! number of cancellable workers. See README.md for the C ABI and the trust model.
mod duel;
mod network;
mod play;
mod protocol;
mod readiness;
mod session;
mod wire;

pub use session::{running, Session};
use std::ffi::{c_char, CString};
use std::sync::Mutex;

#[derive(Default)]
struct Handles {
    next: u32,
    items: Vec<(u32, Session)>,
}

impl Handles {
    fn insert(&mut self, session: Session) -> u32 {
        if self.items.len() >= session::CLIENTS {
            return 0;
        }
        loop {
            self.next = self.next.wrapping_add(1).max(1);
            if !self.items.iter().any(|(id, _)| *id == self.next) {
                break;
            }
        }
        self.items.push((self.next, session));
        self.next
    }
    fn get(&mut self, id: u32) -> Option<&mut Session> {
        self.items
            .iter_mut()
            .find(|(n, _)| *n == id)
            .map(|(_, s)| s)
    }
}
fn handles() -> std::sync::MutexGuard<'static, Handles> {
    static ALL: Mutex<Handles> = Mutex::new(Handles {
        next: 0,
        items: Vec::new(),
    });
    ALL.lock().unwrap_or_else(|e| e.into_inner())
}

// Inspect at most INPUT_LIMIT + 1 accessible bytes, including the NUL terminator.
unsafe fn input<'a>(ptr: *const c_char) -> Option<&'a str> {
    if ptr.is_null() {
        return None;
    }
    let raw = ptr.cast::<u8>();
    for n in 0..=protocol::INPUT_LIMIT {
        if unsafe { raw.add(n).read() } == 0 {
            return std::str::from_utf8(unsafe { std::slice::from_raw_parts(raw, n) }).ok();
        }
    }
    None
}

/// Check the exact UTF-8 response to the core DLL's library request locally.
/// Returns a 32-bit display label on success or -1 on failure. Does not start
/// a session, retain the bytes or send them over the network.
/// # Safety
/// `library` must be readable for `length` bytes, excluding any NUL terminator.
#[no_mangle]
pub unsafe extern "C" fn lan_local_version(library: *const u8, length: i32) -> i64 {
    if library.is_null() || length <= 0 {
        return -1;
    }
    std::panic::catch_unwind(|| {
        let bytes = unsafe { std::slice::from_raw_parts(library, length as usize) };
        protocol::Version::local().local_label(bytes).map(i64::from)
    })
    .ok()
    .flatten()
    .unwrap_or(-1)
}

/// Returns a nonzero session handle, or 0 for invalid input or no available slot.
/// # Safety
/// The input must be a readable NUL-terminated UTF-8 string for this call.
#[no_mangle]
pub unsafe extern "C" fn lan_open(ptr: *const c_char) -> u32 {
    std::panic::catch_unwind(|| {
        let mut all = handles();
        if all.items.len() >= session::CLIENTS {
            return 0;
        }
        let Some(s) = unsafe { input(ptr) }.and_then(Session::open) else {
            return 0;
        };
        all.insert(s)
    })
    .unwrap_or(0)
}

/// Returns 1 if queued. A successful enqueue is not a move acknowledgement.
/// # Safety
/// The input must be a readable NUL-terminated UTF-8 string for this call.
#[no_mangle]
pub unsafe extern "C" fn lan_send(id: u32, ptr: *const c_char) -> i32 {
    std::panic::catch_unwind(|| {
        let Some(json) = (unsafe { input(ptr) }) else {
            return 0;
        };
        i32::from(handles().get(id).is_some_and(|s| s.send(json)))
    })
    .unwrap_or(0)
}

/// One owned NUL-terminated UTF-8 event or null. Free only with lan_release.
#[no_mangle]
pub extern "C" fn lan_poll(id: u32) -> *mut c_char {
    std::panic::catch_unwind(|| {
        handles()
            .get(id)
            .and_then(Session::poll)
            .map_or(std::ptr::null_mut(), CString::into_raw)
    })
    .unwrap_or(std::ptr::null_mut())
}

/// # Safety
/// Pass null or a live, unmodified event from lan_poll exactly once.
#[no_mangle]
pub unsafe extern "C" fn lan_release(p: *mut c_char) {
    if !p.is_null() {
        drop(unsafe { CString::from_raw(p) })
    }
}

/// Cancel without waiting for a peer, timeout, or join. Closing twice is harmless.
#[no_mangle]
pub extern "C" fn lan_close(id: u32) {
    let _ = std::panic::catch_unwind(|| {
        let mut all = handles();
        if let Some(i) = all.items.iter().position(|(n, _)| *n == id) {
            let old = all.items.swap_remove(i);
            drop(all);
            drop(old);
        }
    });
}

/// Number of live workers, including those finishing a cancellation.
#[no_mangle]
pub extern "C" fn lan_running() -> u32 {
    running() as u32
}

#[cfg(test)]
#[test]
fn local_version_rejects_mixed_installations_without_opening_a_room() {
    let mut library = serde_json::to_vec(meme_duel_core::catalog()).unwrap();
    let check = |bytes: &[u8]| unsafe {
        lan_local_version(bytes.as_ptr(), i32::try_from(bytes.len()).unwrap())
    };
    let label = check(&library);
    assert!(u32::try_from(label).is_ok());
    assert_eq!(check(&library), label);
    // The same number of cards and a changed ASCII card ID still parse.
    let pos = library.windows(6).position(|s| s == b"\"id\":\"").unwrap() + 6;
    assert!(library[pos].is_ascii_alphanumeric());
    library[pos] = b'a' + u8::from(library[pos] == b'a');
    assert_eq!(check(&library), -1);
    unsafe {
        assert_eq!(lan_local_version(std::ptr::null(), 1), -1);
        assert_eq!(lan_local_version(library.as_ptr(), 0), -1);
        assert_eq!(lan_local_version(library.as_ptr(), -1), -1);
    }
}
