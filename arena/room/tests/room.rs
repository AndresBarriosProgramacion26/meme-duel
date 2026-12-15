use meme_duel_core::{catalog, decide, Game, Replay, HIDDEN};
use meme_duel_room::{Room, MAX_INPUT};
use serde::Deserialize;
use serde_json::{json, Value};

fn send(room: &mut Room, req: Value) -> Value {
    serde_json::from_str(&room.request(&serde_json::to_vec(&req).unwrap())).unwrap()
}

fn start(seed: &str, first: usize) -> Value {
    json!({"op":"start","home":"meo","away":"ai-hoi","seed":seed,"first":first})
}

fn sync(tape: &str) -> Value {
    json!({"op":"sync","tape":tape})
}

fn play(tape: &str, seat: u64, rev: u64, index: u64) -> Value {
    json!({"op":"play","seat":seat,"rev":rev,"index":index,"tape":tape})
}

fn verify(reply: &Value, game: &Game) {
    assert_eq!(reply["over"], game.over());
    assert_eq!(reply["tape"], serde_json::to_string(game.tape()).unwrap());
    let packets = reply["packets"].as_array().unwrap();
    assert_eq!(packets.len(), 2);
    for (seat, packet) in packets.iter().enumerate() {
        let view = game.view(seat);
        assert_eq!(
            *packet,
            json!({
                "state":view,
                "hint":decide(&view).map_or(-1, |i| i as i32),
                "source":view.actions.iter().map(|&a|view.source(a)).collect::<Vec<_>>(),
                "via":view.actions.iter().map(|&a|view.via_id(a)).collect::<Vec<_>>(),
            })
        );
        let other = &view.sides[1 - seat];
        assert!(other
            .hand
            .iter()
            .chain(&other.extra)
            .all(|&id| id == HIDDEN));
        assert!(other
            .units
            .iter()
            .filter(|u| u.hidden)
            .all(|u| u.id == HIDDEN && u.atk == 0 && u.def == 0 && u.overlay.is_empty()));
        assert!(other
            .supports
            .iter()
            .filter(|s| s.hidden && !s.exposed)
            .all(|s| s.id == HIDDEN));
        if game.actor() != seat || game.over() {
            assert!(view.actions.is_empty());
            assert_eq!(packet["hint"], -1);
        }
    }
}

#[test]
fn both_perspectives_keep_their_indices_and_all_64_seed_bits() {
    let mut room = Room::default();
    let decks = &catalog().decks;
    for (i, deck) in decks.iter().enumerate() {
        let away = &decks[(i + 1) % decks.len()];
        for (first, seed) in [(0, 0), (1, u64::MAX)] {
            let response = send(
                &mut room,
                json!({
                    "op":"start","home":deck.id,"away":away.id,"first":first,
                    "seed":format!("{seed:016X}")
                }),
            );
            let game = Game::preset(&deck.id, &away.id, seed, first).unwrap();
            verify(&response, &game);
            let cold = send(
                &mut Room::default(),
                sync(response["tape"].as_str().unwrap()),
            );
            assert_eq!(cold, response);
        }
    }
}

#[test]
fn malformed_json_bad_seed_and_spurious_fields_are_rejected() {
    let mut room = Room::default();
    let bad = json!({"error":"request"});
    for bytes in [
        &[][..],
        &[0xff],
        br#"{"op":"sync","tape":"a","tape":"b"}"#,
        br#"{"op":"sync","op":"sync","tape":"a"}"#,
        &vec![b' '; MAX_INPUT + 1],
    ] {
        assert_eq!(room.request(bytes), bad.to_string());
    }
    for input in [
        start("", 0),
        start("+000000000000001", 0),
        start("0x00000000000001", 0),
        start("000000000000001", 0),
        start("00000000000000001", 0),
        start("0000000000000001", 2),
        json!(null),
        json!({"op":"start","home":"meo","away":"meo","seed":1,"first":0}),
        json!({"op":"start","home":"meo","away":"meo","seed":"0000000000000000","first":1,"custom":null}),
        json!({"op":"sync","tape":{} }),
        json!({"op":"sync","tape":"{}","side":1}),
        json!({"op":"play","tape":"","seat":0,"rev":0,"index":0,"id":"free"}),
        json!({"op":"play","tape":"","seat":0,"rev":-1,"index":0}),
        json!({"op":"play","tape":"","seat":0,"rev":1,"index":0.1}),
        json!({"op":"save"}),
    ] {
        assert_eq!(send(&mut room, input.clone()), bad, "{input}");
    }
    for side in ["home", "away"] {
        let mut input = start("0000000000000001", 0);
        input[side] = json!("unlisted");
        assert_eq!(send(&mut room, input), json!({"error":"deck"}));
    }
}

