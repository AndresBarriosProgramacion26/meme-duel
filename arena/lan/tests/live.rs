//! Real loopback clients through the exported C ABI. No seeds, tickets or code
//! contents in the test output, including assertion failures.
use meme_duel_lan::{lan_close, lan_open, lan_poll, lan_release, lan_running, lan_send};
use serde_json::{json, Value};
use std::ffi::{CStr, CString};
use std::ptr;
use std::thread;
use std::time::{Duration, Instant};

struct Client(u32);
fn c(s: &str) -> CString {
    CString::new(s).unwrap()
}

impl Client {
    fn open(data: Value) -> Self {
        let id = unsafe { lan_open(c(&data.to_string()).as_ptr()) };
        assert_ne!(id, 0, "expected accepted JSON");
        Self(id)
    }
    fn accepts(&self, data: Value) -> bool {
        unsafe { lan_send(self.0, c(&data.to_string()).as_ptr()) == 1 }
    }
    fn send(&self, data: Value) {
        assert!(self.accepts(data), "could not enqueue command");
    }
    fn event(&self, kind: &str) -> Value {
        let deadline = Instant::now() + Duration::from_secs(8);
        while Instant::now() < deadline {
            let p = lan_poll(self.0);
            if p.is_null() {
                thread::sleep(Duration::from_millis(1));
                continue;
            }
            let msg = unsafe {
                let v = serde_json::from_slice::<Value>(CStr::from_ptr(p).to_bytes());
                lan_release(p);
                v.expect("valid event")
            };
            if msg["kind"] == "ping" && kind != "ping" {
                continue;
            }
            assert_eq!(
                msg["kind"], kind,
                "unexpected event, error {}",
                msg["error"]
            );
            return msg;
        }
        panic!("no {kind} event within deadline")
    }
    fn err(&self, code: &str, fatal: bool) {
        let msg = self.event("error");
        assert_eq!(msg["error"], code);
        assert_eq!(msg["fatal"], fatal);
    }
}
impl Drop for Client {
    fn drop(&mut self) {
        lan_close(self.0);
    }
}

fn paired(home: &Client, away: &Client, round: u32, rev: u32, resumed: bool) -> [Value; 2] {
    let events = [home.event("state"), away.event("state")];
    for (seat, event) in events.iter().enumerate() {
        for k in [
            "invite", "code", "tape", "seed", "ticket", "decks", "packets", "key",
        ] {
            assert!(event.get(k).is_none());
        }
        assert_eq!(event["seat"], seat);
        assert_eq!(event["round"], round);
        assert_eq!(event["first"], (round - 1) % 2);
        assert_eq!(event["resumed"], resumed);
        assert_eq!(event["homeSkin"], 3);
        assert_eq!(event["awaySkin"], 2);
        assert_eq!(event["homeFamiliar"], 6);
        assert_eq!(event["awayFamiliar"], 7);
        let packet = &event["packet"];
        let b = &packet["state"];
        assert_eq!(b["rev"], rev);
        let n = b["actions"].as_array().unwrap().len();
        let actor = b["actor"] == seat && b["winner"] == -2;
        assert_eq!(n > 0, actor);
        assert_eq!(packet["source"].as_array().unwrap().len(), n);
        assert_eq!(packet["via"].as_array().unwrap().len(), n);
        if actor {
            assert!(packet["hint"].as_u64().is_some_and(|i| i < n as u64));
        } else {
            assert_eq!(packet["hint"], -1);
        }
        for side in 0..2 {
            let p = &b["sides"][side];
            for pile in ["hand", "extra"] {
                for id in p[pile].as_array().unwrap() {
                    if side == seat {
                        assert!(id.as_u64().is_some());
                    } else {
                        assert_eq!(*id, -1);
                    }
                }
            }
            if side != seat {
                for u in p["units"].as_array().unwrap() {
                    if u["hidden"] == true {
                        assert_eq!(u["id"], -1);
                        assert_eq!(u["atk"], 0);
                        assert_eq!(u["def"], 0);
                    }
                }
                for t in p["supports"].as_array().unwrap() {
                    if t["hidden"] == true && t["exposed"] == false {
                        assert_eq!(t["id"], -1);
                    }
                }
            }
            for field in ["lp", "ground", "normal", "grave", "out", "deck", "high"] {
                assert!(p[field] == events[1 - seat]["packet"]["state"]["sides"][side][field]);
            }
        }
        for key in [
            "turn", "actor", "active", "phase", "winner", "reason", "chain", "cues",
        ] {
            assert!(
                b[key] == events[1 - seat]["packet"]["state"][key],
                "public {key} differs"
            );
        }
    }
    events
}

