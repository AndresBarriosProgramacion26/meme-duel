use super::*;
use meme_duel_core::{catalog, Game, Replay};

#[test]
fn stalled_host_receives_eighteen_consecutive_guest_moves_in_order() {
    let mut table = Duel::start(
        ["genshin".into(), "ai-hoi".into()],
        0,
        [Style::default(); 2],
    )
    .unwrap();
    // Keep the seed local to this test. The room never accepts a seed over LAN.
    table.current = ask(
        &mut table.room,
        json!({"op":"start","home":"genshin","away":"ai-hoi","first":0,"seed":"00000000000031d9"}),
    )
    .unwrap();
    let mut burst = Vec::new();
    for rev in 0..25 {
        let packet: Value = serde_json::from_str(table.current.packets[0].get()).unwrap();
        let actor = packet["state"]["actor"].as_u64().unwrap() as usize;
        let active: Value = serde_json::from_str(table.current.packets[actor].get()).unwrap();
        let index = u32::try_from(active["hint"].as_u64().unwrap()).unwrap();
        table
            .apply(
                actor,
                Command::Play {
                    round: 1,
                    rev,
                    index,
                },
            )
            .unwrap();
        if rev >= 7 {
            assert_eq!(actor, 1, "expected a guest move at revision {rev}");
            burst.push(table.event(0, false).unwrap());
        }
    }
    // Do not let a fast polling loop mask a full event queue. The producer
    // finishes the entire legal burst before the host UI polls anything.
    let (finished, barrier) = std::sync::mpsc::channel();
    let mut host = crate::Session::spawn(move |ui| {
        let result = burst.into_iter().try_for_each(|event| ui.emit(event));
        finished.send(result).unwrap();
        result
    })
    .unwrap();
    assert_eq!(
        barrier
            .recv_timeout(std::time::Duration::from_secs(5))
            .unwrap(),
        Ok(())
    );
    for rev in 8..=25 {
        let state: Value = serde_json::from_slice(host.poll().unwrap().as_bytes()).unwrap();
        assert_eq!(state["seat"], 0);
        assert_eq!(state["packet"]["state"]["rev"], rev);
    }
}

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
fn all_1024_field_and_familiar_pairs_survive_a_resumed_snapshot() {
    let mut table = Duel::start(["meo".into(), "ai-hoi".into()], 1, [Style::default(); 2]).unwrap();
    let styles = || (0..4).flat_map(|skin| (0..8).map(move |familiar| Style { skin, familiar }));
    for home in styles() {
        for away in styles() {
            table.styles = [home, away];
            let bytes = table.event(1, true).unwrap();
            let frame: State<'_> = serde_json::from_slice(&bytes).unwrap();
            assert_eq!(frame.home_skin, home.skin);
            assert_eq!(frame.away_skin, away.skin);
            assert_eq!(frame.home_familiar, home.familiar);
            assert_eq!(frame.away_familiar, away.familiar);
            assert_eq!(verify_guest(&bytes), Ok(None));
        }
    }
}

#[test]
fn default_styles_and_unknown_ids_are_checked_for_both_seats() {
    let table = Duel::start(["meo".into(), "ai-hoi".into()], 1, [Style::default(); 2]).unwrap();
    let event: Value = serde_json::from_slice(&table.event(1, true).unwrap()).unwrap();
    let verify = |v: &Value| verify_guest(&serde_json::to_vec(v).unwrap());
    for (field, limit) in [
        ("homeSkin", 4),
        ("awaySkin", 4),
        ("homeFamiliar", 8),
        ("awayFamiliar", 8),
    ] {
        assert_eq!(event[field], 0);
        let mut invalid = event.clone();
        for id in [limit, u32::MAX] {
            invalid[field] = json!(id);
            assert_eq!(verify(&invalid), Err(Fault::Request));
        }
        invalid[field] = json!(-1);
        assert_eq!(verify(&invalid), Err(Fault::Protocol));
    }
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
fn hidden_units_never_carry_combat_details_for_either_seat() {
    let table = Duel::start(["meo".into(), "ai-hoi".into()], 1, [Style::default(); 2]).unwrap();
    let valid = table.event(1, false).unwrap();
    let verify = |v: &Value| verify_guest(&serde_json::to_vec(v).unwrap());
    for seat in 0..2 {
        let mut event: Value = serde_json::from_slice(&valid).unwrap();
        let slot = &mut event["packet"]["state"]["sides"][seat]["units"][0];
        slot["hidden"] = json!(true);
        slot["id"] = json!(if seat == 1 { 101 } else { -1 });
        assert_eq!(verify(&event), Ok(None));
        for (key, value) in [
            ("mods", json!([{"id":101,"atk":300,"def":0}])),
            ("spent", json!(true)),
            ("pierce", json!(true)),
        ] {
            let mut changed = event.clone();
            changed["packet"]["state"]["sides"][seat]["units"][0][key] = value;
            assert_eq!(verify(&changed), Err(Fault::Protocol), "{seat} {key}");
            let visible = &mut changed["packet"]["state"]["sides"][seat]["units"][0];
            visible["hidden"] = json!(false);
            visible["id"] = json!(101);
            assert_eq!(verify(&changed), Ok(None));
        }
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
