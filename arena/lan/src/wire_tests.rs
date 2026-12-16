use super::*;
use std::net::{Ipv4Addr, TcpListener};
use std::sync::mpsc;
use std::thread;

fn listener() -> TcpListener {
    TcpListener::bind((Ipv4Addr::LOCALHOST, 0)).unwrap()
}

fn pair(resume: bool) -> (Wire, Wire) {
    let server = listener();
    let endpoint = server.local_addr().unwrap();
    let key = Zeroizing::new([0x5a; 32]);
    let guest = thread::spawn(move || {
        let stream = TcpStream::connect(endpoint).unwrap();
        let (wire, resumed) = Wire::connect(
            stream,
            &Stop::default(),
            (!resume).then_some(&key),
            resume.then_some(&key),
        )
        .unwrap();
        assert_eq!(resumed, resume);
        wire
    });
    let (stream, _) = server.accept().unwrap();
    let host = Wire::accept(
        stream,
        &Stop::default(),
        resume,
        &Zeroizing::new([0x5a; 32]),
    )
    .unwrap();
    (host, guest.join().unwrap())
}

#[test]
fn records_round_trip_across_all_boundaries() {
    let (mut host, mut guest) = pair(false);
    let body = (0..STATE_LIMIT)
        .map(|n| (n % 251) as u8)
        .collect::<Vec<_>>();
    let send = thread::spawn(move || {
        assert_eq!(host.send(RESULT_ACK, &[]), Err(Fault::Protocol));
        assert_eq!(
            host.send(STATE, &vec![0; STATE_LIMIT + 1]),
            Err(Fault::Protocol)
        );
        assert_eq!(
            host.send(COMMAND, &vec![0; INPUT_LIMIT + 1]),
            Err(Fault::Protocol)
        );
        for n in [0, 1, CHUNK - 1, CHUNK, CHUNK + 1, 2 * CHUNK, STATE_LIMIT] {
            host.send(STATE, &body[..n]).unwrap();
        }
        let (op, msg) = host.read().unwrap();
        assert_eq!(op, COMMAND);
        assert_eq!(msg.len(), INPUT_LIMIT);
        let (kind, body) = host.read().unwrap();
        assert_eq!(kind, RESULT_ACK);
        assert_eq!(*body, b"result");
    });
    assert_eq!(guest.send(STATE, &[0; 3]), Err(Fault::Protocol));
    for n in [0, 1, CHUNK - 1, CHUNK, CHUNK + 1, 2 * CHUNK, STATE_LIMIT] {
        let (op, msg) = guest.read().unwrap();
        assert_eq!(op, STATE);
        assert_eq!(msg.len(), n);
        assert!(msg.iter().enumerate().all(|(i, &n)| n == (i % 251) as u8));
    }
    guest.send(COMMAND, &vec![1; INPUT_LIMIT]).unwrap();
    guest.send(RESULT_ACK, b"result").unwrap();
    send.join().unwrap();
}

#[test]
fn guest_refuses_a_room_without_result_receipts_before_joining() {
    let server = listener();
    let endpoint = server.local_addr().unwrap();
    let old = thread::spawn(move || {
        let (stream, _) = server.accept().unwrap();
        let mut pipe = Pipe::new(stream, &Stop::default()).unwrap();
        pipe.write(Instant::now() + TIMEOUT, b"MDL1I").unwrap();
    });
    let stream = TcpStream::connect(endpoint).unwrap();
    assert_eq!(
        Wire::connect(stream, &Stop::default(), None, None).err(),
        Some(Fault::Version)
    );
    old.join().unwrap();
}

#[test]
fn cancel_partial_read_without_waiting_for_peer() {
    let (host, mut guest) = pair(true);
    let stop = guest.pipe.stream.signal().clone();
    let (tx, rx) = mpsc::sync_channel(1);
    (&*host.pipe.stream).write_all(&[0]).unwrap();
    let pending = thread::spawn(move || {
        tx.send(()).unwrap();
        guest.read().err()
    });
    rx.recv().unwrap();
    stop.cancel();
    let start = Instant::now();
    assert_eq!(pending.join().unwrap(), Some(Fault::Closed));
    assert!(start.elapsed() < Duration::from_secs(1));
}

#[test]
fn invitation_cannot_reclaim_seat_during_reconnect() {
    let listener = listener();
    let addr = listener.local_addr().unwrap();
    let new_guest = thread::spawn(move || {
        let stream = TcpStream::connect(addr).unwrap();
        Wire::connect(
            stream,
            &Stop::default(),
            Some(&Zeroizing::new([1; 32])),
            None,
        )
        .err()
    });
    let (stream, _) = listener.accept().unwrap();
    assert!(Wire::accept(stream, &Stop::default(), true, &Zeroizing::new([2; 32])).is_err());
    assert_eq!(new_guest.join().unwrap(), Some(Fault::Full));
}

#[test]
fn protocol_drops_partial_records_and_limits_sizes() {
    for (frame, expected) in [
        (&[0u8, 0][..], Fault::Protocol),
        (&[0xff, 0xff][..], Fault::Protocol),
        (&[0, 50, 0][..], Fault::Offline),
    ] {
        let (host, mut guest) = pair(false);
        (&*host.pipe.stream).write_all(frame).unwrap();
        drop(host);
        assert_eq!(guest.read().err(), Some(expected));
    }
}
#[test]
fn partial_record_has_a_whole_message_deadline() {
    let (host, mut guest) = pair(false);
    (&*host.pipe.stream).write_all(&[0, 32, 1]).unwrap();
    assert_eq!(guest.read().err(), Some(Fault::Timeout));
}