fn wait_idle() {
    let deadline = Instant::now() + Duration::from_secs(2);
    while lan_running() != 0 && Instant::now() < deadline {
        thread::sleep(Duration::from_millis(2));
    }
    assert_eq!(lan_running(), 0);
}

fn reconnect(clients: [&Client; 2], who: usize, round: u32, rev: u32, previous: &[Value; 2]) {
    clients[who].send(json!({"op":"drop"}));
    for client in clients {
        let ev = client.event("reconnecting");
        assert_eq!(ev["seconds"], 45);
    }
    let after = paired(clients[0], clients[1], round, rev, true);
    for seat in 0..2 {
        assert!(after[seat]["packet"] == previous[seat]["packet"]);
        for field in ["homeReady", "awayReady", "home", "away"] {
            assert!(after[seat][field] == previous[seat][field]);
        }
    }
}

#[test]
fn lifecycle_and_real_duel() {
    unsafe {
        assert_eq!(lan_open(ptr::null()), 0);
        assert_eq!(lan_open(c(&"a".repeat(4097)).as_ptr()), 0);
        assert_eq!(lan_open([0xffu8, 0].as_ptr().cast()), 0);
        assert_eq!(
            lan_open(c(r#"{"op":"host","ip":"127.0.0.1","deck":"meo","extra":1}"#).as_ptr()),
            0
        );
        assert_eq!(lan_send(0, ptr::null()), 0);
        lan_release(ptr::null_mut());
    }
    for (request, code) in [
        (json!({"op":"host","ip":"0.0.0.0","deck":"meo"}), "ip"),
        (
            json!({"op":"host","ip":"127.0.0.1","port":11,"deck":"meo"}),
            "port",
        ),
        (
            json!({"op":"host","ip":"127.0.0.1","skin":4,"deck":"meo"}),
            "request",
        ),
        (
            json!({"op":"host","ip":"127.0.0.1","familiar":8,"deck":"meo"}),
            "request",
        ),
        (
            json!({"op":"host","ip":"127.0.0.1","deck":"missing"}),
            "deck",
        ),
        (
            json!({"op":"join","invite":"127.0.0.1:4040/short","deck":"meo"}),
            "code",
        ),
    ] {
        let client = Client::open(request);
        client.err(code, true);
        assert!(lan_poll(client.0).is_null());
    }
    wait_idle();
    let home = Client::open(
        json!({"op":"host","ip":"127.0.0.1","deck":"meo","skin":3,"familiar":6,"first":0}),
    );
    let lobby = home.event("hosting");
    assert_eq!(lobby["code"].as_str().unwrap().len(), 64);
    assert_eq!(lobby["ip"], "127.0.0.1");
    let remaining = lobby["remainingMs"].as_u64().unwrap();
    assert!((1..=600000).contains(&remaining));
    assert_eq!(lobby["seconds"], remaining.div_ceil(1000));
    assert!(!home.accepts(json!({"op":"sync"})));
    let args = json!({"op":"join","invite":lobby["invite"],"deck":"ai-hoi","skin":2,"familiar":7});
    for (field, limit) in [("skin", 4), ("familiar", 8)] {
        let mut invalid = args.clone();
        invalid[field] = json!(limit);
        Client::open(invalid).err("request", true);
    }
    {
        let duplicate =
            Client::open(json!({"op":"host","ip":"127.0.0.1","port":lobby["port"],"deck":"meo"}));
        duplicate.err("bind", true);
        let bad = Client::open(
            json!({"op":"join","ip":"127.0.0.1","port":lobby["port"],"code":"A".repeat(52),"deck":"meo"}),
        );
        bad.err("code", true);
    }
    let away = Client::open(args.clone());
    let clients = [&home, &away];
    let intro = paired(&home, &away, 1, 0, false);
    assert!(!home.accepts(json!({"op":"play","round":1,"rev":0,"index":0,"seat":1})));
    assert!(!away.accepts(json!({"op":"surrender","rev":0})));
    {
        let occupied = Client::open(args.clone());
        occupied.err("full", true);
    }
    away.send(json!({"op":"play","round":1,"rev":0,"index":0}));
    away.err("turn", false);
    home.send(json!({"op":"play","round":1,"rev":0,"index":u32::MAX}));
    home.err("index", false);
    home.send(json!({"op":"rematch","round":1,"deck":"meo"}));
    home.err("playing", false);
    for client in clients {
        client.send(json!({"op":"sync"}));
    }
    let same = paired(&home, &away, 1, 0, false);
    assert!(same == intro);
    let play = json!({"op":"play","round":1,"rev":0,"index":intro[0]["packet"]["hint"]});
    home.send(play.clone());
    home.send(play);
    let after = paired(&home, &away, 1, 1, false);
    home.err("rev", false);
    reconnect(clients, 1, 1, 1, &after);
    away.send(json!({"op":"surrender","round":1,"rev":0}));
    away.err("rev", false);
    away.send(json!({"op":"surrender","round":1,"rev":1}));
    let final_state = paired(&home, &away, 1, 1, false);
    assert_eq!(final_state[0]["packet"]["state"]["winner"], 0);
    assert!(final_state[1]["packet"]["state"]["cues"]
        .as_array()
        .unwrap()
        .is_empty());
    assert_eq!(
        home.event("resultAck"),
        json!({"kind":"resultAck","round":1,"rev":1,"winner":0})
    );
    away.send(json!({"op":"surrender","round":1,"rev":1}));
    away.err("over", false);
    home.send(json!({"op":"rematch","round":1,"deck":"invalid"}));
    home.err("deck", false);
    home.send(json!({"op":"rematch","round":1,"deck":"ai-hoi"}));
    let voted = paired(&home, &away, 1, 1, false);
    assert_eq!(voted[1]["homeReady"], true);
    assert_eq!(voted[1]["home"], "meo");
    home.send(json!({"op":"rematch","round":1,"deck":"ai-hoi"}));
    home.err("ready", false);
    reconnect(clients, 0, 1, 1, &voted);
    away.send(json!({"op":"rematch","round":1,"deck":"meo"}));
    let mut states = paired(&home, &away, 2, 0, false);
    assert_eq!(states[0]["home"], "ai-hoi");
    assert_eq!(states[1]["away"], "meo");
    assert_eq!(states[1]["packet"]["state"]["actor"], 1);
    home.send(json!({"op":"surrender","round":1,"rev":0}));
    home.err("round", false);
    for client in clients {
        assert!(client.event("ping")["ms"].as_u64().is_some());
    }

    let mut lost_in_chain = false;
    for rev in 0..3000 {
        let b = &states[0]["packet"]["state"];
        if b["winner"] != -2 {
            break;
        }
        if !lost_in_chain && !b["chain"].as_array().unwrap().is_empty() {
            reconnect(clients, 1, 2, rev, &states);
            lost_in_chain = true;
        }
        let n = b["actor"].as_u64().unwrap() as usize;
        let cmd = json!({"op":"play","round":2,"rev":rev,"index":states[n]["packet"]["hint"]});
        clients[n].send(cmd);
        states = paired(&home, &away, 2, rev + 1, false);
    }
    let end = &states[0]["packet"]["state"];
    assert_ne!(end["winner"], -2);
    println!(
        "Loopback complete: {} moves, reconnect in chain: {lost_in_chain}",
        end["rev"]
    );
    drop(away);
    assert_eq!(
        home.event("resultAck"),
        json!({"kind":"resultAck","round":2,"rev":end["rev"],"winner":end["winner"]})
    );
    home.err("closed", true);
    lan_close(home.0);
    lan_close(home.0);
    assert!(lan_poll(home.0).is_null());
    wait_idle();
}
