//! Measure allocations on the caller's thread only. The socket worker is separate.
use meme_duel_lan::{lan_close, lan_open, lan_poll, lan_release, lan_running};
use std::alloc::{GlobalAlloc, Layout, System};
use std::cell::Cell;
use std::ffi::{CStr, CString};
use std::io::{Read, Write};
use std::net::{Ipv4Addr, TcpStream};
use std::thread;
use std::time::{Duration, Instant};

struct Instrument;
thread_local! {static ALLOCS:Cell<usize>=const{Cell::new(0)};}
#[global_allocator]
static CHECK: Instrument = Instrument;

// Forward to System unchanged. Counting uses const TLS, never a heap or a lock.
unsafe impl GlobalAlloc for Instrument {
    unsafe fn alloc(&self, l: Layout) -> *mut u8 {
        let _ = ALLOCS.try_with(|n| n.set(n.get().wrapping_add(1)));
        unsafe { System.alloc(l) }
    }
    unsafe fn dealloc(&self, p: *mut u8, l: Layout) {
        unsafe { System.dealloc(p, l) }
    }
}

fn wait_idle() {
    let end = Instant::now() + Duration::from_secs(2);
    while lan_running() != 0 && Instant::now() < end {
        thread::sleep(Duration::from_millis(2));
    }
    assert_eq!(lan_running(), 0);
}

#[test]
fn empty_poll_does_not_allocate_and_stalled_handshake_cannot_hold_shutdown() {
    let req = CString::new(r#"{"op":"host","ip":"127.0.0.1","deck":"meo"}"#).unwrap();
    let id = unsafe { lan_open(req.as_ptr()) };
    assert_ne!(id, 0);
    let end = Instant::now() + Duration::from_secs(4);
    let port = loop {
        let p = lan_poll(id);
        if p.is_null() {
            assert!(Instant::now() < end);
            thread::sleep(Duration::from_millis(1));
            continue;
        }
        let msg = unsafe {
            let data = serde_json::from_slice::<serde_json::Value>(CStr::from_ptr(p).to_bytes());
            lan_release(p);
            data.unwrap()
        };
        break msg["port"].as_u64().unwrap() as u16;
    };
    ALLOCS.with(|n| n.set(0));
    for _ in 0..10000 {
        assert!(lan_poll(id).is_null());
    }
    assert_eq!(ALLOCS.with(Cell::get), 0);
    let mut peer = TcpStream::connect((Ipv4Addr::LOCALHOST, port)).unwrap();
    peer.set_read_timeout(Some(Duration::from_secs(2))).unwrap();
    peer.read_exact(&mut [0; 7]).unwrap();
    peer.write_all(&[0]).unwrap();
    let start = Instant::now();
    lan_close(id);
    assert!(start.elapsed() < Duration::from_millis(250));
    wait_idle();
    assert!(lan_poll(id).is_null());
    for _ in 0..10 {
        let sessions: Vec<_> = (0..4).map(|_| unsafe { lan_open(req.as_ptr()) }).collect();
        assert!(sessions.iter().all(|&n| n != 0));
        assert_eq!(unsafe { lan_open(req.as_ptr()) }, 0);
        for client in sessions {
            lan_close(client);
        }
        wait_idle();
    }
}