#[test]
fn bad_turn_wrong_revision_and_large_indices_never_advance_the_game() {
    let mut room = Room::default();
    let original = send(&mut room, start("fedcba9876543210", 1));
    let tape = original["tape"].as_str().unwrap();
    for (seat, rev, index, code) in [
        (0, 0, 0, "turn"),
        (2, 0, 0, "turn"),
        (0x1_0000_0001, 0, 0, "turn"),
        (1, 1, 0, "rev"),
        (1, 0x1_0000_0000, 0, "rev"),
        (1, u64::MAX, 0, "rev"),
        (1, 0, 0x1_0000_0000, "index"),
        (1, 0, u64::MAX, "index"),
        (
            1,
            0,
            original["packets"][1]["source"].as_array().unwrap().len() as u64,
            "index",
        ),
    ] {
        assert_eq!(
            send(&mut room, play(tape, seat, rev, index)),
            json!({"error":code})
        );
        assert_eq!(send(&mut room, sync(tape)), original);
    }
    let moved = send(&mut room, play(tape, 1, 0, 0));
    let mut game = Game::preset("meo", "ai-hoi", 0xfedcba9876543210, 1).unwrap();
    game.select(0, 0).unwrap();
    verify(&moved, &game);
    // A worker can interleave independent rooms sharing the same isolate.
    let other = send(&mut room, start("fedcba9876543211", 1));
    assert_ne!(moved["tape"], other["tape"]);
    assert_eq!(
        send(&mut room, sync(moved["tape"].as_str().unwrap())),
        moved
    );
    assert_eq!(
        send(&mut room, sync(other["tape"].as_str().unwrap())),
        other
    );
}

