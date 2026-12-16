//! Single-session UTF-8 ABI. Unity owns neither the cards nor the rules.
//! Every successful input returns the new observation for seat zero.
use super::*;
use std::ffi::{c_char, CStr, CString};
use std::sync::Mutex;

static MATCH: Mutex<Option<Game>> = Mutex::new(None);

#[derive(Deserialize)]
#[serde(tag = "op", rename_all = "lowercase")]
enum Request {
    Library,
    Validate {
        deck: Deck,
    },
    Start {
        home: String,
        away: String,
        seed: u64,
        first: Seat,
        custom: Option<Deck>,
    },
    Observe,
    Play {
        rev: usize,
        index: usize,
    },
    Bot {
        rev: usize,
        level: u8,
    },
    Save,
    Resume {
        tape: Replay,
    },
    Review {
        tape: Replay,
        step: usize,
    },
}

#[derive(Serialize)]
struct Packet {
    state: View,
    hint: i32,
    source: Vec<i32>,
    via: Vec<i32>,
}
fn packet(g: &Game) -> Result<String, String> {
    let state = g.view(0);
    let hint = decide(&state).map_or(-1, |i| i as i32);
    let source = state.actions.iter().map(|&a| state.source(a)).collect();
    let via = state.actions.iter().map(|&a| state.via_id(a)).collect();
    serde_json::to_string(&Packet {
        state,
        hint,
        source,
        via,
    })
    .map_err(|e| e.to_string())
}
fn run(input: &str) -> Result<String, String> {
    if input.len() > 4 * 1024 * 1024 {
        return Err("Bản ghi quá lớn.".into());
    }
    let req: Request = serde_json::from_str(input).map_err(|e| e.to_string())?;
    if let Request::Library = req {
        return serde_json::to_string(catalog()).map_err(|e| e.to_string());
    }
    if let Request::Validate { deck } = req {
        catalog().validate(&deck)?;
        return Ok("{}".into());
    }
    let mut lock = MATCH.lock().unwrap_or_else(|e| e.into_inner());
    let empty = "Chưa có ván đấu.";
    match req {
        Request::Start {
            home,
            away,
            seed,
            first,
            custom,
        } => {
            let own = custom
                .or_else(|| catalog().preset(&home).cloned())
                .ok_or("Bộ của bạn không hợp lệ.")?;
            let bot = catalog()
                .preset(&away)
                .cloned()
                .ok_or("Thiếu bộ của máy.")?;
            *lock = Some(Game::start([own, bot], seed, first)?);
        }
        Request::Play { rev, index } => {
            let g = lock.as_mut().ok_or(empty)?;
            if g.actor() != 0 {
                return Err("Đang chờ đối thủ.".into());
            }
            g.select(rev, index)?
        }
        Request::Bot { rev, level } => {
            let g = lock.as_mut().ok_or(empty)?;
            if g.actor() != 1 || g.revision() != rev {
                return Err("Lượt của máy đã thay đổi.".into());
            }
            g.bot(level)?
        }
        Request::Observe => {}
        Request::Save => {
            return serde_json::to_string(lock.as_ref().ok_or(empty)?.tape())
                .map_err(|e| e.to_string())
        }
        Request::Resume { tape } => *lock = Some(Game::replay(&tape)?),
        Request::Review { tape, step } => return packet(&Game::replay_to(&tape, step)?),
        _ => unreachable!(),
    }
    packet(lock.as_ref().ok_or(empty)?)
}

