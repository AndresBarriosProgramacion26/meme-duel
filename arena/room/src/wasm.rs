//! The worker writes exactly the requested bytes and reads exactly room_size()
//! bytes. Refresh the JS views into memory after each allocating call. No frees.
use crate::{Room, MAX_INPUT};
use std::cell::RefCell;

#[derive(Default)]
struct Buffers {
    room: Room,
    input: Vec<u8>,
    output: String,
}

thread_local! {
    static BUFFERS: RefCell<Buffers> = RefCell::new(Buffers::default());
}

/// Returns zero for an invalid size. Any previous output is invalidated.
#[no_mangle]
pub extern "C" fn room_input(size: u32) -> u32 {
    BUFFERS.with_borrow_mut(|b| {
        b.output.clear();
        b.input.clear();
        let size = size as usize;
        if size == 0 || size > MAX_INPUT {
            return 0;
        }
        b.input.resize(size, 0);
        b.input.as_mut_ptr() as u32
    })
}

/// Consumes the input exactly once. The response is valid until the next call
/// to room_input or room_run, including when it contains a JSON error.
#[no_mangle]
pub extern "C" fn room_run() -> u32 {
    BUFFERS.with_borrow_mut(|b| {
        b.output = b.room.request(&b.input);
        b.input.clear();
        b.output.as_ptr() as u32
    })
}

#[no_mangle]
pub extern "C" fn room_size() -> u32 {
    BUFFERS.with_borrow(|b| b.output.len() as u32)
}
