use super::*;
use meme_duel_core::{catalog, Game, Replay};

#[test]
fn each_preset_is_identical_to_the_authoritative_private_view() {
    let db = catalog();
    assert_eq!(db.cards.len(), 933);
    assert_eq!(db.decks.len(), 35);
    let mut longest = 0;
    let mut chains = 0;
    let presets: Vec<_> = db.playable_decks().collect();
    assert_eq!(presets.len(), 39);
    for (k, preset) in presets.iter().enumerate() {
        let opponent = presets[(k + 7) % presets.len()];
        let mut table = Duel::start(
            [preset.id.clone(), opponent.id.clone()],
            (k % 2) as u8,
            [Style::default(); 2],
        )
        .unwrap();
        let tape: Replay = serde_json::from_str(&table.current.tape).unwrap();
        let mut oracle = Game::replay(&tape).unwrap();
        for rev in 0..12 {
            let mut suggested = None;
            for seat in [0, 1] {
                let bytes = table.event(seat, false).unwrap();
                longest = longest.max(bytes.len());
                assert_eq!(verify_guest(&bytes).is_ok(), seat == 1);
                let state: Value = serde_json::from_slice(&bytes).unwrap();
                let packet = &state["packet"];
                let view = oracle.view(seat);
                assert!(packet["state"] == serde_json::to_value(&view).unwrap());
                assert_eq!(view.rev, rev);
                if seat == oracle.actor() && !oracle.over() {
                    let pick = packet["hint"].as_u64().unwrap() as usize;
                    assert!(pick < view.actions.len());
                    suggested = Some(pick);
                    if !view.chain.is_empty() {
                        chains += 1;
                    }
                }
            }
            if oracle.over() {
                break;
            }
            let index = suggested.unwrap();
            let seat = oracle.actor();
            table
                .apply(
                    seat,
                    Command::Play {
                        round: 1,
                        rev: rev as u32,
                        index: index as u32,
                    },
                )
                .unwrap();
            oracle.select(rev, index).unwrap();
        }
    }
    println!("39 presets, longest sampled state {longest} bytes, {chains} chain decisions");
}

#[test]
fn detect_crossed_or_visible_private_zones_before_forwarding_to_unity() {
    let table = Duel::start(["meo".into(), "ai-hoi".into()], 1, [Style::default(); 2]).unwrap();
    let mut event: Value = serde_json::from_slice(&table.event(0, false).unwrap()).unwrap();
    event["seat"] = json!(1);
    assert_eq!(
        verify_guest(&serde_json::to_vec(&event).unwrap()),
        Err(Fault::Protocol)
    );
    let valid = table.event(1, false).unwrap();
    for path in [
        "/packet/state/sides/0/hand/0",
        "/packet/state/sides/0/extra/0",
    ] {
        let mut event: Value = serde_json::from_slice(&valid).unwrap();
        *event.pointer_mut(path).unwrap() = json!(123);
        assert_eq!(
            verify_guest(&serde_json::to_vec(&event).unwrap()),
            Err(Fault::Protocol)
        );
    }
    for zone in ["units", "supports"] {
        let mut event: Value = serde_json::from_slice(&valid).unwrap();
        let slot = &mut event["packet"]["state"]["sides"][0][zone][0];
        slot["hidden"] = json!(true);
        slot["id"] = json!(101);
        assert_eq!(
            verify_guest(&serde_json::to_vec(&event).unwrap()),
            Err(Fault::Protocol)
        );
    }
}

#[test]
fn voluntary_end_never_appends_to_tape_or_reuses_last_round_clicks() {
    let mut table = Duel::start(["meo".into(), "ai-hoi".into()], 1, [Style::default(); 2]).unwrap();
    let tape = table.current.tape.clone();
    table
        .apply(0, Command::Surrender { round: 1, rev: 0 })
        .unwrap();
    assert!(table.current.tape == tape);
    for seat in [1, 0] {
        let event: Value = serde_json::from_slice(&table.event(seat, true).unwrap()).unwrap();
        assert_eq!(event["packet"]["state"]["winner"], 1);
        assert_eq!(event["packet"]["state"]["rev"], 0);
        assert!(event["packet"]["state"]["actions"]
            .as_array()
            .unwrap()
            .is_empty());
        table
            .apply(
                seat,
                Command::Rematch {
                    round: 1,
                    deck: if seat == 1 { "meo" } else { "ai-hoi" }.into(),
                },
            )
            .unwrap();
    }
    assert_eq!(table.round, 2);
    assert_eq!(table.first, 0);
    assert_eq!(table.decks, ["ai-hoi", "meo"]);
    assert_eq!(
        table.apply(
            0,
            Command::Play {
                round: 1,
                rev: 0,
                index: 0
            }
        ),
        Err(Fault::Round)
    );
    assert_eq!(table.rev, 0);
}