/// # Safety
/// Pass a valid NUL-terminated UTF-8 string for the duration of the call. Release the returned
/// buffer exactly once with md_release on this same DLL. No input pointers are retained.
#[no_mangle]
pub unsafe extern "C" fn md_request(ptr: *const c_char) -> *mut c_char {
    let result = std::panic::catch_unwind(|| {
        if ptr.is_null() {
            return Err("Yêu cầu rỗng.".into());
        }
        let input = unsafe { CStr::from_ptr(ptr) }
            .to_str()
            .map_err(|e| e.to_string())?;
        run(input)
    })
    .unwrap_or_else(|_| Err("Lỗi lõi trận đấu. Có thể tải lại bản lưu.".into()));
    let body = result.unwrap_or_else(|e| serde_json::json!({"error":e}).to_string());
    CString::new(body).map_or(std::ptr::null_mut(), CString::into_raw)
}
/// # Safety
/// The pointer must be null or a live output of md_request. Never pass managed memory.
#[no_mangle]
pub unsafe extern "C" fn md_release(p: *mut c_char) {
    if !p.is_null() {
        drop(unsafe { CString::from_raw(p) })
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use serde_json::json;
    // The native ABI intentionally owns one live match. Serialize these fixtures only.
    static SESSION: Mutex<()> = Mutex::new(());
    #[test]
    fn client_cannot_skip_or_repeat_turns() {
        let _session = SESSION.lock().unwrap();
        assert!(run("{}").is_err());
        let input = r#"{"op":"start","home":"meo","away":"ai-hoi","first":0,"seed":81}"#;
        let result = run(input).unwrap();
        assert!(result.contains("Lượt mở màn"));
        assert!(run(r#"{"op":"bot","level":1,"rev":0}"#).is_err());
        let m = r#"{"op":"play","rev":0,"index":0}"#;
        run(m).unwrap();
        assert!(run(m).is_err());
        let saved = run(r#"{"op":"save"}"#).unwrap();
        let view = run(r#"{"op":"observe"}"#).unwrap();
        assert_eq!(
            run(&format!(r#"{{"op":"review","step":0,"tape":{saved}}}"#)).unwrap(),
            result
        );
        assert_eq!(run(r#"{"op":"observe"}"#).unwrap(), view);
        assert_eq!(
            run(&format!(r#"{{"op":"resume","tape":{saved}}}"#)).unwrap(),
            view
        );
        let request = CString::new(r#"{"op":"library"}"#).unwrap();
        unsafe {
            let p = md_request(request.as_ptr());
            let s = CStr::from_ptr(p).to_str().unwrap();
            assert!(s.contains("Mèo"));
            md_release(p);
        }
    }

    /// Each guide must still win with the moves the current engine offers the
    /// human, and the moves the actual story bot chooses on its own.
    #[test]
    fn chapter_guides_win_through_the_live_client_protocol() {
        #[derive(Deserialize)]
        struct Guide {
            key: String,
            label: String,
            tip: String,
            level: u8,
            step: usize,
            tape: Replay,
        }
        #[derive(Deserialize)]
        struct Guides {
            clips: Vec<Guide>,
        }
        let _session = SESSION.lock().unwrap();
        let guides: Guides =
            serde_json::from_str(include_str!("../../data/tutorials.json")).unwrap();
        assert_eq!(guides.clips.len(), 8);
        for (n, guide) in guides.clips.into_iter().enumerate() {
            let tape = &guide.tape;
            let level = guide.level;
            assert_eq!(guide.key, format!("chapter{}", n + 1));
            assert!(!guide.label.is_empty() && (100..=130).contains(&guide.tip.chars().count()));
            assert_eq!((guide.step, tape.first, level), (0, 0, u8::from(n >= 2)));
            let away = &tape.decks[1].id;
            assert_eq!(catalog().preset("meo"), Some(&tape.decks[0]));
            assert_eq!(catalog().preset(away), Some(&tape.decks[1]));
            let mut live = run(
                &json!({"op":"start","home":"meo","away":away,"first":0,"seed":tape.seed})
                    .to_string(),
            )
            .unwrap();
            for (rev, m) in tape.moves.iter().enumerate() {
                let p: serde_json::Value = serde_json::from_str(&live).unwrap();
                let b = &p["state"];
                assert_eq!(b["rev"], rev);
                assert_eq!(b["winner"], -2);
                let actions = b["actions"].as_array().unwrap();
                assert_eq!(actions.len(), p["source"].as_array().unwrap().len());
                assert_eq!(actions.len(), p["via"].as_array().unwrap().len());
                if !b["chain"].as_array().unwrap().is_empty() {
                    let snap = run(r#"{"op":"save"}"#).unwrap();
                    assert_eq!(
                        run(&format!(r#"{{"op":"resume","tape":{snap}}}"#)).unwrap(),
                        live
                    );
                }
                let next = if b["actor"] == 0 {
                    let action = serde_json::to_value(m).unwrap();
                    let index = actions
                        .iter()
                        .position(|x| *x == action)
                        .unwrap_or_else(|| panic!("{} missing move {rev}", guide.key));
                    assert!(p["hint"].as_u64().unwrap() < actions.len() as u64);
                    json!({"op":"play","rev":rev,"index":index})
                } else {
                    assert!(actions.is_empty() && p["hint"] == -1);
                    json!({"op":"bot","rev":rev,"level":level})
                };
                live = run(&next.to_string()).unwrap();
            }
            let end: serde_json::Value = serde_json::from_str(&live).unwrap();
            assert_eq!(end["state"]["winner"], 0, "{}", guide.key);
            let saved = run(r#"{"op":"save"}"#).unwrap();
            assert_eq!(
                serde_json::from_str::<Replay>(&saved).unwrap(),
                *tape,
                "{} drift",
                guide.key
            );
            let review = json!({"op":"review","tape":tape,"step":tape.moves.len()});
            assert_eq!(run(&review.to_string()).unwrap(), live);
        }
    }

    #[test]
    fn malformed_inputs_leave_the_current_match_untouched() {
        let _session = SESSION.lock().unwrap();
        let mut deck = catalog().preset("meo").unwrap().clone();
        deck.name = "Bộ Mèo 😸 / \"Thử nghiệm\"".into();
        deck.id = "custom-01".into();
        deck.main.reverse();
        deck.extra.reverse();
        let begin = json!({"op":"start","home":"meo","away":"ai-hoi","first":1,"seed":u64::MAX,"custom":deck});
        run(&begin.to_string()).unwrap();
        let live = run(r#"{"op":"bot","rev":0,"level":0}"#).unwrap();
        let saved = run(r#"{"op":"save"}"#).unwrap();
        let replay: Replay = serde_json::from_str(&saved).unwrap();
        assert_eq!(replay.decks[0], deck);
        assert_eq!(replay.seed, u64::MAX);
        let mut bad = begin.clone();
        bad["custom"]["main"][0] = json!("");
        let mut forged = replay.clone();
        forged.moves[0].side = 2;
        let mut overlong = replay.clone();
        overlong
            .moves
            .resize(Replay::MAX_MOVES + 1, replay.moves[0]);
        for input in [
            bad,
            json!({"op":"play","rev":0,"index":0}),
            json!({"op":"play","rev":1,"index":usize::MAX}),
            json!({"op":"bot","rev":1,"level":256}),
            json!({"op":"resume","tape":forged}),
            json!({"op":"review","tape":replay,"step":2}),
            json!({"op":"review","tape":overlong,"step":0}),
            json!({"op":"resume","tape":overlong}),
        ] {
            assert!(run(&input.to_string()).is_err());
            assert_eq!(run(r#"{"op":"observe"}"#).unwrap(), live);
            assert_eq!(run(r#"{"op":"save"}"#).unwrap(), saved);
        }
        assert_eq!(
            run(&json!({"op":"resume","tape":replay}).to_string()).unwrap(),
            live
        );
        assert!(run(&" ".repeat(4 * 1024 * 1024 + 1)).is_err());
        let invalid = [0xffu8, 0u8];
        unsafe {
            for ptr in [std::ptr::null(), invalid.as_ptr().cast::<c_char>()] {
                let p = md_request(ptr);
                let reply: serde_json::Value =
                    serde_json::from_slice(CStr::from_ptr(p).to_bytes()).unwrap();
                md_release(p);
                assert!(reply["error"].is_string());
            }
            md_release(std::ptr::null_mut());
        }
        assert_eq!(run(r#"{"op":"observe"}"#).unwrap(), live);
    }
}
