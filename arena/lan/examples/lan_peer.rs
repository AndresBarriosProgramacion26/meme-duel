//! A single headless participant. Run once per machine. Only public digests and
//! local timing go to stdout. Never put an invitation in a command line.
use blake2::{Blake2s256, Digest};
use meme_duel_lan::{running, Session};
use serde_json::{json, Value};
use std::fs::{self, OpenOptions};
use std::io::{self, BufRead, Read, Write};
use std::path::PathBuf;
use std::time::{Duration, Instant};
use zeroize::Zeroizing;

type Result<T> = std::result::Result<T, &'static str>;
const USAGE: &str = "host IP PORT DECK NEW_INVITE_FILE [DROP_REV] | join DECK [DROP_REV] < invite";

struct Invitation {
    path: PathBuf,
    contents: Zeroizing<String>,
}
impl Invitation {
    fn create(path: PathBuf, invite: &str) -> Result<Self> {
        let mut opts = OpenOptions::new();
        opts.write(true).create_new(true);
        #[cfg(unix)]
        {
            use std::os::unix::fs::OpenOptionsExt;
            opts.mode(0o600);
        }
        let mut file = opts
            .open(&path)
            .map_err(|_| "choose an unused path in a private directory")?;
        let note = Self {
            path,
            contents: Zeroizing::new(format!("{invite}\n")),
        };
        file.write_all(note.contents.as_bytes())
            .map_err(|_| "could not write invitation")?;
        Ok(note)
    }
}
impl Drop for Invitation {
    fn drop(&mut self) {
        // Do not delete an unrelated file if a test runner already consumed the note.
        if fs::metadata(&self.path).is_ok_and(|m| m.len() == self.contents.len() as u64)
            && fs::read(&self.path).is_ok_and(|b| b == self.contents.as_bytes())
        {
            let _ = fs::remove_file(&self.path);
        }
    }
}

struct Peer {
    session: Session,
    file: Option<PathBuf>,
    drop_rev: Option<u64>,
    seat: usize,
}

fn open() -> Result<Peer> {
    let args = std::env::args().skip(1).collect::<Vec<_>>();
    let (request, file, seat, drop) = match args.first().map(String::as_str) {
        Some("host") if (5..=6).contains(&args.len()) => {
            let port = args[2].parse::<u16>().map_err(|_| USAGE)?;
            (
                json!({"op":"host","ip":args[1],"port":port,"deck":args[3],"first":0,
                "skin":1,"familiar":2}),
                Some(PathBuf::from(&args[4])),
                0,
                args.get(5),
            )
        }
        Some("join") if (2..=3).contains(&args.len()) => {
            let mut text = Zeroizing::new(String::new());
            io::stdin()
                .lock()
                .take(256)
                .read_line(&mut text)
                .map_err(|_| "missing invite on stdin")?;
            (
                json!({"op":"join","invite":text.trim(),"deck":args[1],"skin":0,"familiar":3}),
                None,
                1,
                args.get(2),
            )
        }
        _ => return Err(USAGE),
    };
    let drop_rev = drop
        .map(|v| v.parse::<u64>())
        .transpose()
        .map_err(|_| USAGE)?;
    let session =
        Session::open(&Zeroizing::new(request.to_string())).ok_or("could not open session")?;
    Ok(Peer {
        session,
        file,
        seat,
        drop_rev,
    })
}

