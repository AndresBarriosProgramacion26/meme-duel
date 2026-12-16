//! Confirmation across the Session API used by the headless participant.
//! TCP ordering and normal ping replies are barriers, not fixed sleep intervals.
use meme_duel_lan::Session;
use serde_json::{json, Value};
use std::sync::Mutex;
use std::time::{Duration, Instant};

// Three simultaneous pairs would exceed the public four-worker process limit.
static ROOM: Mutex<()> = Mutex::new(());

fn next(client: &mut Session, kind: &str) -> Value {
    timed(client, kind, 8).1
}

fn timed(client: &mut Session, kind: &str, seconds: u64) -> (Instant, Value) {
    let deadline = Instant::now() + Duration::from_secs(seconds);
    loop {
        assert!(Instant::now() < deadline, "missing {kind}");
        let Some(raw) = client.poll() else {
            std::thread::sleep(Duration::from_millis(1));
            continue;
        };
        let received = Instant::now();
        let event: Value = serde_json::from_slice(raw.as_bytes()).unwrap();
        if event["kind"] == "ping" && kind != "ping" {
            continue;
        }
        assert_eq!(
            event["kind"], kind,
            "unexpected event, error {}",
            event["error"]
        );
        return (received, event);
    }
}

fn pair() -> (Session, Session) {
    let mut host =
        Session::open(r#"{"op":"host","ip":"127.0.0.1","deck":"meo","first":0}"#).unwrap();
    let invite = next(&mut host, "hosting");
    let mut guest =
        Session::open(&json!({"op":"join","invite":invite["invite"],"deck":"ai-hoi"}).to_string())
            .unwrap();
    for client in [&mut host, &mut guest] {
        assert_eq!(next(client, "state")["packet"]["state"]["winner"], -2);
    }
    (host, guest)
}

#[test]
fn only_polling_the_resumed_result_acknowledges_before_immediate_close() {
    let _room = ROOM.lock().unwrap();
    let (mut host, mut guest) = pair();
    assert!(host.send(r#"{"op":"surrender","round":1,"rev":0}"#));
    let first = next(&mut host, "state");
    assert_eq!(first["packet"]["state"]["winner"], 1);

    // The guest worker has read the state and answered a subsequent ping.
    // Nothing has reached the guest's UI yet. Any premature ack fails here.
    next(&mut host, "ping");
    assert!(host.send(r#"{"op":"drop"}"#));
    assert_eq!(next(&mut host, "reconnecting")["seconds"], 45);
    let resumed = next(&mut host, "state");
    assert_eq!(resumed["resumed"], true);
    assert!(resumed["packet"] == first["packet"]);

    // The old event is still queued. Polling it after reconnect must not
    // confirm the new link. Prove the resumed worker is active with a ping.
    let stale = next(&mut guest, "state");
    assert_eq!(stale["resumed"], false);
    // Both workers have resumed. Leaving the UI stalled for another second
    // must consume time from the existing window, even with a result queued.
    std::thread::sleep(Duration::from_millis(1100));
    let timer = next(&mut guest, "reconnecting");
    let ms = timer["remainingMs"].as_u64().unwrap();
    assert!((1..=43900).contains(&ms));
    assert_eq!(timer["seconds"], ms.div_ceil(1000));
    next(&mut host, "ping");

    let result = guest.poll().unwrap();
    let start = Instant::now();
    drop(guest);
    let state: Value = serde_json::from_slice(result.as_bytes()).unwrap();
    assert_eq!(state["resumed"], true);
    assert!(state["packet"] == stale["packet"]);
    let (received, ack) = timed(&mut host, "resultAck", 8);
    assert_eq!(
        ack,
        json!({"kind":"resultAck","round":1,"rev":0,"winner":1})
    );
    println!(
        "Resumed poll to resultAck, guest closed immediately: {:?}",
        received - start
    );
    let end = next(&mut host, "error");
    assert_eq!(end["error"], "closed");
    assert_eq!(end["fatal"], true);
}

#[test]
fn immediate_rematch_never_overtakes_result_ack() {
    let _room = ROOM.lock().unwrap();
    let (mut host, mut guest) = pair();
    let mut timings = Vec::new();
    for round in 1..=12 {
        let winner = round % 2;
        let sender = if winner == 1 { &host } else { &guest };
        assert!(sender.send(&json!({"op":"surrender","round":round,"rev":0}).to_string()));
        let final_state = next(&mut host, "state");
        assert_eq!(final_state["packet"]["state"]["winner"], winner);
        let vote = json!({"op":"rematch","round":round,"deck":"meo"}).to_string();
        assert!(host.send(&vote));
        assert_eq!(next(&mut host, "state")["homeReady"], true);
        let (start, result) = timed(&mut guest, "state", 8);
        assert!(guest.send(&vote));
        let (received, ack) = timed(&mut host, "resultAck", 8);
        timings.push(received - start);
        assert_eq!(result["packet"]["state"]["winner"], winner);
        assert_eq!(
            ack,
            json!({"kind":"resultAck","round":round,"rev":0,"winner":winner})
        );
        assert_eq!(next(&mut guest, "state")["homeReady"], true);
        for client in [&mut host, &mut guest] {
            let new_round = next(client, "state");
            assert_eq!(new_round["round"], round + 1);
            assert_eq!(new_round["packet"]["state"]["winner"], -2);
        }
    }
    timings.sort();
    println!(
        "12 immediate rematches, ack after poll, median {:?}, max {:?}",
        (timings[5] + timings[6]) / 2,
        timings[11]
    );
}

#[test]
#[ignore = "real 45-second rejoin window"]
fn unread_result_keeps_the_full_rejoin_window() {
    let _room = ROOM.lock().unwrap();
    let (mut host, guest) = pair();
    assert!(host.send(r#"{"op":"surrender","round":1,"rev":0}"#));
    assert_eq!(next(&mut host, "state")["packet"]["state"]["winner"], 1);
    let start = Instant::now();
    assert!(guest.send(r#"{"op":"drop"}"#));
    assert_eq!(next(&mut host, "reconnecting")["seconds"], 45);
    // Stop the guest during its reconnect backoff, without polling a result.
    drop(guest);
    let (end, event) = timed(&mut host, "error", 55);
    assert_eq!(event["error"], "timeout");
    assert_eq!(event["fatal"], true);
    assert!(end - start >= Duration::from_secs(45));
    println!(
        "Disconnect to timeout with an unread result: {:?}",
        end - start
    );
}
