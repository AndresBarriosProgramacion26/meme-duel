//! An instance accepts exactly one configuration. Only these buffers cross
//! the boundary. The caller must refresh memory.buffer after allocating calls.
use crate::{request, MAX_INPUT};
use std::cell::RefCell;

#[derive(Default)]
struct Buffers {
    input: Vec<u8>,
    output: String,
    used: bool,
}

thread_local! {
    static SCRATCH: RefCell<Buffers> = RefCell::new(Buffers::default());
}

#[no_mangle]
pub extern "C" fn sim_input(size: u32) -> u32 {
    SCRATCH.with_borrow_mut(|b| {
        b.input.clear();
        b.output.clear();
        let size = size as usize;
        if b.used || !(1..=MAX_INPUT).contains(&size) {
            return 0;
        }
        b.input.resize(size, 0);
        b.input.as_mut_ptr() as u32
    })
}

#[no_mangle]
pub extern "C" fn sim_run() -> u32 {
    SCRATCH.with_borrow_mut(|b| {
        b.output = request(&b.input);
        b.used = true;
        b.input.clear();
        b.output.as_ptr() as u32
    })
}

#[no_mangle]
pub extern "C" fn sim_size() -> u32 {
    SCRATCH.with_borrow(|b| b.output.len() as u32)
}