// Exclude private card IDs, prompts, hidden slot data, hints and acknowledgements.
fn public_hash(event: &Value) -> String {
    let b = &event["packet"]["state"];
    let mut state = json!([
        event["round"],
        event["first"],
        b["rev"],
        b["actor"],
        b["active"],
        b["turn"],
        b["phase"],
        b["winner"],
        b["reason"],
        b["chain"],
        b["cues"]
    ]);
    for p in b["sides"].as_array().unwrap() {
        let mut side = json!([
            p["lp"],
            p["deck"],
            p["grave"],
            p["out"],
            p["ground"],
            p["high"],
            p["hand"].as_array().unwrap().len(),
            p["extra"].as_array().unwrap().len()
        ]);
        for name in ["units", "supports"] {
            for card in p[name].as_array().unwrap() {
                side.as_array_mut()
                    .unwrap()
                    .push(if card["hidden"] == true {
                        json!(-1)
                    } else {
                        card.clone()
                    });
            }
        }
        state.as_array_mut().unwrap().push(side);
    }
    let bytes = Blake2s256::digest(state.to_string().as_bytes());
    bytes[..12].iter().map(|b| format!("{b:02x}")).collect()
}

// Cross-check Unity's player trace, independently serialized here in seat order.
// Never include hidden card identities, extra-deck contents, prompts or hints.
fn unity_hash(e: &Value) -> String {
    // Mirror BinaryWriter in Network/PublicPosition.cs with no locale-sensitive
    // formatting or reliance on JSON object order.
    fn int(buf: &mut Vec<u8>, n: i32) {
        buf.extend(n.to_le_bytes());
    }
    fn integers(buf: &mut Vec<u8>, obj: &Value, keys: &[&str]) {
        for key in keys {
            int(buf, obj[key].as_i64().unwrap().try_into().unwrap());
        }
    }
    fn flag(buf: &mut Vec<u8>, value: &Value) {
        buf.push(u8::from(value.as_bool().unwrap()));
    }
    fn text(buf: &mut Vec<u8>, value: &Value) {
        let bytes = value.as_str().unwrap().as_bytes();
        int(buf, bytes.len() as i32);
        buf.extend(bytes);
    }
    fn count<'a>(buf: &mut Vec<u8>, array: &'a Value) -> &'a [Value] {
        let values = array.as_array().unwrap();
        int(buf, values.len() as i32);
        values
    }
    fn pile(buf: &mut Vec<u8>, array: &Value) {
        for card in count(buf, array) {
            int(buf, card.as_i64().unwrap().try_into().unwrap());
        }
    }
    let mut data = Vec::with_capacity(1024);
    let bytes = &mut data;
    let b = &e["packet"]["state"];
    integers(
        bytes,
        e,
        &[
            "round",
            "first",
            "homeSkin",
            "awaySkin",
            "homeFamiliar",
            "awayFamiliar",
        ],
    );
    integers(bytes, b, &["rev", "active", "actor", "turn", "winner"]);
    flag(bytes, &b["pendulum"]);
    text(bytes, &b["phase"]);
    text(bytes, &b["reason"]);
    for link in count(bytes, &b["chain"]) {
        integers(bytes, link, &["side", "id"]);
        text(bytes, &link["verb"]);
        integers(bytes, link, &["from", "to", "target"]);
    }
    for side in b["sides"].as_array().unwrap() {
        integers(bytes, side, &["lp", "deck", "normal"]);
        count(bytes, &side["hand"]);
        count(bytes, &side["extra"]);
        integers(bytes, side, &["ground"]);
        flag(bytes, &side["locked"]);
        for stack in ["grave", "out", "high"] {
            pile(bytes, &side[stack]);
        }
        for u in count(bytes, &side["units"]) {
            flag(bytes, &u["hidden"]);
            if u["hidden"] == true {
                continue;
            }
            integers(bytes, u, &["id", "atk", "def"]);
            for f in ["guard", "used", "shield", "muted", "frozen"] {
                flag(bytes, &u[f]);
            }
            pile(bytes, &u["overlay"]);
        }
        for s in count(bytes, &side["supports"]) {
            flag(bytes, &s["hidden"]);
            flag(bytes, &s["exposed"]);
            if s["hidden"] != true {
                integers(bytes, s, &["id", "bound"]);
            }
        }
    }
    sha2::Sha256::digest(data)
        .iter()
        .map(|b| format!("{b:02X}"))
        .collect()
}