#[test]
fn malformed_replay_cannot_substitute_a_custom_deck_or_an_illegal_move() {
    let mut room = Room::default();
    let mut game = Game::preset("meo", "ai-hoi", 42, 0).unwrap();
    game.select(0, 0).unwrap();
    let valid = game.tape();
    let mut custom = valid.clone();
    custom.decks[0].name.push('!');
    let mut reversed = valid.clone();
    reversed.decks[1].main.reverse();
    for changed in [custom, reversed] {
        assert_eq!(
            send(&mut room, sync(&serde_json::to_string(&changed).unwrap())),
            json!({"error":"deck"})
        );
    }
    let mut version = valid.clone();
    version.version += 1;
    let mut first = valid.clone();
    first.first = 2;
    let mut action = valid.clone();
    action.moves[0].from = i32::MAX;
    let mut long = valid.clone();
    long.moves.resize(3001, long.moves[0]);
    for changed in [version, first, action, long] {
        let tape = serde_json::to_string(&changed).unwrap();
        assert_eq!(send(&mut room, sync(&tape)), json!({"error":"tape"}));
        assert_eq!(
            send(&mut room, play(&tape, 0, 0, 0)),
            json!({"error":"tape"})
        );
    }
    let tape = serde_json::to_string(valid).unwrap();
    for bad in [
        String::new(),
        "null".into(),
        "x".repeat(768 * 1024 + 1),
        tape.replacen('{', r#"{"custom":false,"#, 1),
    ] {
        assert_eq!(send(&mut room, sync(&bad)), json!({"error":"tape"}));
    }
    verify(&send(&mut room, sync(&tape)), &game);
}

#[derive(Deserialize)]
struct Clips {
    clips: Vec<Clip>,
}
#[derive(Deserialize)]
struct Clip {
    tape: Replay,
}

#[test]
fn public_turns_track_real_responses_and_an_end_is_final() {
    let clips: Clips = serde_json::from_str(include_str!("../../data/tutorials.json")).unwrap();
    let demo: Clips = serde_json::from_str(include_str!("../../data/showcase.json")).unwrap();
    let mut room = Room::default();
    let mut reactions = 0;
    let mut finished = 0;
    for Clip { tape } in clips.clips.into_iter().chain(demo.clips) {
        let mut game = Game::start(tape.decks.clone(), tape.seed, tape.first).unwrap();
        let mut reply = send(
            &mut room,
            json!({
                "op":"start","home":tape.decks[0].id,"away":tape.decks[1].id,
                "first":tape.first,"seed":format!("{:016x}",tape.seed)
            }),
        );
        for action in &tape.moves {
            let stored = reply["tape"].as_str().unwrap();
            let actor = game.actor() as u64;
            let rev = game.revision() as u64;
            let index = game.actions().iter().position(|a| a == action).unwrap() as u64;
            if game.actor() != game.active() {
                reactions += 1;
                assert_eq!(
                    send(&mut room, play(stored, 1 - actor, rev, index)),
                    json!({"error":"turn"})
                );
                if reactions == 1 {
                    assert_eq!(send(&mut Room::default(), sync(stored)), reply);
                }
            }
            reply = send(&mut room, play(stored, actor, rev, index));
            game.play(*action).unwrap();
            verify(&reply, &game);
        }
        let stored = reply["tape"].as_str().unwrap();
        assert_eq!(send(&mut Room::default(), sync(stored)), reply);
        if game.over() {
            finished += 1;
            for seat in 0..=1 {
                assert_eq!(
                    send(&mut room, play(stored, seat, game.revision() as u64, 0)),
                    json!({"error":"over"})
                );
            }
        }
    }
    assert!(reactions > 0);
    assert!(finished >= 8);
}

#[test]
fn setting_a_card_keeps_both_its_identity_and_hint_private_in_either_seat() {
    let mut room = Room::default();
    for seat in 0..=1 {
        let mut reply = send(&mut room, start("0000000000000069", seat));
        for (rev, (verb, zone, cue)) in [("summon", "units", "setunit"), ("set", "supports", "set")]
            .into_iter()
            .enumerate()
        {
            let owner = &reply["packets"][seat];
            let index = owner["state"]["actions"]
                .as_array()
                .unwrap()
                .iter()
                .position(|a| {
                    a["verb"] == verb && a["to"] == 0 && (verb == "set" || a["guard"] == true)
                })
                .unwrap();
            let id = owner["source"][index].as_i64().unwrap();
            assert!(id >= 0);
            reply = send(
                &mut room,
                play(
                    reply["tape"].as_str().unwrap(),
                    seat as u64,
                    rev as u64,
                    index as u64,
                ),
            );
            let owner = &reply["packets"][seat];
            let other = &reply["packets"][1 - seat];
            assert_eq!(owner["state"]["sides"][seat][zone][0]["id"], id);
            let hidden = &other["state"]["sides"][seat][zone][0];
            assert_eq!(hidden["hidden"], true);
            assert_eq!(hidden["id"], HIDDEN);
            assert_eq!(other["state"]["cues"][0]["kind"], cue);
            assert_eq!(other["state"]["cues"][0]["id"], HIDDEN);
            assert_eq!(other["hint"], -1);
            assert_eq!(other["source"], json!([]));
            assert_eq!(other["via"], json!([]));
            assert_eq!(
                send(&mut Room::default(), sync(reply["tape"].as_str().unwrap())),
                reply
            );
        }
    }
}