fn run(mut peer: Peer) -> Result<()> {
    let mut invite = None;
    let mut deadline = Instant::now() + Duration::from_secs(610);
    let mut sent: Option<Instant> = None;
    let mut last: Option<(u64, String)> = None;
    let mut timings = Vec::new();
    let mut resume_count = 0;
    let mut dropped = false;
    let mut trace = Blake2s256::new();
    let mut event_bytes = 0;
    let mut pending_result: Option<(u64, u64, i64)> = None;
    let (moves, winner) = loop {
        if Instant::now() >= deadline {
            return Err("deadline");
        }
        let Some(raw) = peer.session.poll() else {
            std::thread::sleep(Duration::from_millis(1));
            continue;
        };
        let received = Instant::now();
        let e: Value = serde_json::from_slice(raw.as_bytes()).map_err(|_| "bad event")?;
        match e["kind"].as_str() {
            Some("hosting") => {
                invite = Some(Invitation::create(
                    peer.file.take().ok_or("no invite path")?,
                    e["invite"].as_str().ok_or("missing invite")?,
                )?);
                println!("{}", json!({"kind":"hosting","port":e["port"]}));
                continue;
            }
            Some("ping") => {
                println!("{}", json!({"kind":"ping","ms":e["ms"]}));
                continue;
            }
            Some("reconnecting") => {
                println!("{}", json!({"kind":"reconnecting"}));
                deadline = Instant::now() + Duration::from_secs(60);
                sent = None;
                continue;
            }
            Some("resultAck") if peer.seat == 0 => {
                let (round, rev, winner) = pending_result.ok_or("unexpected result receipt")?;
                if e["round"] != round || e["rev"] != rev || e["winner"] != winner {
                    return Err("result receipt differs");
                }
                break (rev, winner);
            }
            Some("error") => {
                eprintln!("peer error {}", e["error"]);
                if e["fatal"] == true {
                    return Err("session ended");
                }
                continue;
            }
            Some("state") if e["seat"] == peer.seat => (),
            _ => return Err("unexpected event or seat"),
        }
        drop(invite.take());
        deadline = Instant::now() + Duration::from_secs(60);
        let b = &e["packet"]["state"];
        let rev = b["rev"].as_u64().ok_or("missing revision")?;
        let hash = public_hash(&e);
        let resumed = e["resumed"] == true;
        let repeated = last
            .as_ref()
            .is_some_and(|(old, h)| resumed && *old == rev && *h == hash);
        if !repeated && rev != last.as_ref().map_or(0, |(old, _)| old + 1) {
            return Err("out-of-order state");
        }
        if !repeated {
            trace.update(hash.as_bytes());
        }
        if resumed {
            resume_count += 1;
        }
        event_bytes += raw.as_bytes().len();
        last = Some((rev, hash.clone()));
        let ms = sent
            .take()
            .map(|start| received.duration_since(start).as_secs_f64() * 1000.0);
        if let Some(n) = ms {
            timings.push(n);
        }
        println!(
            "{}",
            json!({"kind":"step","seat":peer.seat,"rev":rev,"hash":hash,
            "resumed":resumed,"unity":unity_hash(&e),"ackMs":ms,"chain":b["chain"].as_array().map(Vec::len)})
        );
        if b["winner"] != -2 {
            let winner = b["winner"].as_i64().ok_or("missing winner")?;
            if peer.seat == 1 {
                break (rev, winner);
            }
            // Keep the authoritative table alive for a possible final reconnect.
            let round = e["round"].as_u64().ok_or("missing round")?;
            pending_result = Some((round, rev, winner));
            continue;
        }
        if b["actor"] != peer.seat {
            continue;
        }
        if !dropped && peer.drop_rev.is_some_and(|r| rev >= r) {
            dropped = true;
            if !peer.session.send(r#"{"op":"drop"}"#) {
                return Err("could not simulate interruption");
            }
            continue;
        }
        let command = json!({"op":"play","round":e["round"],"rev":rev,"index":e["packet"]["hint"]});
        sent = Some(Instant::now());
        if !peer.session.send(&command.to_string()) {
            return Err("move queue unavailable");
        }
    };
    timings.sort_by(f64::total_cmp);
    let p = |n: usize| timings.get(timings.len().saturating_sub(1) * n / 100);
    let summary = trace
        .finalize()
        .iter()
        .map(|b| format!("{b:02x}"))
        .collect::<String>();
    println!(
        "{}",
        json!({"kind":"complete","seat":peer.seat,"moves":moves,
        "winner":winner,"trace":summary,"stateBytes":event_bytes,"reconnects":resume_count,
        "actions":timings.len(),"p50Ms":p(50),"p95Ms":p(95),"maxMs":timings.last()})
    );
    Ok(())
}

fn main() {
    let result = open().and_then(run);
    let end = Instant::now() + Duration::from_secs(2);
    while running() != 0 && Instant::now() < end {
        std::thread::sleep(Duration::from_millis(5));
    }
    if let Err(e) = result {
        eprintln!("{e}");
        std::process::exit(1);
    }
}

#[cfg(test)]
mod comparison {
    use super::*;

    fn fixture() -> Value {
        let side = json!({
            "lp":6100, "deck":22, "normal":0, "hand":[712], "extra":[143],
            "ground":-2, "locked":false, "grave":[17,11], "out":[], "high":[4],
            "units":[
                {"id":4, "atk":2300, "def":900, "hidden":false, "guard":true,
                 "shield":false, "muted":false, "frozen":false, "used":false, "overlay":[54]},
                {"id":533, "hidden":true, "def":2800}
            ],
            "supports":[{"id":12, "hidden":true,"exposed":false,"bound":-1},
                        {"id":15, "hidden":false,"exposed":false,"bound":1}]
        });
        json!({
            "round":1, "first":0, "homeSkin":1, "awaySkin":0, "homeFamiliar":0, "awayFamiliar":2,
            "packet":{"hint":4,"state":{
                "sides":[&side,&side],"rev":17,"actor":1,"active":0,"turn":4,"phase":"Main1",
                "winner":-2,"reason":"","pendulum":false,
                "chain":[{"side":0,"id":5,"verb":"Spell","from":-1,"to":2,"target":1}]
            }}
        })
    }

    #[test]
    fn no_hidden_id_can_change_the_displayed_code() {
        let mut frame = fixture();
        let before = unity_hash(&frame);
        frame["packet"]["hint"] = json!(-1);
        for side in frame["packet"]["state"]["sides"].as_array_mut().unwrap() {
            side["hand"][0] = json!(-1);
            side["extra"][0] = json!(-1);
            side["units"][1]["id"] = json!(-1);
            side["units"][1]["def"] = json!(0);
            side["supports"][0]["id"] = json!(-1);
        }
        assert_eq!(before, unity_hash(&frame));
    }

    #[test]
    fn comparison_detects_changes_even_if_lp_turn_and_card_count_stay_equal() {
        let frame = fixture();
        let before = unity_hash(&frame);
        for (path, value) in [
            ("/sides/0/units/0/guard", json!(false)),
            ("/sides/0/units/0/used", json!(true)),
            ("/sides/0/units/0/frozen", json!(true)),
            ("/sides/0/units/0/muted", json!(true)),
            ("/sides/0/units/0/shield", json!(true)),
            ("/sides/0/units/0/overlay/0", json!(4)),
            ("/sides/1/locked", json!(true)),
            ("/sides/1/supports/0/exposed", json!(true)),
            ("/sides/1/supports/1/bound", json!(0)),
            ("/sides/1/high/0", json!(1)),
            ("/chain/0/target", json!(0)),
            ("/chain/0/to", json!(1)),
            ("/chain/0/verb", json!("Hand")),
        ] {
            let mut change = frame.clone();
            *change["packet"]["state"].pointer_mut(path).unwrap() = value;
            assert_ne!(before, unity_hash(&change), "{path}");
        }
    }
}
