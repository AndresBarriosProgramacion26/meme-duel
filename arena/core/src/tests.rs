//! Fixtures below exercise the normal action validator before resolving an effect.
//! Only setup is allowed to change state directly. Full matches use legal stock decks.
use super::*;

#[test]
fn unverified_memes_remain_in_old_recordings_only() {
    let db = catalog();
    let mut held = db
        .cards
        .iter()
        .filter(|c| c.held)
        .map(|c| c.code.as_str())
        .collect::<Vec<_>>();
    held.sort_unstable();
    assert_eq!(held, ["BR-12", "BR-13", "N22", "N4"]);
    for deck in &db.decks {
        db.validate(deck).unwrap();
    }
    let home = db.preset("brainrot").unwrap();
    let away = db.preset("meo").unwrap().clone();
    for code in held {
        let mut historical = home.clone();
        historical.main[16] = card(db.code(code).unwrap()).id.clone();
        let decks = [historical, away.clone()];
        assert!(db.validate(&decks[0]).unwrap_err().contains(code));
        assert!(Game::start(decks.clone(), 75, 0).is_err());
        let mut saved = Replay {
            version: RULESET,
            seed: 75,
            first: 0,
            moves: vec![],
            decks,
        };
        let prior = Game::replay(&saved).unwrap();
        assert_eq!(prior.tape().decks, saved.decks);
        saved.moves.push(prior.actions()[0]);
        assert_eq!(Game::replay(&saved).unwrap().tape().moves, saved.moves);
    }
}

#[test]
fn curated_decks_use_confirmed_memes_and_restore_both_seats() {
    let db = catalog();
    let audit: serde_json::Value =
        serde_json::from_str(include_str!("../../data/meme-review.json")).unwrap();
    let art: serde_json::Value =
        serde_json::from_str(include_str!("../../data/illustrations.json")).unwrap();
    assert_eq!(db.curated.len(), 4);
    assert!(db.preset("verified-unknown").is_none());
    for home in &db.curated {
        let d = &home.deck;
        assert_eq!(db.preset(&d.id), Some(d));
        for id in d.main.iter().chain(&d.extra) {
            let print = card(db.id(id).unwrap());
            assert_eq!(id, &print.id);
            let code = print.code.as_str();
            assert_eq!(audit[code]["status"], "confirmed", "{code}");
            assert_eq!(audit[code]["art"], "match", "{code}");
            assert_ne!(art[code]["mode"], "pending", "{code}");
            assert!(!print.held);
        }
        for away in &db.curated {
            for first in 0..=1 {
                let mut g = Game::preset(&d.id, &away.deck.id, 153, first).unwrap();
                for rev in 0..12 {
                    if g.over() {
                        break;
                    }
                    g.select(rev, 0).unwrap();
                }
                let tape = g.tape();
                assert_eq!(&tape.decks[0], d);
                assert_eq!(tape.decks[1], away.deck);
                let resumed = Game::replay(tape).unwrap();
                assert_eq!(resumed.tape().moves, tape.moves);
                for seat in [0, 1] {
                    assert_eq!(
                        serde_json::to_value(g.view(seat)).unwrap(),
                        serde_json::to_value(resumed.view(seat)).unwrap()
                    );
                }
            }
        }
    }
}

fn pc(code: &str) -> Piece {
    let n = catalog()
        .code(code)
        .unwrap_or_else(|| panic!("code {code}"));
    Piece::new(n, n as u8)
}
fn find(condition: impl Fn(&Card) -> bool) -> Piece {
    let i = catalog()
        .cards
        .iter()
        .position(condition)
        .expect("fixture card");
    Piece::new(i, i as u8)
}
fn sk(skill: Skill) -> Piece {
    find(|c| c.skill == skill)
}
fn game() -> Game {
    let mut g = Game::preset("meo", "ai-hoi", 42, 0).unwrap();
    g.turn = 3;
    for p in &mut g.p {
        p.hand.clear();
        p.extra.clear();
        p.deck = vec![pc("PK4"); 18];
    }
    g
}
fn fighter(piece: Piece, atk: i32) -> Unit {
    let mut u = Unit::new(piece, false);
    u.atk = atk - piece.card().atk;
    u
}
fn set(g: &mut Game, s: Seat, i: usize, pc: Piece) {
    g.p[s].traps[i] = Some(Trap {
        piece: pc,
        set_on: g.turn - 2,
        revealed: false,
        face: false,
        bound: -1,
    })
}
fn select(g: &Game, check: impl Fn(&Action) -> bool) -> Action {
    g.actions().into_iter().find(check).unwrap_or_else(|| {
        panic!(
            "missing action, active side {} turn {} phase {:?}, {} choices",
            g.actor(),
            g.turn,
            g.phase,
            g.actions().len()
        )
    })
}
fn go(g: &mut Game, v: Verb) -> Action {
    let a = select(g, |a| a.verb == v);
    g.play(a).unwrap();
    a
}
fn has(g: &Game, v: Verb) -> bool {
    g.actions().iter().any(|a| a.verb == v)
}

fn check_resolution(g: &Game, expected: &[(&str, usize)]) {
    let v = g.view(0);
    assert!(v.chain.is_empty());
    assert_eq!(v.resolution, g.view(1).resolution);
    let outcomes: Vec<_> = v.resolution.iter().map(|r| (r.outcome, r.cause)).collect();
    assert_eq!(outcomes, expected);
}

fn check_cancel_log(g: &Game, expected: &[(usize, &str)]) {
    for viewer in 0..2 {
        let v = g.view(viewer);
        let mut events = v.cues.iter().filter(|e| e.kind == "cancel");
        for &(number, reason) in expected {
            let link = &v.resolution[number - 1].link;
            let cue = events.next().unwrap();
            assert_eq!(
                (cue.side, cue.id, cue.slot, cue.n),
                (link.side, link.id, -1, 0)
            );
            assert_eq!(cue.text, format!("{reason} • {}", card(link.id as Id).name));
        }
        assert!(events.next().is_none());
    }
}

fn cost_notes(g: &Game, side: Seat) -> Vec<&str> {
    for viewer in 0..2 {
        assert_eq!(g.view(viewer).cues, g.events());
    }
    g.events()
        .iter()
        .filter(|e| e.kind == "cost")
        .map(|e| {
            assert_eq!((e.side, e.id, e.slot, e.target), (side, -1, -1, -1));
            assert!(e.paid.is_empty() && e.entry.is_none());
            e.text.as_str()
        })
        .collect()
}

fn check_lp_cue(g: &Game, side: Seat, value: i32, text: &str) {
    for viewer in 0..2 {
        let v = g.view(viewer);
        let mut losses = v
            .cues
            .iter()
            .filter(|c| c.kind == "damage" && c.side == side);
        let loss = losses.next().unwrap();
        assert_eq!((loss.n, loss.text.as_str()), (value, text));
        assert!(losses.next().is_none());
    }
}

#[test]
fn hand_order_and_reserve_position_do_not_leak_in_public_response() {
    let mut g = game();
    g.p[0].hand = vec![sk(Skill::Boost), pc("PK4")];
    set(&mut g, 1, 1, sk(Skill::Deny));
    go(&mut g, Verb::Summon);
    assert_eq!(g.actor(), 1);
    let view = g.view(1);
    assert_eq!(view.chain[0].id, pc("PK4").id as i32);
    assert_eq!(view.chain[0].from, HIDDEN);
    assert_eq!(view.cues.last().unwrap().slot, HIDDEN);
    assert_eq!(view.sides[0].hand, vec![HIDDEN]);
}

#[test]
fn pass_reports_one_public_link_for_exactly_one_accepted_revision() {
    let mut g = game();
    g.p[0].hand.push(pc("PK4"));
    set(&mut g, 1, 3, sk(Skill::Deny));
    go(&mut g, Verb::Summon);
    let open = g.view(1);
    assert_eq!(open.chain.len(), 1);
    assert!(serde_json::to_value(&open)
        .unwrap()
        .get("resolution")
        .is_none());
    go(&mut g, Verb::Pass);
    check_resolution(&g, &[("applied", 0)]);
    let closed = g.view(1);
    assert_eq!(closed.resolution[0].link, open.chain[0]);
    assert_eq!(closed.rev, open.rev + 1);
    assert_eq!(
        serde_json::to_value(&closed).unwrap()["resolution"],
        serde_json::json!([{"link": open.chain[0], "outcome": "applied", "cause": 0}])
    );
    assert!(g.select(open.rev, 0).is_err());
    assert_eq!(g.view(1), closed);
    go(&mut g, Verb::Battle);
    check_resolution(&g, &[]);
    go(&mut g, Verb::Attack);
    check_resolution(&g, &[]);
    assert!(serde_json::to_value(g.view(0))
        .unwrap()
        .get("resolution")
        .is_none());
}

#[test]
fn resolution_keeps_identical_counters_in_activation_order_including_the_final_reply() {
    for s in 0..2 {
        let mut g = game();
        g.active = s;
        g.p[s].hand.push(sk(Skill::Ping));
        let counter = pc("CP20");
        set(&mut g, 1 - s, 0, counter);
        set(&mut g, s, 1, counter);
        set(
            &mut g,
            1 - s,
            4,
            Piece {
                serial: counter.serial.wrapping_add(1),
                ..counter
            },
        );
        go(&mut g, Verb::Cast);
        go(&mut g, Verb::Trigger);
        let mut two = g.clone();
        go(&mut two, Verb::Pass);
        check_resolution(&two, &[("negated", 2), ("applied", 0)]);
        go(&mut g, Verb::Trigger);
        let open = g.view(s);
        assert_eq!(open.chain.len(), 3);
        assert!(open.resolution.is_empty());
        let mut three = g.clone();
        go(&mut three, Verb::Pass);
        check_resolution(&three, &[("applied", 0), ("negated", 3), ("applied", 0)]);
        assert_eq!(three.p[1 - s].lp, LIFE - 700);
        go(&mut g, Verb::Trigger);
        check_resolution(
            &g,
            &[
                ("negated", 2),
                ("applied", 0),
                ("negated", 4),
                ("applied", 0),
            ],
        );
        assert_eq!(g.p[1 - s].lp, LIFE);
        let mut expected = open.chain;
        expected.push(LinkView {
            side: 1 - s,
            id: counter.id as i32,
            verb: Verb::Trigger,
            from: 4,
            to: HIDDEN,
            target: HIDDEN,
        });
        let links: Vec<_> = g.view(s).resolution.into_iter().map(|r| r.link).collect();
        assert_eq!(links, expected);
    }
}

#[test]
fn phoenix_extra_can_revive_without_recursive_entry_effects() {
    let mut g = game();
    g.p[0].extra.push(pc("OP-E5"));
    g.p[0].field[0] = Some(fighter(pc("5B5"), 1500));
    g.p[0].field[2] = Some(fighter(pc("5B7"), 1500));
    g.p[0].grave.push(find(|c| {
        c.skill == Skill::Draw && c.is_main_unit() && c.atk <= 1400
    }));
    let old = g.p[0].deck.len();
    go(&mut g, Verb::Fuse);
    let p = &g.p[0];
    assert_eq!(p.units().count(), 2);
    assert!(p.units().any(|(_, u)| u.guard && u.skill() == Skill::Draw));
    assert_eq!(p.deck.len(), old);
}

#[test]
fn jam_in_battle_stops_the_next_attack_turn_too() {
    let mut g = game();
    g.p[0].field[0] = Some(fighter(pc("PK4"), 1000));
    set(
        &mut g,
        1,
        0,
        find(|c| c.skill == Skill::Jam && c.style == "quickplay"),
    );
    go(&mut g, Verb::Battle);
    go(&mut g, Verb::Attack);
    go(&mut g, Verb::Trigger);
    check_resolution(&g, &[("lost", 2), ("applied", 0)]);
    check_cancel_log(&g, &[(1, "Mất mục tiêu")]);
    assert!(g.p[0].field[0].unwrap().guard);
    go(&mut g, Verb::End);
    go(&mut g, Verb::End);
    go(&mut g, Verb::Turn);
    go(&mut g, Verb::Battle);
    assert!(!has(&g, Verb::Attack));
    go(&mut g, Verb::End);
    go(&mut g, Verb::End);
    go(&mut g, Verb::Battle);
    assert!(has(&g, Verb::Attack));
}

#[test]
fn reclaimed_grave_target_does_not_redirect_to_next_card() {
    let mut g = game();
    let take = pc("GI1");
    let bystander = pc("PK4");
    g.p[0].hand = vec![sk(Skill::Recover)];
    g.p[0].grave = vec![take, bystander];
    g.p[0].field[0] = Some(fighter(pc("GI4"), 1500));
    set(&mut g, 0, 0, pc("GI6"));
    set(&mut g, 1, 0, sk(Skill::Nope));
    go(&mut g, Verb::Cast);
    go(&mut g, Verb::Trigger);
    go(&mut g, Verb::Trigger);
    check_resolution(&g, &[("lost", 3), ("negated", 3), ("applied", 0)]);
    assert!(g.p[0].hand.iter().any(|p| p.id == take.id));
    assert!(g.p[0].grave.iter().any(|p| p.id == bystander.id));
    assert_eq!(g.p[0].hand.len(), 1);
}

#[test]
fn moving_an_earlier_grave_card_keeps_the_original_target() {
    let mut g = game();
    let take = pc("GI1");
    let host = pc("PK4");
    g.p[0].hand = vec![sk(Skill::Raise)];
    g.p[0].grave = vec![take, host];
    g.p[0].field[0] = Some(fighter(pc("GI4"), 1500));
    set(&mut g, 0, 0, pc("GI6"));
    set(&mut g, 1, 0, sk(Skill::Nope));
    let cast = select(&g, |a| a.verb == Verb::Cast && a.to == 1);
    g.play(cast).unwrap();
    let original = g.view(1).chain[0].clone();
    go(&mut g, Verb::Trigger);
    go(&mut g, Verb::Trigger);
    check_resolution(&g, &[("applied", 0), ("negated", 3), ("applied", 0)]);
    assert_eq!(g.view(1).resolution[0].link, original);
    assert_eq!(original.to, 1);
    assert_eq!(g.p[0].field[1].unwrap().piece.id, host.id);
    assert_eq!(g.p[0].hand.len(), 1);
}

#[test]
fn clean_only_draws_when_target_was_destroyed() {
    let mut g = game();
    g.p[0].hand.push(sk(Skill::Clean));
    set(&mut g, 1, 0, pc("TN15"));
    let count = g.p[0].deck.len();
    go(&mut g, Verb::Cast);
    go(&mut g, Verb::Trigger);
    check_resolution(&g, &[("lost", 2), ("applied", 0)]);
    assert_eq!(g.p[0].deck.len(), count);
    assert!(g.p[1].traps[0].is_none());
}

#[test]
fn responding_with_a_targeted_card_costs_its_slot_even_if_countered() {
    let mut g = game();
    g.p[0].hand.push(sk(Skill::Clean));
    set(&mut g, 0, 0, pc("CP20"));
    set(&mut g, 1, 3, pc("TN15"));
    go(&mut g, Verb::Cast);
    go(&mut g, Verb::Trigger);
    go(&mut g, Verb::Trigger);
    check_resolution(&g, &[("lost", 2), ("negated", 3), ("applied", 0)]);
    check_cancel_log(&g, &[(2, "Bị chặn"), (1, "Mất mục tiêu")]);
    assert_eq!(g.p[0].lp, LIFE);
    assert!(g.p[1].traps[3].is_none());
}

#[test]
fn resolution_separates_game_end_from_an_actual_negation() {
    let mut g = game();
    g.p[0].lp = 600;
    g.p[0].hand.push(pc("PK4"));
    g.p[1].hand.push(pc("N14")); // Surprise deals damage without negating.
    go(&mut g, Verb::Summon);
    go(&mut g, Verb::Hand);
    assert_eq!(g.winner(), 1);
    check_resolution(&g, &[("ended", 0), ("applied", 0)]);
    check_cancel_log(&g, &[(1, "Chưa xử lý")]);
    let hand = &g.view(0).resolution[1].link;
    assert_eq!(
        (hand.verb, hand.from, hand.to, hand.target),
        (Verb::Hand, HIDDEN, HIDDEN, HIDDEN)
    );

    let mut g = game();
    g.p[0].lp = 500;
    g.p[0].field[0] = Some(fighter(pc("PK4"), 1200));
    set(&mut g, 1, 0, sk(Skill::Reflect));
    go(&mut g, Verb::Battle);
    go(&mut g, Verb::Attack);
    go(&mut g, Verb::Trigger);
    assert_eq!(g.winner(), 1);
    check_resolution(&g, &[("negated", 2), ("applied", 0)]);
    check_cancel_log(&g, &[(1, "Bị chặn")]);

    let mut g = game();
    g.p[0].deck.clear();
    g.p[0].hand = vec![sk(Skill::Filter), pc("PK4")];
    set(&mut g, 1, 1, sk(Skill::Nope));
    go(&mut g, Verb::Cast);
    go(&mut g, Verb::Pass);
    ended_on_empty_deck(&g, 0);
    check_resolution(&g, &[("applied", 0)]);
}

#[test]
fn simultaneous_trade_excludes_the_fallen_target() {
    let mut g = game();
    g.p[0].field[0] = Some(fighter(pc("CW12"), 1600));
    g.p[1].field[0] = Some(fighter(pc("PK4"), 1600));
    g.p[1].field[1] = Some(fighter(pc("PK4"), 1200));
    go(&mut g, Verb::Battle);
    go(&mut g, Verb::Attack);
    assert_eq!(g.p[0].units().count() + g.p[1].units().count(), 0);
    assert_eq!(g.p[0].lp + g.p[1].lp, 2 * LIFE);
}

#[test]
fn thorns_resolves_before_lp_based_attack_calculation() {
    let mut g = game();
    let pc =
        find(|c| c.skill == Skill::Comeback && !matches!(c.route, Route::Finish | Route::Rival));
    g.p[0].field[0] = Some(fighter(pc, 1200));
    g.p[1].field[0] = Some(fighter(sk(Skill::Thorns), 1600));
    go(&mut g, Verb::Battle);
    go(&mut g, Verb::Attack);
    assert_eq!(g.p[0].lp, LIFE - 400);
    assert_eq!(g.p[1].lp, LIFE - 300);
    assert!(g.p[0].field[0].is_some() && g.p[1].field[0].is_none());
}

fn from_id(id: Id) -> Piece {
    Piece::new(id, id as u8)
}
fn as_level(n: i32, tuner: bool) -> Piece {
    find(|c| c.is_main_unit() && c.level == n && c.tuner == tuner)
}
fn themed(c: &Card) -> Piece {
    find(|m| m.is_main_unit() && m.level <= 4 && m.id != c.id && m.related(c))
}
fn prepare_extra(g: &mut Game, host: Piece) {
    let c = host.card();
    let mut pool = Vec::new();
    match c.style.as_str() {
        "link" => {
            pool.push(themed(c));
            for _ in 1..c.level {
                pool.push(pc("PK4"))
            }
        }
        "fusion" => {
            pool.push(themed(c));
            for _ in 1..c.fusion_count() {
                pool.push(pc("PK4"))
            }
        }
        "xyz" => pool.resize(c.materials, as_level(c.level, false)),
        "synchro" => {
            let pair = (1..c.level)
                .find(|l| {
                    [(*l, true), (c.level - l, false)]
                        .iter()
                        .all(|&(level, tuner)| {
                            catalog()
                                .cards
                                .iter()
                                .any(|m| m.is_main_unit() && m.tuner == tuner && m.level == level)
                        })
                })
                .unwrap_or_else(|| panic!("No exact levels for {}", c.code));
            pool.extend([as_level(pair, true), as_level(c.level - pair, false)]);
        }
        style => panic!("unknown {style}"),
    }
    for (i, mut piece) in pool.into_iter().enumerate() {
        piece.serial = i as u8;
        g.p[0].field[i] = Some(fighter(piece, 800));
    }
    g.p[0].extra.push(host)
}
fn prepare_ritual(g: &mut Game, host: Piece) {
    let c = host.card();
    let spell = from_id(catalog().id(&c.ritual).unwrap());
    match c.code.as_str() {
        "PK5" => g.p[0].hand = vec![host, spell, pc("PK4")],
        "PK16" => g.p[0].hand = vec![pc("PK18"), spell, host],
        _ => g.p[0].hand = vec![pc("5B5"), host, spell, pc("5B7")],
    }
}
#[test]
fn every_active_print_can_be_played_through_the_validator() {
    let basic = game();
    let mut count = [0usize; 3];
    for (id, c) in catalog().cards.iter().enumerate() {
        let mut g = basic.clone();
        let subject = from_id(id);
        let (verb, event) = match c.kind {
            Kind::Monster => {
                count[0] += 1;
                if c.extra {
                    prepare_extra(&mut g, subject);
                    (Verb::Fuse, "extra")
                } else if c.style == "ritual" {
                    prepare_ritual(&mut g, subject);
                    (Verb::Ritual, "summon")
                } else {
                    g.p[0].hand.push(subject);
                    for slot in g.p[0].field.iter_mut().take(c.tributes()) {
                        *slot = Some(fighter(pc("PK4"), 200))
                    }
                    (Verb::Summon, "summon")
                }
            }
            Kind::Spell => {
                count[1] += 1;
                match c.skill {
                    Skill::Merge => {
                        let host = find(|k| k.style == "fusion" && k.fusion_count() == 2);
                        prepare_extra(&mut g, host);
                        g.p[0].hand.push(subject);
                        (Verb::Merge, "spell")
                    }
                    Skill::Rite => {
                        let host = find(|k| k.is_monster() && k.ritual == c.id);
                        prepare_ritual(&mut g, host);
                        (Verb::Ritual, "spell")
                    }
                    _ => {
                        g.p[0].lp = LIFE - 1700;
                        g.p[0].hand = vec![subject, pc("PK4")];
                        g.p[0].field[0] = Some(fighter(pc("PK4"), 500));
                        g.p[0].grave = vec![pc("PK4"), sk(Skill::Ping)];
                        g.p[1].field[0] = Some(fighter(pc("PK4"), 1000));
                        set(&mut g, 1, 1, sk(Skill::Boost));
                        (Verb::Cast, "spell")
                    }
                }
            }
            Kind::Trap => {
                count[2] += 1;
                set(&mut g, 1, 2, subject);
                match c.skill.window() {
                    Window::Entry if c.skill == Skill::Intercept => {
                        g.p[0]
                            .hand
                            .push(find(|m| m.is_main_unit() && m.route == Route::Chase));
                        g.p[1].field[1] = Some(fighter(pc("PK4"), 500));
                        go(&mut g, Verb::Special);
                    }
                    Window::Entry => {
                        g.p[0].hand.push(pc("PK4"));
                        go(&mut g, Verb::Summon);
                    }
                    Window::Attack => {
                        g.p[0].field[0] = Some(fighter(pc("PK4"), 1300));
                        go(&mut g, Verb::Battle);
                        go(&mut g, Verb::Attack);
                    }
                    _ => {
                        g.p[0].hand.push(sk(Skill::Ping));
                        go(&mut g, Verb::Cast);
                    }
                }
                (Verb::Trigger, "trap")
            }
        };
        let action = g
            .actions()
            .into_iter()
            .find(|a| a.verb == verb && !a.guard)
            .unwrap_or_else(|| panic!("{} never offered {verb:?}", c.code));
        g.play(action).unwrap();
        assert!(
            g.events()
                .iter()
                .any(|e| e.kind == event && e.id == id as i32),
            "{} no resolved event {event}: {:?}",
            c.code,
            g.events()
        );
        assert!(g.intent.is_none(), "{} stuck", c.code)
    }
    assert_eq!(count.iter().sum::<usize>(), 933);
    eprintln!(
        "Resolved {} monsters, {} spells, {} traps",
        count[0], count[1], count[2]
    );
}

#[test]
fn merge_gains_its_support_bonus_after_host_arrives() {
    let mut g = game();
    let spell = pc("BR-15");
    let host = find(|c| {
        c.style == "fusion"
            && c.related(spell.card())
            && c.skill != Skill::Burn
            && c.skill != Skill::Pop
            && c.fusion_count() == 2
    });
    g.p[0].extra.push(host);
    g.p[0].hand = vec![themed(host.card()), spell, pc("PK4")];
    let action = select(&g, |a| a.verb == Verb::Merge);
    let mut denied = g.clone();
    set(&mut denied, 1, 0, sk(Skill::Nope));
    denied.play(action).unwrap();
    assert!(cost_notes(&denied, 0).is_empty());
    go(&mut denied, Verb::Trigger);
    assert!(cost_notes(&denied, 0).is_empty());
    assert_eq!(denied.p[0].hand, [themed(host.card()), pc("PK4")]);
    assert_eq!(denied.p[0].extra, [host]);
    g.play(action).unwrap();
    assert!(cost_notes(&g, 0).is_empty());
    assert_eq!(g.p[1].lp, LIFE - 300);
    assert_eq!(g.p[0].field[action.to as usize].unwrap().piece.id, host.id);
    assert!(g.p[0].grave.iter().any(|v| v.id == spell.id));
}

// Count physical copies in every zone, including cards committed to a pending
// chain. A serial can be seen once only and can never change its print ID.
fn check_pieces(g: &Game, s: Seat, expected: &[Id]) {
    let p = &g.p[s];
    let mut seen = 0u64;
    let mut record = |piece: Piece| {
        assert_eq!(
            piece.id, expected[piece.serial as usize],
            "print changed on side {s}"
        );
        let bit = 1u64 << piece.serial;
        assert_eq!(
            seen & bit,
            0,
            "duplicate {:?} on side {s}, move {}",
            piece,
            g.revision()
        );
        seen |= bit;
    };
    for &piece in p.hand.iter().chain(&p.deck) {
        assert!(!piece.card().extra);
        record(piece)
    }
    for &piece in &p.extra {
        assert!(piece.card().extra);
        record(piece)
    }
    for &piece in &p.high {
        assert!(piece.card().scale > 0);
        record(piece)
    }
    for &piece in p.grave.iter().chain(&p.banished) {
        record(piece)
    }
    if let Some(piece) = p.ground {
        assert_eq!(piece.card().style, "field");
        record(piece)
    }
    for (k, t) in p.traps.iter().enumerate() {
        let Some(t) = t else { continue };
        let c = t.piece.card();
        if c.is_monster() {
            assert!(t.face && c.scale > 0 && (k == 0 || k == MAIN - 1))
        }
        if t.bound >= 0 {
            assert!(t.face && c.style == "equip");
            assert!(p.field[t.bound as usize].is_some_and(|u| !u.hidden));
        }
        record(t.piece)
    }
    assert!(p.normal <= 2 && (0..=LIFE).contains(&p.lp));
    assert!(p.field[MAIN..].iter().flatten().count() <= 1);
    for (k, slot) in p.field.iter().enumerate() {
        if let Some(u) = slot {
            assert!(u.piece.card().is_monster() && u.attacks <= 2);
            assert!(!u.hidden || u.guard);
            if u.piece.card().is_link() {
                assert!(!u.guard);
                assert_eq!(g.stats(s, k).1, 0)
            }
            if k >= MAIN {
                assert!(g.p[1 - s].field[k].is_none())
            }
            record(u.piece)
        }
        for &piece in &p.overlay[k] {
            assert_eq!(slot.unwrap().piece.card().style, "xyz");
            assert!(piece.card().is_monster());
            record(piece)
        }
    }
    if let Some(i) = &g.intent {
        if i.actor == s && i.act.verb != Verb::Attack {
            record(i.piece);
            for &m in &i.materials {
                record(m)
            }
        }
        for r in &i.replies {
            if s == r.side {
                record(r.piece)
            }
        }
    }
    assert_eq!(
        seen,
        (1u64 << expected.len()) - 1,
        "missing card for side {s}, move {}",
        g.revision()
    );
}

fn check_private_zones(p: &SideView) {
    assert!(p.hand.iter().chain(&p.extra).all(|&id| id == HIDDEN));
    for unit in &p.units {
        if unit.hidden {
            assert_eq!((unit.id, unit.atk, unit.def), (HIDDEN, 0, 0));
            assert!(unit.overlay.is_empty() && !unit.shield && !unit.muted && !unit.frozen)
        }
    }
    for t in &p.supports {
        if t.hidden && !t.exposed {
            assert_eq!(t.id, HIDDEN)
        }
    }
}

fn check_stat_mods(g: &Game, v: &View, other: &View) {
    for (s, side) in v.sides.iter().enumerate() {
        for (i, u) in side.units.iter().enumerate() {
            let rival = &other.sides[s].units[i];
            assert_eq!(u.mods, rival.mods);
            assert_eq!(u.spent, rival.spent);
            assert_eq!(u.pierce, rival.pierce);
            if u.empty() || u.hidden {
                assert!(u.mods.is_empty() && !u.spent && !u.pierce);
                continue;
            }
            let c = card(u.id as Id);
            let (mut atk, mut def) = (c.atk, c.def);
            for (n, m) in u.mods.iter().enumerate() {
                assert_ne!((m.atk, m.def), (0, 0));
                assert!(u.mods[..n].iter().all(|old| old.id != m.id));
                assert!(
                    m.id == -1
                        || m.id >= 0
                            && (side.ground == m.id
                                || side.units.iter().any(|a| !a.hidden && a.id == m.id)
                                || side.supports.iter().any(|t| !t.hidden && t.id == m.id))
                );
                assert!(!c.is_link() || m.def == 0);
                atk += m.atk;
                def += m.def;
            }
            assert_eq!((atk, def), (u.atk, u.def), "{}", c.code);
            assert_eq!((u.atk, u.def), g.stats(s, i));
        }
    }
}

fn check_fog(g: &Game, v: &View) {
    let foe = 1 - v.actor;
    let waiting = g.view(foe);
    check_stat_mods(g, v, &waiting);
    check_private_zones(&v.sides[foe]);
    check_private_zones(&waiting.sides[v.actor]);
    assert!(waiting.actions.is_empty());
    assert_eq!(waiting.chain, v.chain);
    assert_eq!(waiting.resolution, v.resolution);
    assert!(v.chain.is_empty() || v.resolution.is_empty());
    for (i, item) in v.resolution.iter().enumerate() {
        let n = i + 1;
        assert!(item.cause == 0 || (n < item.cause && item.cause <= v.resolution.len()));
        match item.outcome {
            "negated" => {
                assert_eq!(item.cause, n + 1);
                assert_eq!(v.resolution[n].outcome, "applied");
            }
            "applied" | "ended" => assert_eq!(item.cause, 0),
            "lost" => assert_eq!(i, 0),
            _ => panic!("unexpected chain outcome"),
        }
    }
    assert_eq!(waiting.cues, v.cues);
    for cue in &v.cues {
        if !cue.paid.is_empty() {
            assert!(matches!(cue.kind, "summon" | "extra"));
            assert!(cue.entry.is_some());
            for x in &cue.paid {
                assert!((HIDDEN..SLOTS as i32).contains(&x.slot) && x.id >= 0);
            }
        }
        if matches!(cue.kind, "draw" | "set" | "setunit") {
            assert_eq!(cue.id, HIDDEN);
        }
    }
    if let Some(i) = &g.intent {
        assert_eq!(v.chain.len(), 1 + i.replies.len());
        assert_eq!(v.actor, 1 - i.current().0);
        assert!(v
            .actions
            .iter()
            .all(|a| matches!(a.verb, Verb::Pass | Verb::Trigger | Verb::Hand)));
        assert!(v.actions.len() > 1);
    }
}

fn random_deck(rng: &mut Rng, base: &Deck) -> Deck {
    let mut order: Vec<_> = catalog()
        .cards
        .iter()
        .filter(|c| c.limit > 0 && !c.held)
        .collect();
    rng.shuffle(&mut order);
    let pick = |extra: bool, n| {
        order
            .iter()
            .filter(|c| c.extra == extra)
            .take(n)
            .map(|c| c.id.clone())
            .collect()
    };
    Deck {
        main: pick(false, 40),
        extra: pick(true, 15),
        ..base.clone()
    }
}

// Run both starting seats for each preset with deterministic legal choices.
// Increase MEME_RULE_ROUNDS for a longer run with mixed, non-preset decks too.
#[test]
fn legal_games_conserve_every_copy_and_replay_exactly() {
    let rounds = std::env::var("MEME_RULE_ROUNDS")
        .ok()
        .and_then(|n| n.parse::<usize>().ok())
        .unwrap_or(2)
        .max(2);
    let decks = &catalog().decks;
    let mut steps = 0;
    let mut max_steps = 0;
    let mut longest = 0;
    for n in 0..rounds * decks.len() {
        let (idx, round) = (n % decks.len(), n / decks.len());
        let seed = 0xa11c_e123 + (idx + decks.len() * (round / 2)) as u64;
        let mut rng = Rng(seed ^ 0x55aa);
        let mut pair = [
            decks[idx].clone(),
            decks[(idx * 11 + 19 + round / 2) % decks.len()].clone(),
        ];
        if round % 4 >= 2 {
            pair = pair.map(|d| random_deck(&mut rng, &d))
        }
        let expected = pair.each_ref().map(|d| {
            d.main
                .iter()
                .chain(&d.extra)
                .map(|id| catalog().id(id).unwrap())
                .collect::<Vec<_>>()
        });
        let mut g = Game::start(pair, seed, round % 2).unwrap();
        let mut reviewed_chain = false;
        loop {
            for (s, ids) in expected.iter().enumerate() {
                check_pieces(&g, s, ids)
            }
            let v = g.view(g.actor());
            check_fog(&g, &v);
            if g.over() {
                assert!(v.actions.is_empty() && g.intent.is_none());
                assert_eq!(v.cues.last().map(|e| e.kind), Some("finish"));
                assert_eq!(v.cues.iter().filter(|e| e.kind == "finish").count(), 1);
                break;
            }
            assert!(
                g.revision() < Replay::MAX_MOVES && !v.actions.is_empty(),
                "seed {seed} round {round} stalled"
            );
            longest = longest.max(v.chain.len());
            let k = rng.roll(v.actions.len() as u64) as usize - 1;
            let a = v.actions[k];
            assert_ne!(v.source(a), HIDDEN);
            g.play(a).unwrap();
            if v.chain.is_empty() || g.intent.is_some() {
                assert!(g.resolution.is_empty());
            } else {
                let added = usize::from(a.verb != Verb::Pass);
                assert_eq!(g.resolution.len(), v.chain.len() + added);
                for (live, settled) in v.chain.iter().zip(&g.resolution) {
                    assert_eq!(live, &settled.link);
                }
                if !reviewed_chain {
                    let reviewed = Game::replay(g.tape()).unwrap();
                    assert_eq!(reviewed.resolution, g.resolution);
                    reviewed_chain = true;
                }
            }
        }
        let copy = Game::replay(g.tape()).unwrap();
        for s in 0..2 {
            assert_eq!(copy.view(s), g.view(s))
        }
        assert_eq!(
            copy, g,
            "hidden zones, RNG and pending state must also agree"
        );
        steps += g.revision();
        max_steps = max_steps.max(g.revision());
    }
    eprintln!(
        "{} legal games, {} moves, max {} moves/game, longest chain {} cards",
        rounds * decks.len(),
        steps,
        max_steps,
        longest
    );
}

#[test]
fn each_player_draws_at_the_start_even_on_the_opening_turn() {
    let decks = &catalog().decks;
    for (index, deck) in decks.iter().enumerate() {
        for first in 0..=1 {
            let mut g = Game::start([deck.clone(), deck.clone()], index as u64, first).unwrap();
            for (s, p) in g.p.iter().enumerate() {
                assert_eq!(p.hand.len(), if s == first { 6 } else { 5 });
                assert!(p.hand[..5]
                    .iter()
                    .any(|p| p.card().is_main_unit() && p.card().level <= 4));
                assert_eq!(p.hand.len() + p.deck.len(), 40);
            }
            assert_eq!(
                g.events()
                    .iter()
                    .filter(|e| e.kind == "draw" && e.id == HIDDEN)
                    .count(),
                1
            );
            assert!(!has(&g, Verb::Battle));
            go(&mut g, Verb::End);
            assert_eq!(g.active(), 1 - first);
            assert!(g.p.iter().all(|p| p.hand.len() == 6 && p.deck.len() == 34));
            assert!(has(&g, Verb::Battle));
            assert_eq!(Game::replay(g.tape()).unwrap().view(first), g.view(first));
        }
    }
}

#[test]
fn counter_chain_alternates_priority_and_never_refunds_denied_costs() {
    let mut g = game();
    g.p[0].hand.push(pc("PK4"));
    set(&mut g, 0, 1, sk(Skill::Counter));
    set(&mut g, 0, 3, sk(Skill::Clap));
    set(&mut g, 1, 1, sk(Skill::Deny));
    set(&mut g, 1, 3, sk(Skill::Counter));
    go(&mut g, Verb::Summon);
    assert_eq!(g.p[0].normal, 0);
    go(&mut g, Verb::Trigger);
    assert_eq!(g.p[1].lp, LIFE - 600);
    assert_eq!(g.actor(), 0);
    let v = g.view(0);
    assert_eq!(v.actions.len(), 2);
    assert_eq!(card(v.source(v.actions[0]) as Id).speed, 3);
    assert_eq!(v.actions[1].verb, Verb::Pass);
    go(&mut g, Verb::Trigger);
    assert_eq!(g.actor(), 1);
    assert_eq!(
        g.view(1).chain.iter().map(|x| x.side).collect::<Vec<_>>(),
        [0, 1, 0]
    );
    let mut decline = g.clone();
    go(&mut decline, Verb::Pass);
    assert_eq!(decline.p[0].units().count(), 1);
    assert_eq!(decline.p[1].lp, LIFE - 600);
    go(&mut g, Verb::Trigger);
    assert_eq!(g.p[0].units().count(), 0);
    assert_eq!(g.p[0].grave.last().unwrap().id, pc("PK4").id);
    assert_eq!(g.p[1].lp, LIFE - 600);
    assert!(g.p[0].traps[3].is_some());
}

#[test]
fn a_counter_spell_can_stop_a_quick_response_before_its_target_moves() {
    let mut g = game();
    g.p[0].field[2] = Some(fighter(pc("PK4"), 1100));
    set(&mut g, 1, 3, sk(Skill::Return));
    set(&mut g, 0, 3, sk(Skill::Nope));
    go(&mut g, Verb::Battle);
    go(&mut g, Verb::Attack);
    go(&mut g, Verb::Trigger);
    assert_eq!(g.actor(), 0);
    go(&mut g, Verb::Trigger);
    check_resolution(&g, &[("applied", 0), ("negated", 3), ("applied", 0)]);
    assert_eq!(g.p[1].lp, LIFE - 1100);
    assert_eq!(g.p[0].field[2].unwrap().attacks, 1);
    assert_eq!(g.p[0].hand.len(), 1);
}

#[test]
fn payment_requires_more_than_the_price_and_is_spent_before_response() {
    for (skill, cost) in [(Skill::Exile, 800), (Skill::Revenge, 600)] {
        let mut g = game();
        g.p[0].lp = cost;
        g.p[0].hand.push(sk(skill));
        for p in &mut g.p {
            p.field[0] = Some(fighter(pc("PK4"), 700))
        }
        set(&mut g, 1, 0, sk(Skill::Nope));
        assert!(!has(&g, Verb::Cast));
        g.p[0].lp += 1;
        go(&mut g, Verb::Cast);
        assert_eq!(g.p[0].lp, 1);
        check_lp_cue(&g, 0, cost, &format!("Trả {cost} LP"));
        assert!(!g.view(1).sides[0].units[0].pierce);
        go(&mut g, Verb::Trigger);
        assert_eq!(g.p[0].lp, 1);
        assert!(g.events().iter().all(|e| !e.text.starts_with("Trả ")));
        assert!(!g.view(0).sides[0].units[0].pierce);
        assert!(g.p[1].banished.is_empty());
        assert_eq!(g.stats(0, 0).0, 700);
    }
    for (skill, cost) in [(Skill::Deny, 600), (Skill::Silence, 800)] {
        for excess in 0..=1 {
            let mut g = game();
            g.p[1].lp = cost + excess;
            g.p[0].hand.push(pc("PK4"));
            set(&mut g, 1, 1, sk(skill));
            go(&mut g, Verb::Summon);
            assert_eq!(has(&g, Verb::Trigger), excess == 1);
            if excess == 1 {
                go(&mut g, Verb::Trigger);
                check_lp_cue(&g, 1, cost, &format!("Trả {cost} LP"));
                assert!(cost_notes(&g, 0).is_empty());
                assert_eq!(g.p[1].lp, 1)
            }
        }
    }
}

#[test]
fn free_spell_keeps_ordinary_damage_and_logs_no_activation_fee() {
    let mut g = game();
    g.p[0].hand.push(sk(Skill::Ping));
    g.p[1].lp = 200;
    go(&mut g, Verb::Cast);
    check_lp_cue(&g, 1, 200, "−200 LP");
    assert!(g.events().iter().all(|e| !e.text.starts_with("Trả ")));
    assert!(cost_notes(&g, 0).is_empty());
    assert_eq!(g.events().last().unwrap().kind, "finish");
}

#[test]
fn hand_counter_keeps_hand_positions_private_and_filter_pays_before_it() {
    let mut g = game();
    let filter = sk(Skill::Filter);
    g.p[0].hand = vec![filter, pc("PK4"), filter];
    set(&mut g, 0, 1, sk(Skill::Counter));
    g.p[1].hand = vec![pc("PK4"), pc("AH-02")];
    go(&mut g, Verb::Cast);
    assert_eq!(g.p[0].grave[0].id, pc("PK4").id);
    let root = &g.view(1).chain[0];
    assert_eq!((root.from, root.to), (HIDDEN, HIDDEN));
    go(&mut g, Verb::Hand);
    let reply = &g.view(0).chain[1];
    assert_eq!((reply.verb, reply.from), (Verb::Hand, HIDDEN));
    go(&mut g, Verb::Pass);
    check_resolution(&g, &[("negated", 2), ("applied", 0)]);
    let settled = g.view(0).resolution;
    assert_eq!(settled[0].link, *root);
    assert_eq!(settled[1].link, *reply);
    assert_eq!(g.p[0].grave.len(), 2);
    assert_eq!(g.p[0].hand.len(), 1);
    assert_eq!(g.p[0].deck.len(), 18);
    g.p[0].hand.push(pc("PK4"));
    assert!(!has(&g, Verb::Cast));
}

#[test]
fn no_just_set_response_and_trap_lock_still_allows_quick_spells() {
    let mut g = game();
    g.p[0].hand = vec![sk(Skill::Counter), sk(Skill::Jam), sk(Skill::Ping)];
    set(&mut g, 1, 0, sk(Skill::Nope));
    g.p[1].field[1] = Some(fighter(pc("PK4"), 200));
    go(&mut g, Verb::Set);
    go(&mut g, Verb::Set);
    assert!(!has(&g, Verb::Open));
    go(&mut g, Verb::Cast);
    go(&mut g, Verb::Trigger);
    assert!(g.intent.is_none());
    assert_eq!(g.p[1].lp, LIFE);

    let mut g = game();
    g.p[1].hand.push(pc("AH-02"));
    set(&mut g, 1, 0, sk(Skill::Kick));
    set(&mut g, 1, 1, sk(Skill::Jam));
    g.p[0].field[0] = Some(fighter(pc("PK4"), 1200));
    g.p[0].hand = vec![sk(Skill::Quiet), sk(Skill::Ping)];
    go(&mut g, Verb::Cast);
    assert!(has(&g, Verb::Hand));
    go(&mut g, Verb::Pass);
    assert!(g.p[1].locked);
    go(&mut g, Verb::Cast);
    assert!(g.intent.is_none());
    go(&mut g, Verb::Battle);
    go(&mut g, Verb::Attack);
    let a = go(&mut g, Verb::Trigger);
    assert_eq!(a.from, 1);
    assert!(g.p[0].field[0].unwrap().guard);
    go(&mut g, Verb::End);
    assert!(!g.p[1].locked);
}

#[test]
fn continuous_traps_stay_in_their_slot_and_grant_defense_until_removed() {
    let mut n = 0;
    for (id, c) in catalog().cards.iter().enumerate() {
        if c.kind != Kind::Trap || c.style != "continuous" {
            continue;
        }
        n += 1;
        let mut g = game();
        let ally = themed(c);
        g.p[1].field[0] = Some(fighter(ally, 1200));
        set(&mut g, 1, 3, from_id(id));
        g.p[0].field[1] = Some(fighter(pc("PK4"), 2000));
        g.p[0].hand = vec![sk(Skill::Ping), sk(Skill::Clean)];
        let before = g.stats(1, 0).1;
        if c.skill.window() == Window::Attack {
            go(&mut g, Verb::Battle);
            go(&mut g, Verb::Attack);
        } else {
            go(&mut g, Verb::Cast);
        }
        go(&mut g, Verb::Trigger);
        assert_eq!(g.stats(1, 0).1, before + 250, "{}", c.code);
        assert!(g.p[1].traps[3].is_some_and(|t| t.face && t.piece.id == id));
        if g.phase == Phase::Battle {
            go(&mut g, Verb::Encore);
        }
        let clear = select(&g, |a| a.verb == Verb::Cast && a.to == 3);
        g.play(clear).unwrap();
        assert!(g.p[1].traps[3].is_none());
        assert!(g.stats(1, 0).1 <= before);
        assert_eq!(g.p[1].grave.last().unwrap().id, id)
    }
    assert_eq!(n, 9);
}

#[test]
fn signals_do_not_stack_and_set_monsters_wait_for_a_manual_flip() {
    let mut g = game();
    g.p[0].hand = vec![pc("GI5"), pc("GI5"), sk(Skill::Reload), sk(Skill::Draw)];
    go(&mut g, Verb::Summon);
    go(&mut g, Verb::Cast);
    assert_eq!(g.p[0].normal, 1);
    go(&mut g, Verb::Summon);
    assert!(!has(&g, Verb::Summon));

    let mut g = game();
    g.p[0].hand.push(pc("NR2"));
    let a = select(&g, |a| a.verb == Verb::Summon && a.guard);
    g.play(a).unwrap();
    assert_eq!(g.p[0].deck.len(), 18);
    assert!(!has(&g, Verb::Flip));
    go(&mut g, Verb::End);
    go(&mut g, Verb::End);
    assert_eq!(g.p[0].deck.len(), 17);
    go(&mut g, Verb::Flip);
    assert_eq!(g.p[0].deck.len(), 16);
    assert!(!has(&g, Verb::Turn));
}

#[test]
fn ritual_uses_the_selected_host_and_material_in_any_hand_order() {
    let keys = [pc("PK4"), pc("PK5"), pc("PK13")];
    for order in [
        [0, 1, 2],
        [1, 0, 2],
        [1, 2, 0],
        [2, 0, 1],
        [0, 2, 1],
        [2, 1, 0],
    ] {
        for from_set in [true, false] {
            let mut g = game();
            g.p[0].hand = order.map(|i| keys[i]).to_vec();
            if from_set {
                go(&mut g, Verb::Set);
            }
            g.p[0].hand.insert(1, pc("PK18"));
            set(&mut g, 1, 2, sk(Skill::Nope));
            let a = go(&mut g, Verb::Ritual);
            assert_eq!(a.reserve, from_set);
            assert_eq!(g.p[0].hand.len(), 3);
            assert_eq!(
                g.view(1).chain[0].from,
                if from_set { a.via } else { HIDDEN }
            );
            assert!(g.view(1).cues.iter().all(|c| c.paid.is_empty()));
            let mut denied = g.clone();
            go(&mut denied, Verb::Trigger);
            assert!(denied.view(1).cues.iter().all(|c| c.paid.is_empty()));
            assert_eq!(denied.p[0].hand.len(), 3);
            assert_eq!(denied.p[0].grave[0].id, keys[2].id);
            go(&mut g, Verb::Pass);
            let v = g.view(1);
            let arrival = v
                .cues
                .iter()
                .find(|e| e.entry == Some(Verb::Ritual))
                .unwrap();
            assert_eq!(
                arrival.paid,
                vec![Offering {
                    id: keys[0].id as i32,
                    slot: HIDDEN
                }]
            );
            assert_eq!(g.p[0].field[0].unwrap().piece.id, keys[1].id);
            assert_eq!(g.p[0].hand, [pc("PK18")]);
            assert_eq!(g.p[0].grave.len(), 2);
            assert_eq!(g.p[0].grave[0].id, keys[0].id);
        }
    }
}

#[test]
fn level_ritual_excludes_ranks_links_and_unnecessary_tributes() {
    let mut g = game();
    g.p[0].hand = vec![pc("TG-11"), pc("PK4"), pc("TG-13"), pc("5B5")];
    g.p[0].field[0] = Some(fighter(pc("JJ-E5"), 2000));
    g.p[0].field[1] = Some(fighter(pc("MN-E5"), 2000));
    assert!(!has(&g, Verb::Ritual));
    g.p[0].field[3] = Some(fighter(pc("5B7"), 900));
    let required = (1 << 3) | (1 << (SLOTS + 3));
    assert!(g
        .actions()
        .iter()
        .filter(|a| a.verb == Verb::Ritual)
        .all(|a| a.material == required));
    go(&mut g, Verb::Ritual);
    assert_eq!(g.p[0].hand, [pc("PK4")]);
    assert_eq!(g.p[0].field[2].unwrap().piece.id, pc("TG-11").id);
    let v = g.view(1);
    let summon = v
        .cues
        .iter()
        .find(|c| c.entry == Some(Verb::Ritual))
        .unwrap();
    assert_eq!(
        summon.paid,
        [
            Offering {
                id: pc("5B7").id as i32,
                slot: 3
            },
            Offering {
                id: pc("5B5").id as i32,
                slot: HIDDEN
            }
        ]
    );
}

#[test]
fn synchro_needs_exactly_one_tuner_and_levels_not_ranks() {
    let mut g = game();
    g.p[0].extra.push(pc("MM-E3"));
    for (k, code) in ["MM-02", "MM-03", "MM-01", "PT4", "MN-E5", "JJ-E5"]
        .iter()
        .enumerate()
    {
        g.p[0].field[k] = Some(fighter(pc(code), 300))
    }
    assert!(g
        .actions()
        .iter()
        .filter(|a| a.verb == Verb::Fuse)
        .all(|a| a.material == 3));
    let real = select(&g, |a| a.verb == Verb::Fuse && a.to == 1 && !a.guard);
    let before = g.view(0);
    for wrong in [1, 2, 12, 17, 33] {
        assert!(g
            .play(Action {
                material: wrong,
                ..real
            })
            .is_err());
        assert_eq!(g.view(0), before)
    }
    g.play(real).unwrap();
    let host = pc("MM-E3").card();
    assert_eq!(g.stats(0, real.to as usize).0, host.atk + 300);
}

#[test]
fn stat_mods_combine_public_sources_and_bot_sees_the_same_board() {
    let mut g = game();
    g.p[1].hand.push(pc("MM-03"));
    set(&mut g, 1, 0, pc("AH-14"));
    g.p[0].field[0] = Some(Unit {
        focus: 250,
        ..Unit::new(pc("MM-12"), false)
    });
    g.p[0].field[1] = Some(Unit::new(pc("MM-E1"), false));
    g.p[0].ground = Some(pc("MM-15"));
    for (i, code, bound) in [(0, "MM-14", -1), (1, "LK-15", 0)] {
        set(&mut g, 0, i, pc(code));
        let t = g.p[0].traps[i].as_mut().unwrap();
        t.face = true;
        t.bound = bound;
    }
    let mut view = g.view(0);
    check_stat_mods(&g, &view, &g.view(1));
    let mods = &view.sides[0].units[0].mods;
    assert_eq!(mods.len(), 5);
    for (code, atk, def) in [
        ("MM-12", 550, 0), // Focus + Kin
        ("MM-E1", 600, 0), // Rally + Leader
        ("MM-15", 300, 0),
        ("MM-14", 0, 250),
        ("LK-15", 350, 0),
    ] {
        assert!(mods.contains(&StatMod {
            id: pc(code).id as i32,
            atk,
            def
        }));
    }
    for u in view.sides.iter_mut().flat_map(|p| &mut p.units) {
        u.mods.clear();
    }
    assert_eq!(g.view_for_bot(), view);
}

#[test]
fn stat_mods_report_counts_without_identifying_hidden_cards() {
    let mut g = game();
    g.p[0].hand = vec![pc("PK4"), pc("MM-01")];
    g.p[0].field[0] = Some(Unit::new(pc("RL-E1"), false));
    g.p[0].field[1] = Some(Unit {
        hidden: true,
        boost: 900,
        ..Unit::new(pc("MM-11"), true)
    });
    set(&mut g, 0, 0, pc("AH-14"));
    for seat in 0..2 {
        let v = g.view(seat);
        let units = &v.sides[0].units;
        assert_eq!(
            units[0].mods,
            [StatMod {
                id: pc("RL-E1").id as i32,
                atk: 650, // Trend + Backbeat
                def: 0,
            }]
        );
        assert!(units[1].mods.is_empty());
        assert_eq!(
            units[1].id,
            if seat == 0 {
                pc("MM-11").id as i32
            } else {
                HIDDEN
            }
        );
        let json = serde_json::to_value(units).unwrap();
        assert_eq!(json[0]["mods"][0]["atk"], 650);
        assert!(json[1].get("mods").is_none() && json[2].get("mods").is_none());
        assert!(json
            .as_array()
            .unwrap()
            .iter()
            .all(|u| u.get("spent").is_none()));
    }
}

#[test]
fn stat_mods_cover_swaps_zero_floor_and_ignore_link_defense() {
    let mut g = game();
    g.phase = Phase::Battle;
    g.p[0].field[0] = Some(Unit {
        flip: true,
        atk: -1200,
        def: -2100,
        attacks: 1,
        ..Unit::new(pc("BR-01"), false)
    });
    g.p[1].field[5] = Some(Unit::new(pc("AH-E2"), false));
    set(&mut g, 1, 0, pc("AH-14"));
    g.p[1].traps[0].as_mut().unwrap().face = true;
    let v = g.view(0);
    check_stat_mods(&g, &v, &g.view(1));
    let unit = &v.sides[0].units[0];
    assert_eq!((unit.atk, unit.def), (0, 0));
    assert!(unit.mods.contains(&StatMod {
        id: -1,
        atk: -1000,
        def: -1000
    }));
    assert!(unit.mods.contains(&StatMod {
        id: unit.id,
        atk: -600,
        def: 0
    }));
    let link = &v.sides[1].units[5];
    assert_eq!(link.def, 0);
    assert_eq!(
        link.mods,
        [StatMod {
            id: link.id,
            atk: 250,
            def: 0
        }]
    );
}

#[test]
fn xyz_overlays_each_copy_and_releases_remaining_materials_when_bounced() {
    let mut g = game();
    let a = pc("GI4");
    let b = Piece {
        serial: a.serial.wrapping_add(1),
        ..a
    };
    g.p[0].field[0] = Some(fighter(a, 1200));
    g.p[0].field[1] = Some(fighter(b, 900));
    g.p[0].extra.push(pc("MN-E5"));
    g.p[0].hand.push(sk(Skill::Wind));
    go(&mut g, Verb::Fuse);
    assert_eq!(g.p[0].deck.len(), 17, "Memo triggers once per code");
    assert_eq!(g.p[0].overlay[0].len(), 2);
    let v = g.view(1);
    let summon = v.cues.iter().find(|c| c.entry == Some(Verb::Fuse)).unwrap();
    assert_eq!(
        summon.paid,
        [
            Offering {
                id: a.id as i32,
                slot: 0
            },
            Offering {
                id: b.id as i32,
                slot: 1
            }
        ]
    );
    let base = g.stats(0, 0).0;
    assert!(!v.sides[0].units[0].spent);
    go(&mut g, Verb::Detach);
    assert_eq!(g.stats(0, 0).0, base + 500);
    for viewer in 0..2 {
        let u = &g.view(viewer).sides[0].units[0];
        assert!(u.spent && !u.used);
        assert_eq!(serde_json::to_value(u).unwrap()["spent"], true);
    }
    assert!(!has(&g, Verb::Detach));
    let mut next = g.clone();
    go(&mut next, Verb::End);
    assert!(next.view(1).sides[0].units[0].spent);
    go(&mut next, Verb::End);
    assert_eq!(next.stats(0, 0).0, base);
    assert!(!next.view(0).sides[0].units[0].spent);
    assert!(has(&next, Verb::Detach));
    go(&mut g, Verb::Cast);
    assert!(g.p[0].overlay[0].is_empty() && g.p[0].field[0].is_none());
    assert_eq!(g.p[0].extra[0].id, pc("MN-E5").id);
    assert_eq!(g.p[0].grave.iter().filter(|m| m.id == a.id).count(), 2);
}

#[test]
fn link_arrows_mirror_by_seat_and_use_surviving_monsters_only() {
    for s in 0..=1 {
        let mut g = game();
        g.active = s;
        g.p[s].field[5] = Some(fighter(pc("CW-E2"), 2000));
        g.p[s].field[4] = Some(fighter(pc("PK4"), 600));
        g.p[s].extra.push(pc("AH-E1"));
        assert!(!has(&g, Verb::Fuse), "Link 1 requires a related monster");
        g.p[s].field[4] = Some(fighter(pc("AH-01"), 1200));
        let choices = g
            .actions()
            .into_iter()
            .filter(|a| a.verb == Verb::Fuse)
            .collect::<Vec<_>>();
        let dest = choices.iter().map(|a| a.to).collect::<Vec<_>>();
        assert_eq!(dest, if s == 0 { [1, 2] } else { [0, 1] });
        assert!(choices.iter().all(|a| !a.guard && a.material == 16));
        g.play(choices[0]).unwrap();
        let k = dest[0] as usize;
        assert_eq!(g.stats(s, k), (pc("AH-E1").card().atk + 300, 0));
        assert_eq!(
            g.view(s).sides[s].units[k].mods,
            [StatMod {
                id: pc("CW-E2").id as i32,
                atk: 300,
                def: 0
            }]
        );
        assert!(!has(&g, Verb::Turn));
    }
    let mut g = game();
    g.p[0].field[5] = Some(fighter(pc("CW-E2"), 2000));
    g.p[0].field[0] = Some(fighter(pc("TL-E2"), 1700));
    g.p[1].field[6] = Some(fighter(pc("AH-E1"), 700));
    g.p[0].extra.push(pc("JJ-E5"));
    let choices = g
        .actions()
        .into_iter()
        .filter(|a| a.verb == Verb::Fuse)
        .collect::<Vec<_>>();
    assert_eq!(choices.len(), 1);
    assert_eq!((choices[0].material, choices[0].to), (33, 5));
    g.play(choices[0]).unwrap();
    assert_eq!(g.p[0].field[5].unwrap().piece.id, pc("JJ-E5").id);
}

#[test]
fn pendulum_has_open_bounds_restricted_slots_and_one_sequence_per_turn() {
    let mut g = game();
    g.p[0].hand = vec![
        pc("VT2"),
        pc("DD10"),
        pc("PK4"),
        as_level(6, false),
        pc("5B5"),
        pc("5B7"),
    ];
    g.p[0].high.push(pc("VT2"));
    assert!(g
        .actions()
        .iter()
        .filter(|a| a.verb == Verb::Scale)
        .all(|a| matches!(a.to, 0 | 4)));
    go(&mut g, Verb::Scale);
    assert!(!has(&g, Verb::Pendulum));
    go(&mut g, Verb::Scale);
    assert!(g
        .actions()
        .iter()
        .filter(|a| a.verb == Verb::Pendulum)
        .all(|a| {
            if a.reserve {
                a.to >= MAIN as i32
            } else {
                matches!(a.from, 2 | 3) && a.to < MAIN as i32
            }
        }));
    let mut linked = g.clone();
    linked.p[0].field[5] = Some(fighter(pc("CW-E2"), 2000));
    let to = linked
        .actions()
        .into_iter()
        .filter(|a| a.verb == Verb::Pendulum && a.reserve && !a.guard)
        .map(|a| a.to)
        .collect::<Vec<_>>();
    assert_eq!(to, [1, 2]);
    let summon = select(&g, |a| a.verb == Verb::Pendulum && a.reserve);
    g.play(summon).unwrap();
    assert!(g
        .actions()
        .iter()
        .all(|a| matches!(a.verb, Verb::Pendulum | Verb::StopPendulum)));
    go(&mut g, Verb::Pendulum);
    assert!(has(&g, Verb::Pendulum));
    go(&mut g, Verb::StopPendulum);
    assert!(!has(&g, Verb::Pendulum));
    g.p[1].hand.push(sk(Skill::Clean));
    go(&mut g, Verb::End);
    go(&mut g, Verb::Cast);
    assert_eq!(g.p[0].high[0].id, pc("VT2").id);
    assert!(g.p[0].grave.is_empty());
}

#[test]
fn guard_protects_the_team_and_double_counts_the_second_hit_only() {
    let mut g = game();
    g.p[0].field[0] = Some(fighter(pc("US7"), 1800));
    g.p[1].field[0] = Some(fighter(pc("PK4"), 500));
    let mut blocker = fighter(pc("TN13"), 1000);
    blocker.shield = true;
    g.p[1].field[1] = Some(blocker);
    g.p[1].field[2] = Some(Unit {
        hidden: true,
        guard: true,
        ..blocker
    });
    let mut muted = g.clone();
    muted.p[0].hand.push(sk(Skill::Block));
    let cast = select(&muted, |a| a.verb == Verb::Cast && a.to == 1);
    muted.play(cast).unwrap();
    go(&mut muted, Verb::Battle);
    let targets = muted
        .actions()
        .into_iter()
        .filter(|a| a.verb == Verb::Attack)
        .map(|a| a.to)
        .collect::<Vec<_>>();
    assert_eq!(targets, [0, 1, 2]);
    go(&mut g, Verb::Battle);
    for damage in [800, 1000] {
        let choices = g
            .actions()
            .into_iter()
            .filter(|a| a.verb == Verb::Attack)
            .collect::<Vec<_>>();
        assert_eq!(choices.len(), 1);
        assert_eq!(choices[0].to, 1);
        g.play(choices[0]).unwrap();
        assert_eq!(g.p[1].lp, LIFE - damage);
    }
    assert!(!has(&g, Verb::Attack));
    assert!(g.p[1].field[1].is_none() && g.p[1].field[0].is_some());
}

#[test]
fn piercing_is_private_while_set_and_public_after_flip() {
    let mut g = game();
    g.p[0].hand.push(pc("5B5"));
    g.play(select(&g, |a| {
        a.verb == Verb::Summon && a.guard && a.to == 0
    }))
    .unwrap();
    for viewer in 0..2 {
        let u = &g.view(viewer).sides[0].units[0];
        assert!(u.hidden && !u.pierce);
        assert!(serde_json::to_value(u).unwrap().get("pierce").is_none());
    }
    go(&mut g, Verb::End);
    go(&mut g, Verb::End);
    go(&mut g, Verb::Flip);
    for viewer in 0..2 {
        let u = &g.view(viewer).sides[0].units[0];
        assert!(!u.hidden && u.pierce);
        assert_eq!(serde_json::to_value(u).unwrap()["pierce"], true);
    }
}

#[test]
fn eclipse_hides_an_active_piercing_spell_and_spent_xyz_effect() {
    let mut g = game();
    g.p[0].field[0] = Some(Unit::new(pc("MN-E5"), false));
    g.p[0].overlay[0].push(pc("GI4"));
    g.p[0].hand.push(pc("Q10"));
    set(&mut g, 1, 0, pc("PN4"));
    go(&mut g, Verb::Detach);
    go(&mut g, Verb::Cast);
    go(&mut g, Verb::Battle);
    go(&mut g, Verb::Attack);
    let before = &g.view(1).sides[0].units[0];
    assert!(before.spent && before.pierce && !before.mods.is_empty());
    go(&mut g, Verb::Trigger);
    let actual = g.p[0].field[0].unwrap();
    assert!(actual.hidden && actual.used && actual.pierce && actual.boost > 0);
    for viewer in 0..2 {
        let u = &g.view(viewer).sides[0].units[0];
        assert!(u.hidden && !u.spent && !u.pierce && u.mods.is_empty());
        let json = serde_json::to_value(u).unwrap();
        for key in ["mods", "spent", "pierce"] {
            assert!(json.get(key).is_none());
        }
    }
}

#[test]
fn piercing_matches_damage_when_muted_and_resets_at_end_of_turn() {
    for (attacker, spell) in [("5B5", None), ("PK4", Some("BD3")), ("PK4", Some("Q10"))] {
        let mut g = game();
        g.p[0].field[0] = Some(fighter(pc(attacker), 1800));
        g.p[1].field[0] = Some(Unit {
            def: 1000,
            ..Unit::new(pc("PK4"), true)
        });
        set(&mut g, 1, 0, pc("PT28")); // Block mutes the skill, not a spell already applied.
        if let Some(code) = spell {
            g.p[0].hand.push(pc(code));
            assert!(!g.view(0).sides[0].units[0].pierce);
            go(&mut g, Verb::Cast);
        }
        for viewer in 0..2 {
            assert!(g.view(viewer).sides[0].units[0].pierce);
        }
        go(&mut g, Verb::Battle);
        go(&mut g, Verb::Attack);
        go(&mut g, Verb::Trigger);
        for viewer in 0..2 {
            let u = &g.view(viewer).sides[0].units[0];
            assert!(u.muted && u.atk > 1000);
            assert_eq!(u.pierce, spell.is_some());
            assert_eq!(g.p[1].lp, LIFE - if u.pierce { u.atk - 1000 } else { 0 });
        }
        go(&mut g, Verb::End);
        for viewer in 0..2 {
            let u = &g.view(viewer).sides[0].units[0];
            assert!(!u.muted);
            assert_eq!(u.pierce, spell.is_none());
        }
    }
}

#[test]
fn attacking_defense_never_destroys_the_attacker_and_only_pierce_deals_positive_gap() {
    for (attacker, atk, us, them, destroyed) in [
        ("PK4", 1800, 0, 0, true),
        ("5B5", 1800, 0, 300, true),
        ("5B5", 1500, 0, 0, false),
        ("PK4", 1200, 300, 0, false),
    ] {
        let mut g = game();
        g.p[0].field[0] = Some(fighter(pc(attacker), atk));
        g.p[1].field[1] = Some(Unit {
            hidden: true,
            guard: true,
            def: 1500,
            ..fighter(pc("PK4"), 1000)
        });
        go(&mut g, Verb::Battle);
        go(&mut g, Verb::Attack);
        assert_eq!((g.p[0].lp, g.p[1].lp), (LIFE - us, LIFE - them));
        assert!(g.p[0].field[0].is_some());
        assert_eq!(g.p[1].field[1].is_none(), destroyed);
        assert!(g.events().iter().any(|e| e.kind == "flip"))
    }
}

#[test]
fn defender_earns_knockout_and_repost_cannot_loop() {
    let mut g = game();
    let piece =
        find(|c| c.skill == Skill::Repost && c.is_main_unit() && c.scale == 0 && c.level <= 4);
    g.p[0].hand.push(piece);
    g.p[1].field[1] = Some(fighter(pc("TB16"), 2100));
    for expected in [2600, 3100] {
        go(&mut g, Verb::Summon);
        go(&mut g, Verb::Battle);
        go(&mut g, Verb::Attack);
        assert_eq!(g.stats(1, 1).0, expected);
        if expected == 2600 {
            assert!(g.p[0].hand[0].returned);
            go(&mut g, Verb::End);
            go(&mut g, Verb::End);
        }
    }
    assert_eq!(g.p[0].grave.last().unwrap().id, piece.id);
    assert!(g.p[0].hand.iter().all(|p| p.id != piece.id))
}

#[test]
fn direct_hit_can_leech_and_simultaneous_last_effects_can_draw() {
    let mut g = game();
    g.p[0].lp = LIFE - 400;
    g.p[0].field[0] = Some(fighter(pc("CW5"), 1000));
    go(&mut g, Verb::Battle);
    go(&mut g, Verb::Attack);
    assert_eq!((g.p[0].lp, g.p[1].lp), (LIFE, LIFE - 1000));

    let mut g = game();
    for p in &mut g.p {
        p.lp = 700;
        p.field[0] = Some(fighter(pc("TG-01"), 900))
    }
    go(&mut g, Verb::Battle);
    go(&mut g, Verb::Attack);
    assert_eq!((g.p[0].lp, g.p[1].lp), (0, 0));
    assert_eq!(g.winner(), -1);
    assert!(g.actions().is_empty());
}

#[test]
fn equip_is_lost_when_bounced_and_a_replacement_cannot_inherit_it() {
    let mut g = game();
    g.p[0].hand = vec![pc("SV-11"), sk(Skill::Wind)];
    g.p[0].field[0] = Some(fighter(pc("PK4"), 0));
    go(&mut g, Verb::Cast);
    assert_eq!(g.stats(0, 0).0, 350);
    assert!(g.p[0].field[0].unwrap().shield);
    go(&mut g, Verb::Cast);
    assert_eq!(g.p[0].grave[0].id, pc("SV-11").id);
    assert!(g.p[0].traps.iter().all(Option::is_none));
    go(&mut g, Verb::Summon);
    assert_eq!(g.stats(0, 0).0, 0);
    assert!(!g.p[0].field[0].unwrap().shield);
}

#[test]
fn changing_unseen_cards_cannot_change_the_opponents_view_or_choices() {
    let mut g = game();
    g.p[0].hand = vec![pc("JJ5"), sk(Skill::Clean), sk(Skill::Exile)];
    g.p[0].field[0] = Some(fighter(pc("PK4"), 200));
    g.p[1].hand = vec![sk(Skill::Nope), pc("PK4")];
    g.p[1].extra.push(pc("JJ-E5"));
    g.p[1].field[0] = Some(Unit {
        hidden: true,
        guard: true,
        ..fighter(pc("TN13"), 2500)
    });
    set(&mut g, 1, 0, sk(Skill::Jam));
    set(&mut g, 1, 4, sk(Skill::Kick));
    let mut other = g.clone();
    other.p[1].hand.reverse();
    other.p[1].extra[0] = pc("MN-E5");
    other.p[1].deck[0] = sk(Skill::Deny);
    other.p[1].field[0] = Some(Unit {
        hidden: true,
        guard: true,
        ..fighter(pc("PK4"), 0)
    });
    other.p[1].traps.swap(0, 4);
    assert_eq!(g.view(0), other.view(0));
    assert_ne!(g.view(1), other.view(1));
    go(&mut g, Verb::Summon);
    let v = g.view(0);
    assert_eq!(v.sides[1].units[0].id, HIDDEN);
    for k in [0, 4] {
        let t = &v.sides[1].supports[k];
        assert!(t.hidden && t.exposed && t.id >= 0)
    }
    assert_eq!(v.sides[1].hand, vec![HIDDEN; 2]);
    assert_eq!(g.p[0].deck.len(), 17);
}

#[test]
fn archive_requires_all_six_distinct_codes_in_hand_or_face_up() {
    let seals = ["X1", "X2", "X3", "X4", "X5", "X6"].map(pc);
    assert_eq!(
        catalog()
            .cards
            .iter()
            .filter(|c| c.skill == Skill::Archive)
            .count(),
        6
    );
    for last in 0..seals.len() {
        let mut g = game();
        let mut other = seals.to_vec();
        let missing = other.remove(last);
        g.p[0].hand = other.clone();
        g.p[0].hand.push(other[0]);
        g.p[0].field[2] = Some(Unit {
            hidden: true,
            guard: true,
            turned: false,
            ..fighter(missing, 1000)
        });
        g.check();
        assert!(!g.over());
        go(&mut g, Verb::Flip);
        assert_eq!(g.winner(), 0);
        assert!(g.reason.contains("Phong Ấn"));
        let mut g = game();
        g.p[0].hand = other;
        g.p[0].deck.insert(0, missing);
        go(&mut g, Verb::Summon);
        assert_eq!(g.winner(), 0);
        assert_eq!(g.p[0].hand.last().unwrap().id, missing.id);
    }
}

#[test]
fn discard_turn_limit_and_empty_deck_have_distinct_endings() {
    let mut g = game();
    g.p[0].hand = vec![pc("PK4"); 8];
    go(&mut g, Verb::End);
    for _ in 0..2 {
        assert!(g.actions().iter().all(|a| a.verb == Verb::Discard));
        go(&mut g, Verb::Discard);
    }
    assert_eq!(g.active(), 1);
    assert_eq!(g.p[0].hand.len(), 6);
    assert_eq!(g.p[0].grave.len(), 2);

    let mut g = game();
    g.p[1].deck.clear();
    go(&mut g, Verb::End);
    assert_eq!(g.winner(), 0);
    assert!(g.reason.contains("Cạn bộ"));
    for (lp, win) in [([7000, 6000], 0), ([5500, 5500], -1), ([3000, 4000], 1)] {
        let mut g = game();
        g.turn = MAX_TURNS;
        for (p, x) in g.p.iter_mut().zip(lp) {
            p.lp = x
        }
        go(&mut g, Verb::End);
        assert_eq!(g.winner(), win);
        assert_eq!(g.turn(), MAX_TURNS);
        assert!(g.reason.contains("60 lượt"));
    }
}

#[test]
fn the_cat_opening_in_the_player_guide_works_with_a_real_deck() {
    let mut g = (0..2048)
        .map(|seed| Game::preset("meo", "ai-hoi", seed, 0).unwrap())
        .find(|g| {
            g.p[0].hand[0].id == pc("MM-03").id
                && g.p[0].hand.iter().any(|c| c.id == pc("MM-01").id)
        })
        .expect("stock cat opening");
    let a = select(&g, |a| {
        a.verb == Verb::Summon && !a.guard && g.p[0].hand[a.from as usize].id == pc("MM-01").id
    });
    g.play(a).unwrap();
    assert_eq!(g.p[0].deck.len(), 33);
    assert!(g.p[0]
        .units()
        .any(|(_, u)| u.guard && u.piece.id == pc("MM-03").id));
    assert!(g.events().iter().all(|e| e.kind != "roll"));
    let fuse = select(&g, |a| {
        a.verb == Verb::Fuse && g.p[0].extra[a.from as usize].id == pc("MM-E1").id
    });
    g.play(fuse).unwrap();
    assert_eq!(
        g.p[0].field[fuse.to as usize].unwrap().piece.id,
        pc("MM-E1").id
    );
    let bytes = serde_json::to_vec(g.tape()).unwrap();
    let tape = serde_json::from_slice(&bytes).unwrap();
    assert_eq!(g, Game::replay(&tape).unwrap());
    eprintln!(
        "Cat opener through an actual replay: seed {}",
        g.tape().seed
    )
}

#[test]
fn every_quick_spell_can_answer_a_real_attack_and_respects_target_protection() {
    for (id, c) in catalog()
        .cards
        .iter()
        .enumerate()
        .filter(|(_, c)| c.style == "quickplay")
    {
        let mut g = game();
        set(&mut g, 1, 2, from_id(id));
        g.p[0].field[0] = Some(fighter(pc("PK4"), 1300));
        let mut protected = g.clone();
        match c.aim {
            Aim::Friend => g.p[1].field[1] = Some(fighter(pc("PK4"), 700)),
            Aim::Foe => protected.p[0].field[0] = Some(fighter(sk(Skill::Ghost), 1300)),
            _ => panic!("quick spell {} has no combat target", c.code),
        }
        go(&mut protected, Verb::Battle);
        go(&mut protected, Verb::Attack);
        assert!(
            protected.intent.is_none(),
            "{} ignored its target restriction",
            c.code
        );
        go(&mut g, Verb::Battle);
        go(&mut g, Verb::Attack);
        assert_eq!(g.actor(), 1, "{} never offered a response", c.code);
        go(&mut g, Verb::Trigger);
        assert!(g.intent.is_none() && g.p[1].used(id, 0));
        assert_eq!(g.p[1].grave.last().unwrap().id, id);
    }
}

#[test]
fn material_count_is_public_only_for_sets_or_stopped_direct_summons() {
    for s in 0..2 {
        for (verb, count) in [(Verb::Summon, 1), (Verb::Fuse, 2)] {
            let mut g = game();
            g.active = s;
            set(&mut g, 1 - s, 0, sk(Skill::Deny));
            if verb == Verb::Summon {
                g.p[s].hand.push(pc("BR-07"));
                g.p[s].field[0] = Some(Unit {
                    hidden: true,
                    ..Unit::new(pc("PK4"), true)
                });
                let mut face_down = g.clone();
                let a = select(&face_down, |a| a.verb == verb && a.guard);
                face_down.play(a).unwrap();
                assert_eq!(cost_notes(&face_down, s), ["Đã dùng 1 nguyên liệu."]);
                assert!(face_down
                    .events()
                    .iter()
                    .all(|c| c.id == HIDDEN && c.paid.is_empty()));
                assert_eq!(
                    face_down.view(1 - s).sides[s].units[a.to as usize].id,
                    HIDDEN
                );
            } else {
                g.p[s].extra.push(pc("MN-E5"));
                g.p[s].field[0] = Some(Unit::new(pc("MM-03"), false));
                g.p[s].field[1] = Some(Unit::new(pc("BR-03"), false));
            }
            go(&mut g, verb);
            assert!(cost_notes(&g, s).is_empty());
            assert!(g.p[s].units().next().is_none());
            let mut accepted = g.clone();
            go(&mut accepted, Verb::Pass);
            assert!(cost_notes(&accepted, s).is_empty());
            let arrival = accepted
                .events()
                .iter()
                .find(|c| c.entry == Some(verb))
                .unwrap();
            assert_eq!(arrival.paid.len(), count);
            go(&mut g, Verb::Trigger);
            let summary = format!("Đã dùng {count} nguyên liệu.");
            assert_eq!(cost_notes(&g, s), [summary.as_str()]);
            assert!(g.events().iter().all(|c| c.paid.is_empty()));
            assert!(g.events().iter().any(|c| c.kind == "cancel"));
        }
    }
}

#[test]
fn special_summons_require_their_route_and_keep_paid_costs_even_when_intercepted() {
    let mut g = game();
    g.p[0].hand = vec![pc("BR-01"), pc("BR-01")];
    assert!(!has(&g, Verb::Special));
    g.p[0].grave = vec![pc("BR-04"), pc("BR-03")];
    set(&mut g, 1, 2, sk(Skill::Intercept));
    let action = select(&g, |a| a.verb == Verb::Special && a.a == 1);
    g.play(action).unwrap();
    assert_eq!(g.p[0].banished.len(), 1);
    assert_eq!(g.p[0].banished[0].id, pc("BR-03").id);
    let expected = format!("Loại {} khỏi mộ để gọi đặc biệt.", pc("BR-03").card().name);
    assert_eq!(cost_notes(&g, 0), [expected.as_str()]);
    go(&mut g, Verb::Trigger);
    assert!(cost_notes(&g, 0).is_empty());
    assert_eq!(g.p[0].grave.last().unwrap().id, pc("BR-01").id);
    assert!(!has(&g, Verb::Special) && has(&g, Verb::Summon));

    let mut g = game();
    g.p[0].hand = vec![pc("AH-05"), pc("AH-08"), pc("AH-08")];
    assert!(!has(&g, Verb::Special));
    g.p[1].field[2] = Some(fighter(pc("PK4"), 500));
    assert_eq!(go(&mut g, Verb::Special).from, 0);
    assert!(cost_notes(&g, 0).is_empty());
    assert_eq!(go(&mut g, Verb::Special).from, 0);
    assert!(!has(&g, Verb::Special));
    assert_eq!(g.p[0].normal, 1);
}

#[test]
fn four_material_fusion_enforces_affinity_and_uses_only_visible_field_materials() {
    let mut g = game();
    g.p[0].extra.push(pc("BR-E4"));
    for slot in &mut g.p[0].field[..4] {
        *slot = Some(fighter(pc("PK4"), 200))
    }
    assert!(!has(&g, Verb::Fuse));
    let unit = fighter(pc("US7"), 800);
    g.p[0].field[3] = Some(Unit {
        hidden: true,
        guard: true,
        ..unit
    });
    assert!(!has(&g, Verb::Fuse));
    g.p[0].field[3] = Some(unit);
    let a = go(&mut g, Verb::Fuse);
    assert_eq!(a.material, 15);
    assert_eq!(g.p[0].grave.len(), 4);
    assert_eq!(g.p[0].field[a.to as usize].unwrap().atk, 300);
}

#[test]
fn invalid_action_fields_and_stale_indices_leave_the_entire_state_intact() {
    let mut g = Game::preset("meo", "ai-hoi", 12, 1).unwrap();
    let before = g.clone();
    let a = select(&g, |a| a.verb == Verb::Summon);
    for forged in [
        Action {
            side: usize::MAX,
            ..a
        },
        Action {
            from: i32::MIN,
            ..a
        },
        Action { to: i32::MAX, ..a },
        Action {
            material: u64::MAX,
            ..a
        },
        Action { via: 50, ..a },
        Action { reserve: true, ..a },
    ] {
        assert!(g.play(forged).is_err());
        assert_eq!(g, before);
    }
    assert!(g.select(0, usize::MAX).is_err());
    assert_eq!(g, before);
    g.play(a).unwrap();
    let now = g.clone();
    assert!(g.select(0, 0).is_err());
    assert_eq!(g, now);
}

fn ended_on_empty_deck(g: &Game, loser: Seat) {
    assert_eq!(g.winner(), (1 - loser) as i32);
    assert!(g.reason.contains("Cạn bộ"));
    assert!(g.intent.is_none() && g.actions().is_empty());
    assert_eq!(g.events().iter().filter(|e| e.kind == "finish").count(), 1);
    assert_eq!(
        g.events().last().unwrap().kind,
        "finish",
        "{:?}",
        g.events()
    );
}

#[test]
fn exhaustion_stops_the_remaining_bonus_and_partner_summon() {
    let mut g = game();
    g.p[0].deck.clear();
    g.p[0].lp = 5200;
    g.p[0].field[0] = Some(fighter(pc("CS1"), 500));
    g.p[0].hand = vec![pc("CS15")];
    go(&mut g, Verb::Cast);
    ended_on_empty_deck(&g, 0);
    assert_eq!(g.p[0].lp, 5200, "no further coin damage or Sip healing");
    assert_eq!(g.p[0].grave, [pc("CS15")]);

    let mut g = game();
    g.p[0].deck.clear();
    g.p[0].hand = vec![pc("MM-01"), pc("MM-03")];
    go(&mut g, Verb::Summon);
    ended_on_empty_deck(&g, 0);
    assert_eq!(g.p[0].hand, [pc("MM-03")]);
    assert_eq!(g.p[0].units().count(), 1);
}

#[test]
fn exhaustion_during_a_chain_closes_it_without_resolving_earlier_links() {
    let mut g = game();
    g.p[0].deck.clear();
    g.p[0].hand = vec![sk(Skill::Ping)];
    g.p[0].field[2] = Some(fighter(pc("VT2"), 500));
    set(&mut g, 0, 2, pc("MX14"));
    set(&mut g, 1, 4, sk(Skill::Nope));
    go(&mut g, Verb::Cast);
    go(&mut g, Verb::Trigger);
    go(&mut g, Verb::Trigger);
    ended_on_empty_deck(&g, 0);
    check_resolution(&g, &[("ended", 0), ("ended", 0), ("applied", 0)]);
    check_cancel_log(&g, &[]);
    assert_eq!(
        g.p[0].grave.len(),
        2,
        "spell and counter both accounted for"
    );
    assert_eq!(g.p[1].grave.len(), 1);
    assert_eq!(g.p[1].lp, LIFE);
    assert!(g.p[1].hand.is_empty());
}

#[test]
fn exhaustion_while_paying_materials_preserves_every_committed_copy() {
    let mut g = game();
    g.p[0].deck.clear();
    g.p[0].extra.push(pc("AE-E1"));
    g.p[0].field[0] = Some(fighter(pc("NR2"), 900));
    g.p[0].field[1] = Some(fighter(pc("5B7"), 800));
    go(&mut g, Verb::Fuse);
    ended_on_empty_deck(&g, 0);
    assert_eq!(g.p[0].grave.len(), 3);
    assert!(g.p[0].units().next().is_none());
    assert!(g.p[0].overlay.iter().all(Vec::is_empty));

    let mut g = game();
    g.p[0].deck.clear();
    g.p[0].hand = vec![pc("TG-12"), pc("TG-13"), pc("MM-01")];
    g.p[0].field[0] = Some(fighter(pc("NR2"), 900));
    go(&mut g, Verb::Ritual);
    ended_on_empty_deck(&g, 0);
    assert_eq!(g.p[0].grave.len(), 4);
    assert!(g.p[0].units().next().is_none());

    let mut g = game();
    g.p[0].deck.clear();
    g.p[0].hand.push(pc("BR-07"));
    g.p[0].field[0] = Some(fighter(pc("NR2"), 900));
    let a = select(&g, |a| a.verb == Verb::Summon && a.guard);
    g.play(a).unwrap();
    ended_on_empty_deck(&g, 0);
    assert_eq!(g.p[0].grave.len(), 2);
    assert!(g.p[0].units().next().is_none());
}

#[test]
fn saved_aliases_are_canonical_without_merging_the_two_tung_tung_cards() {
    #[derive(Deserialize)]
    struct Legacy {
        aliases: std::collections::BTreeMap<String, String>,
    }
    let old: Legacy = serde_json::from_str(include_str!("../../data/source.json")).unwrap();
    let cat = catalog();
    let mut direct = cat.decks[0].clone();
    direct.main = vec![pc("BR-03").card().id.clone()];
    direct.extra.clear();
    for (alias, current) in &old.aliases {
        let id = cat.id(current).expect("active replacement");
        if !alias.is_empty() {
            assert_eq!(cat.id(alias), Some(id));
        }
        if card(id).extra {
            direct.extra.push(current.clone());
        } else {
            direct.main.push(current.clone());
        }
    }
    for c in &cat.cards {
        if !c.extra && !direct.main.contains(&c.id) && direct.main.len() < 40 {
            direct.main.push(c.id.clone());
        }
    }
    cat.validate(&direct).unwrap();
    let mut expected = Game::start([direct.clone(), direct.clone()], u64::MAX, 1).unwrap();
    for _ in 0..10 {
        if expected.over() {
            break;
        }
        expected.bot(1).unwrap();
    }
    let mut saved = expected.tape().clone();
    for deck in &mut saved.decks {
        for key in deck.main.iter_mut().chain(&mut deck.extra) {
            if let Some((alias, _)) = old.aliases.iter().find(|(_, current)| *current == key) {
                key.clone_from(alias);
            }
        }
    }
    assert!(saved.decks[0].main.iter().any(String::is_empty));
    assert!(
        cat.id("").is_none(),
        "a blank new ID must not silently select JJ14"
    );
    assert!(cat.validate(&saved.decks[0]).is_err());
    assert!(Game::start(saved.decks.clone(), saved.seed, saved.first).is_err());
    let restored = Game::replay(&saved).unwrap();
    assert_eq!(restored, expected);
    for code in ["BR-03", "RL3", "JJ14"] {
        assert!(restored.tape().decks[0].main.contains(&pc(code).card().id));
    }
    let mut imported = saved.decks.clone();
    for deck in &mut imported {
        for key in deck.main.iter_mut().filter(|k| k.is_empty()) {
            key.clone_from(&pc("JJ14").card().id);
        }
    }
    let renewed = Game::start(imported, saved.seed, saved.first).unwrap();
    assert_eq!(renewed.tape().decks, expected.tape().decks);
    let original = "tung-tung-tung-sahur-2";
    let mut duplicate = direct;
    let rl3 = pc("RL3").card();
    duplicate.main[0] = original.into();
    duplicate.main[1..=rl3.limit].fill(rl3.id.clone());
    assert!(
        cat.validate(&duplicate).is_err(),
        "an alias counts toward copy limits"
    );
}

#[test]
fn replays_validate_their_header_before_applying_a_move() {
    let g = Game::preset("meo", "ai-hoi", u64::MAX, 0).unwrap();
    let mut tape = g.tape().clone();
    let invalid = Action::new(Verb::Pass, 0);
    tape.moves = vec![invalid; Replay::MAX_MOVES + 1];
    assert!(Game::replay(&tape).unwrap_err().contains("3.000"));
    tape.moves.truncate(1);
    assert!(Game::replay(&tape).unwrap_err().contains("Bước 1"));
    tape.version = RULESET.wrapping_add(1);
    assert!(Game::replay(&tape).unwrap_err().contains("luật"));
    tape.version = RULESET;
    tape.first = usize::MAX;
    assert!(Game::replay(&tape).unwrap_err().contains("Vị trí"));
}

#[test]
fn set_cards_become_public_only_when_they_are_activated_or_flipped_on_either_side() {
    for s in 0..2 {
        let mut g = game();
        let rival = 1 - s;
        g.active = s;
        g.p[s].hand = vec![pc("AH-02"), pc("PK4"), pc("MM-01")];
        g.p[rival].hand = vec![sk(Skill::Ping)];
        set(&mut g, rival, 3, sk(Skill::Counter));
        go(&mut g, Verb::Set);
        let opponent = g.view(rival);
        assert_eq!(opponent.sides[s].supports[0].id, HIDDEN);
        assert_eq!(opponent.cues[0].id, HIDDEN);
        assert!(!opponent.cues[0].text.contains(&pc("AH-02").card().name));
        let face_down = select(&g, |a| a.verb == Verb::Summon && a.guard && a.to == 2);
        g.play(face_down).unwrap();
        assert!(cost_notes(&g, s).is_empty());
        let opponent = g.view(rival);
        assert_eq!(opponent.sides[s].units[2].id, HIDDEN);
        assert_eq!(opponent.cues[0].id, HIDDEN);
        assert!(!opponent.cues[0].text.contains(&pc("PK4").card().name));
        assert_eq!(g.view(s).sides[s].units[2].id, pc("PK4").id as i32);
        go(&mut g, Verb::End);
        go(&mut g, Verb::Cast);
        assert_eq!(g.actor(), s);
        let own = g.view(s);
        let answer = select(&g, |a| a.verb == Verb::Trigger);
        assert_eq!(own.source(answer), pc("AH-02").id as i32);
        assert!(g.view(rival).actions.is_empty());
        g.play(answer).unwrap();
        for viewer in [s, rival] {
            let v = g.view(viewer);
            assert_eq!(v.chain.len(), 2);
            assert_eq!(v.chain[1].from, 0);
            assert_eq!(v.chain[1].id, pc("AH-02").id as i32);
            assert_eq!((v.cues[0].slot, v.cues[0].id), (0, pc("AH-02").id as i32));
            assert!(v.sides[1 - viewer].hand.iter().all(|&k| k == HIDDEN));
        }
        go(&mut g, Verb::Pass);
        assert_eq!(g.view(rival).sides[s].units[2].id, HIDDEN);
        go(&mut g, Verb::End);
        go(&mut g, Verb::Flip);
        let v = g.view(rival);
        assert_eq!(v.sides[s].units[2].id, pc("PK4").id as i32);
        assert_eq!(
            (v.cues[0].kind, v.cues[0].id),
            ("flip", pc("PK4").id as i32)
        );
    }
}

#[test]
fn public_spell_marks_the_correct_side_for_equal_slot_numbers() {
    for s in 0..2 {
        for target in 0..2 {
            let mut g = game();
            g.active = s;
            g.p[s].hand = vec![sk(Skill::Swap)];
            g.p[0].field[3] = Some(fighter(pc("PK4"), 1500));
            g.p[1].field[3] = Some(fighter(pc("BR-03"), 1800));
            set(&mut g, 1 - s, 2, sk(Skill::Counter));
            let action = select(&g, |a| {
                a.verb == Verb::Cast && a.side == target && a.to == 3
            });
            g.play(action).unwrap();
            for viewer in 0..2 {
                let entry = &g.view(viewer).chain[0];
                assert_eq!((entry.side, entry.target, entry.to), (s, target as i32, 3));
                assert_eq!(entry.from, HIDDEN);
            }
        }
    }
}

#[test]
fn changing_private_hand_indices_never_changes_a_public_chain_or_cue() {
    for s in 0..2 {
        let mut g = game();
        g.active = s;
        let rival = 1 - s;
        g.p[s].hand = vec![sk(Skill::Filter), pc("PK4"), pc("BR-03")];
        g.p[rival].hand = vec![pc("MM-03"), pc("AH-02")];
        set(&mut g, s, 2, sk(Skill::Counter));
        let mut shifted = g.clone();
        shifted.p[s].hand.rotate_left(1);
        for game in [&mut g, &mut shifted] {
            let a = select(game, |a| {
                a.verb == Verb::Cast && game.p[s].hand[a.to as usize].id == pc("PK4").id
            });
            game.play(a).unwrap();
        }
        assert_eq!(g.view(rival), shifted.view(rival));
        let mut other = g.clone();
        other.p[rival].hand.reverse();
        go(&mut g, Verb::Hand);
        go(&mut other, Verb::Hand);
        let view = g.view(s);
        assert_eq!(view, other.view(s));
        assert_eq!(view.chain[0].from, HIDDEN);
        assert_eq!(view.chain[0].to, HIDDEN);
        assert_eq!(view.chain[0].target, HIDDEN);
        assert_eq!(view.chain[1].target, HIDDEN);
        assert_eq!(view.chain[1].from, HIDDEN);
        assert_eq!(view.cues[0].slot, HIDDEN);
        assert_eq!(view.cues[0].id, pc("AH-02").id as i32);
        go(&mut g, Verb::Pass);
        go(&mut other, Verb::Pass);
        assert_eq!(g.view(s), other.view(s));
        for (item, live) in g.view(s).resolution.iter().zip(view.chain) {
            assert_eq!(item.link, live);
        }
    }
}

#[test]
fn entry_denial_does_not_close_the_remaining_pendulum_sequence() {
    for s in 0..2 {
        let mut g = game();
        g.active = s;
        g.p[s].hand = vec![pc("DD3"), pc("DD4"), pc("5B5"), pc("5B7")];
        set(&mut g, 1 - s, 0, sk(Skill::Intercept));
        go(&mut g, Verb::Scale);
        go(&mut g, Verb::Scale);
        go(&mut g, Verb::Pendulum);
        assert_eq!(g.actor(), 1 - s);
        go(&mut g, Verb::Trigger);
        assert_eq!(g.actor(), s);
        assert_eq!(g.p[s].grave, [pc("5B5")]);
        assert!(g.pendulum_open && g.p[s].pendulum);
        assert_eq!(g.p[s].units().count(), 0);
        go(&mut g, Verb::Pendulum);
        assert_eq!(g.p[s].field[0].unwrap().piece.id, pc("5B7").id);
        assert!(g.actions().iter().all(|a| a.verb == Verb::StopPendulum));
        go(&mut g, Verb::StopPendulum);
        assert!(!g.pendulum_open && !has(&g, Verb::Pendulum));
    }
}

#[test]
fn a_reentered_copy_at_the_same_slot_is_a_new_attack_source_or_target() {
    // Model a visit change inside a pending window. No current reply both
    // removes and replays the same print, so only this fixture supplies it.
    for replaced in 0..2 {
        let mut g = game();
        g.p[0].field[0] = Some(fighter(pc("PK4"), 1600));
        g.p[1].field[0] = Some(fighter(pc("PK4"), 800));
        set(&mut g, 1, 0, sk(Skill::Parry));
        go(&mut g, Verb::Battle);
        go(&mut g, Verb::Attack);
        let prior = g.p[replaced].field[0].unwrap().piece;
        let next = fighter(prior, 1000);
        assert_ne!(next.piece.visit, prior.visit);
        g.p[replaced].field[0] = Some(next);
        go(&mut g, Verb::Pass);
        check_resolution(&g, &[("lost", 0)]);
        assert!(g
            .events()
            .iter()
            .any(|e| e.kind == "cancel" && e.text.contains("Mất mục tiêu")));
        assert_eq!(g.p[0].lp + g.p[1].lp, 2 * LIFE);
        assert_eq!(g.p[replaced].field[0], Some(next));
        assert_eq!(g.p[0].field[0].unwrap().attacks, replaced as u8);
    }
}

#[test]
fn every_link_print_matches_its_placement_and_power_arrows_from_both_sides() {
    // Draw the seven real slots explicitly. Each undirected edge has a compass
    // direction in both senses, so this check doesn't reuse the engine's math.
    let edges = [
        (0, 1, "right", "left"),
        (1, 2, "right", "left"),
        (2, 3, "right", "left"),
        (3, 4, "right", "left"),
        (0, 5, "topRight", "bottomLeft"),
        (1, 5, "top", "bottom"),
        (2, 5, "topLeft", "bottomRight"),
        (2, 6, "topRight", "bottomLeft"),
        (3, 6, "top", "bottom"),
        (4, 6, "topLeft", "bottomRight"),
    ];
    let mirror = [4, 3, 2, 1, 0, 6, 5];
    let blank = game();
    let plain = sk(Skill::Plain);
    let mut links = 0;
    for (id, card) in catalog().cards.iter().enumerate() {
        if !card.is_link() {
            assert!(card.arrows.is_empty(), "unexpected arrows on {}", card.code);
            continue;
        }
        links += 1;
        let mask = card
            .arrows
            .iter()
            .collect::<std::collections::BTreeSet<_>>();
        assert_eq!(mask.len(), card.level as usize, "{}", card.code);
        assert_eq!(mask.len(), card.arrows.len(), "{}", card.code);
        assert!(mask.iter().all(|key| edges
            .iter()
            .any(|&(_, _, d, r)| key.as_str() == d || key.as_str() == r)));
        assert_eq!(card.def, 0);
        assert!((1..=card.level as usize).contains(&card.materials));
        for seat in 0..=1 {
            for a in 0..SLOTS {
                for b in 0..SLOTS {
                    let from = if seat == 0 { a } else { mirror[a] };
                    let to = if seat == 0 { b } else { mirror[b] };
                    let points = edges.iter().any(|&(start, stop, fwd, rev)| {
                        (a == start && b == stop && card.arrows.iter().any(|key| key == fwd))
                            || (a == stop && b == start && card.arrows.iter().any(|key| key == rev))
                    });
                    assert_eq!(
                        Game::points(seat, from, to, card),
                        points,
                        "{} from {from} to {to}, seat {seat}",
                        card.code
                    );
                    if from == to || (from >= MAIN && to >= MAIN) {
                        continue;
                    }
                    let mut g = blank.clone();
                    g.active = seat;
                    g.p[seat].field[from] = Some(fighter(from_id(id), 1500));
                    g.p[seat].field[to] = Some(fighter(plain, 1200));
                    let rally = card.skill == Skill::Rally;
                    let leader = card.route == Route::Leader && card.related(plain.card());
                    let expected =
                        1200 + 300 * (i32::from(points) + i32::from(rally) + i32::from(leader));
                    assert_eq!(
                        g.stats(seat, to).0,
                        expected,
                        "{} power {from} to {to}, seat {seat}",
                        card.code
                    );
                    if to < MAIN {
                        g.p[seat].extra.push(pc("AH-E1"));
                        g.p[seat].field[to] = Some(fighter(pc("AH-01"), 800));
                        let allowed = g.actions().iter().any(|action| {
                            action.verb == Verb::Fuse
                                && action.to == to as i32
                                && action.material == 1 << to
                        });
                        assert_eq!(
                            allowed, points,
                            "{} placement {from} to {to}, seat {seat}",
                            card.code
                        );
                    }
                }
            }
        }
    }
    assert_eq!(links, 29);
}

#[test]
fn every_print_reports_its_actual_class_speed_and_summon_restrictions() {
    let mut count = [0; 3];
    for card in &catalog().cards {
        let code = &card.code;
        assert_eq!(card.title, card.skill.label(), "{code}");
        if card.route == Route::Cross {
            assert_eq!(
                card.text.contains("500 công và thủ"),
                !card.is_link(),
                "{code}"
            );
        }
        assert_eq!(card.kind, card.skill.kind(), "{code}");
        assert_eq!(card.aim, card.skill.aim(), "{code}");
        assert!(
            !card.text.is_empty() && card.text.chars().count() <= 200,
            "{code} • {}",
            card.text
        );
        assert!(card.recipe.chars().count() <= 200, "{code}");
        assert!(
            card.aim == Aim::Friend || card.aim == Aim::Foe || !card.reacts_to_attack(),
            "{code}"
        );
        let speed = match card.kind {
            Kind::Monster => {
                count[0] += 1;
                assert_eq!(
                    card.style == "normal",
                    card.skill == Skill::Plain && card.route == Route::Base,
                    "{code}"
                );
                assert_eq!(
                    !card.recipe.is_empty(),
                    card.extra || card.style == "ritual" || card.tributes() > 0 || card.scale > 0,
                    "{code}"
                );
                assert_eq!(card.recipe.contains("làm thang"), card.scale > 0, "{code}");
                assert_eq!(
                    card.recipe.contains("Đồng đội được chỉ tới"),
                    card.is_link(),
                    "{code}"
                );
                1
            }
            Kind::Spell => {
                count[1] += 1;
                assert_eq!(card.style == "ritual", card.skill == Skill::Rite, "{code}");
                assert_eq!(
                    card.text.contains("Úp qua lượt"),
                    card.style == "quickplay",
                    "{code}"
                );
                if card.style == "quickplay" {
                    2
                } else {
                    1
                }
            }
            Kind::Trap => {
                count[2] += 1;
                let counter = matches!(
                    card.skill,
                    Skill::Deny | Skill::Counter | Skill::Nope | Skill::Silence | Skill::Intercept
                );
                assert_eq!(card.style == "counter", counter, "{code}");
                if counter {
                    3
                } else {
                    2
                }
            }
        };
        assert_eq!(card.speed, speed, "{code}");
        assert_eq!(
            card.supply(),
            matches!(card.style.as_str(), "field" | "continuous" | "equip"),
            "{code}"
        );
        if card.route == Route::Hand {
            assert_eq!(card.kind, Kind::Trap, "{code}");
        }
    }
    assert_eq!(count, [515, 276, 142]);
}

// Build the actual opening action for each reaction window. Only the board
// before it is a fixture. The player then declares and answers through play().
fn response_setup(root: Verb, reply: Option<Skill>, active: Seat, direct: bool) -> Game {
    let mut g = game();
    let ping = find(|c| c.skill == Skill::Ping && c.style == "normal");
    match root {
        Verb::Summon => g.p[0].hand.push(pc("PK4")),
        Verb::Special => {
            g.p[0].hand.push(find(|c| {
                c.is_main_unit() && c.route == Route::Chase && c.skill != Skill::Pop
            }));
            g.p[1].field[2] = Some(fighter(pc("PK4"), 900));
        }
        Verb::Fuse => prepare_extra(&mut g, pc("AH-E1")),
        Verb::Pendulum => {
            g.p[0].hand = vec![pc("DD3"), pc("DD4"), pc("5B5")];
            go(&mut g, Verb::Scale);
            go(&mut g, Verb::Scale);
        }
        Verb::Cast => g.p[0].hand.push(ping),
        Verb::Open => set(&mut g, 0, 2, ping),
        Verb::Ritual => prepare_ritual(&mut g, pc("TG-11")),
        Verb::Merge => {
            let host =
                find(|c| c.style == "fusion" && c.fusion_count() == 2 && c.skill != Skill::Pop);
            prepare_extra(&mut g, host);
            g.p[0].hand.push(sk(Skill::Merge));
        }
        Verb::Attack => {
            g.p[0].field[0] = Some(fighter(pc("PK4"), 1300));
            if !direct {
                g.p[1].field[1] = Some(fighter(pc("PK4"), 700));
            }
            if let Some(skill) = reply {
                let r = find(|c| c.skill == skill && c.speed >= 2);
                set(&mut g, 1, 2, r);
            }
            go(&mut g, Verb::Battle);
        }
        _ => unreachable!(),
    }
    if active == 1 {
        g.active = 1;
        g.p.swap(0, 1);
    }
    g
}

// Independent expectations from the printed trigger clauses, deliberately
// not using Skill::window or the engine's speed and targeting predicates.
fn should_answer(c: &Card, root: Verb, reply: Option<Skill>, direct: bool) -> bool {
    if let Some(first) = reply {
        return matches!(c.skill, Skill::Silence | Skill::Counter)
            || (c.skill == Skill::Nope && first == Skill::Boost);
    }
    if c.kind == Kind::Spell {
        return root == Verb::Attack && c.style == "quickplay" && (!direct || c.aim == Aim::Foe);
    }
    let attack = root == Verb::Attack;
    let spell = matches!(root, Verb::Cast | Verb::Open | Verb::Ritual | Verb::Merge);
    match c.skill {
        Skill::Counter | Skill::Nope => spell,
        Skill::Clap | Skill::Silence => true,
        Skill::Surprise => !attack,
        Skill::Shrink | Skill::Deny => !attack && !spell,
        Skill::Intercept => {
            matches!(root, Verb::Special | Verb::Fuse | Verb::Pendulum)
                || (c.code == "PK14" && root == Verb::Ritual)
        }
        Skill::Parry
        | Skill::Reflect
        | Skill::Snare
        | Skill::Kick
        | Skill::Ambush
        | Skill::Rescue
        | Skill::Troll => attack,
        _ => panic!("unmapped trap {}", c.code),
    }
}

#[test]
fn every_settable_support_answers_only_its_printed_windows_for_either_player() {
    use Verb::*;
    let cases = [
        (Summon, None, false),
        (Special, None, false),
        (Fuse, None, false),
        (Pendulum, None, false),
        (Cast, None, false),
        (Open, None, false),
        (Ritual, None, false),
        (Merge, None, false),
        (Attack, None, false),
        (Attack, None, true),
        (Attack, Some(Skill::Boost), false),
        (Attack, Some(Skill::Parry), false),
        (Attack, Some(Skill::Silence), false),
    ];
    let mut checked = 0;
    let mut accepted = 0;
    let mut from_hand = std::collections::BTreeSet::new();
    for active in 0..=1 {
        for (root, reply, direct) in cases {
            let base = response_setup(root, reply, active, direct);
            let seat = if reply.is_some() { active } else { 1 - active };
            let declare = |g: &mut Game| {
                go(g, root);
                if reply.is_some() {
                    go(g, Trigger);
                }
            };
            for (id, c) in catalog()
                .cards
                .iter()
                .enumerate()
                .filter(|(_, c)| !c.is_monster() && c.style != "field")
            {
                let mut g = base.clone();
                let subject = from_id(id);
                // Slot 1 stays free in all setups, even with both scales.
                set(&mut g, seat, 1, subject);
                declare(&mut g);
                let expected = should_answer(c, root, reply, direct);
                let offered = g.intent.is_some() && g.actor() == seat && has(&g, Trigger);
                assert_eq!(
                    offered, expected,
                    "{} vs {root:?} / {reply:?}, direct={direct}, seat={seat}",
                    c.code
                );
                checked += 1;
                if offered {
                    accepted += 1;
                    let mut just_set = g.clone();
                    just_set.p[seat].traps[1].as_mut().unwrap().set_on = just_set.turn;
                    assert!(!has(&just_set, Trigger), "just set {}", c.code);
                    let mut locked = g.clone();
                    locked.p[seat].locked = true;
                    assert_eq!(
                        has(&locked, Trigger),
                        c.kind == Kind::Spell,
                        "locked {}",
                        c.code
                    );
                    if c.kind == Kind::Spell {
                        locked.p[seat].claim(id, 0);
                        assert!(!has(&locked, Trigger), "already cast {}", c.code);
                    }
                    let price = match c.skill {
                        Skill::Deny => 600,
                        Skill::Silence => 800,
                        _ => 0,
                    };
                    if price > 0 {
                        g.p[seat].lp = price;
                        assert!(!has(&g, Trigger), "{} paid last LP", c.code);
                        g.p[seat].lp = price + 1;
                        assert!(has(&g, Trigger), "{} could afford cost", c.code);
                        g.p[seat].lp = LIFE;
                    }
                    let live = g.view(seat).chain;
                    let chosen = go(&mut g, Trigger);
                    assert_eq!(chosen.from, 1);
                    assert!(g.intent.is_none(), "unresolved {}", c.code);
                    let closed = g.view(seat).resolution;
                    assert_eq!(closed.len(), live.len() + 1);
                    assert!(closed.iter().map(|r| &r.link).take(live.len()).eq(&live));
                    let last = &closed.last().unwrap().link;
                    assert_eq!(
                        (last.side, last.id, last.verb, last.from),
                        (seat, id as i32, Trigger, 1)
                    );
                    if reply.is_some() {
                        check_resolution(&g, &[("applied", 0), ("negated", 3), ("applied", 0)]);
                        check_cancel_log(&g, &[(2, "Bị chặn")]);
                    } else {
                        let outcome = match c.skill {
                            Skill::Jam | Skill::Eclipse | Skill::Wind | Skill::Return => {
                                ("lost", 2)
                            }
                            Skill::Clap | Skill::Surprise | Skill::Shrink => ("applied", 0),
                            _ if c.kind == Kind::Spell => ("applied", 0),
                            _ => ("negated", 2),
                        };
                        check_resolution(&g, &[outcome, ("applied", 0)]);
                        match outcome.0 {
                            "lost" => check_cancel_log(&g, &[(1, "Mất mục tiêu")]),
                            "negated" => check_cancel_log(&g, &[(1, "Bị chặn")]),
                            _ => check_cancel_log(&g, &[]),
                        }
                    }
                    assert_eq!(
                        g.p[seat].traps[1].is_some(),
                        c.style == "continuous",
                        "{}",
                        c.code
                    );
                }
                if c.route == Route::Hand {
                    let mut h = base.clone();
                    h.p[seat].hand.push(subject);
                    let hand_ok = expected && seat != active && h.p[seat].units().next().is_none();
                    declare(&mut h);
                    assert_eq!(
                        h.intent.is_some() && h.actor() == seat && has(&h, Hand),
                        hand_ok,
                        "hand {} vs {root:?} / {reply:?}, seat={seat}",
                        c.code
                    );
                    if hand_ok {
                        go(&mut h, Hand);
                        let result = h.view(active).resolution;
                        let last = &result.last().unwrap().link;
                        assert_eq!(
                            (last.verb, last.from, last.to, last.target),
                            (Hand, HIDDEN, HIDDEN, HIDDEN)
                        );
                        from_hand.insert(id);
                    }
                }
            }
        }
    }
    assert_eq!(from_hand.len(), 11);
    eprintln!(
        "{checked} windows, {accepted} matching responses, {} hand traps",
        from_hand.len()
    );
}

#[test]
fn a_ritual_can_destroy_an_already_resolved_continuous_response() {
    let mut g = game();
    prepare_ritual(&mut g, pc("PK5"));
    set(&mut g, 1, 1, pc("AE-20"));
    g.p[1].lp = 5500;
    go(&mut g, Verb::Ritual);
    go(&mut g, Verb::Trigger);
    // AE-20 already healed and drew. It remained in play long enough for
    // the Ritual monster's entry effect to find and remove it.
    assert_eq!(g.p[1].lp, 6200);
    assert_eq!(g.p[1].hand.len(), 1);
    assert!(g.p[1].traps[1].is_none());
    assert_eq!(
        g.p[1]
            .grave
            .iter()
            .filter(|x| x.id == pc("AE-20").id)
            .count(),
        1
    );
    let ids = g
        .events()
        .iter()
        .filter(|e| e.kind == "clean")
        .map(|e| e.id)
        .collect::<Vec<_>>();
    assert_eq!(ids, [pc("AE-20").id as i32]);
}

#[test]
fn press_b_cancels_pokemon_evolution_at_the_spell_window_only() {
    for s in 0..=1 {
        let mut g = game();
        g.active = s;
        g.p[s].hand = vec![pc("PK5"), pc("PK13"), pc("PK4")];
        set(&mut g, 1 - s, 2, pc("PK14"));
        set(
            &mut g,
            1 - s,
            4,
            find(|c| c.code != "PK14" && c.skill == Skill::Intercept),
        );
        go(&mut g, Verb::Ritual);
        assert!(cost_notes(&g, s).is_empty());
        let view = g.view(1 - s);
        assert_eq!(view.chain[0].id, pc("PK13").id as i32);
        assert!(view.cues.iter().all(|e| e.paid.is_empty()));
        assert_eq!(
            g.actions()
                .iter()
                .filter(|a| a.verb == Verb::Trigger)
                .count(),
            1
        );
        let mut other = g.clone();
        go(&mut other, Verb::Pass);
        assert!(other.p[s].units().any(|(_, u)| u.piece.id == pc("PK5").id));
        let stop = go(&mut g, Verb::Trigger);
        check_resolution(&g, &[("negated", 2), ("applied", 0)]);
        assert_eq!(g.view(1 - s).resolution[0].link, view.chain[0]);
        assert!(cost_notes(&g, s).is_empty());
        assert_eq!(stop.from, 2);
        assert_eq!(g.p[s].hand, vec![pc("PK5"), pc("PK4")]);
        assert_eq!(g.p[s].grave, vec![pc("PK13")]);
        assert!(g.p[s].units().next().is_none());
        assert!(g.view(s).cues.iter().all(|e| e.paid.is_empty()));
    }
}

#[test]
fn rickroll_ward_only_works_face_up_and_a_blank_target_never_draws() {
    for s in 0..=1 {
        for set_first in [false, true] {
            let mut g = game();
            let other = 1 - s;
            g.active = s;
            g.p[s].field[2] = Some(fighter(pc("PK4"), 1100));
            g.p[other].hand = vec![pc("Q6")];
            g.p[s].hand = vec![pc("PN25")];
            let action = if set_first {
                go(&mut g, Verb::Set);
                let mut hidden = g.clone();
                go(&mut hidden, Verb::Battle);
                go(&mut hidden, Verb::Attack);
                assert!(has(&hidden, Verb::Hand));
                Verb::Open
            } else {
                Verb::Cast
            };
            let old = g.p[s].deck.len();
            let activation = go(&mut g, action);
            assert_eq!(activation.to, HIDDEN);
            assert_eq!(g.p[s].deck.len(), old);
            let shield = g.p[s]
                .traps
                .iter()
                .position(|t| t.is_some_and(|x| x.face))
                .unwrap();
            let mut removed = g.clone();
            let ward = removed.p[s].traps[shield].take().unwrap();
            removed.p[s].grave.push(ward.piece);
            go(&mut removed, Verb::Battle);
            go(&mut removed, Verb::Attack);
            assert!(has(&removed, Verb::Hand));
            let mut face_down = g.clone();
            set(&mut face_down, other, 1, pc("Q6"));
            go(&mut face_down, Verb::Battle);
            go(&mut face_down, Verb::Attack);
            assert!(face_down.intent.is_none());
            go(&mut g, Verb::Battle);
            go(&mut g, Verb::Attack);
            assert!(g.intent.is_none());
            assert_eq!(g.p[other].lp, LIFE - 1100);
            assert_eq!(g.p[other].hand, vec![pc("Q6")]);
        }
    }
}

#[test]
fn rickroll_ward_destroys_one_target_then_draws_only_when_it_resolves() {
    let mut g = game();
    g.p[0].hand = vec![pc("PN25")];
    set(&mut g, 1, 1, pc("Q6"));
    set(&mut g, 1, 2, sk(Skill::Counter));
    let old = g.p[0].deck.len();
    assert!(g
        .actions()
        .iter()
        .filter(|a| a.verb == Verb::Cast)
        .all(|a| a.to >= 0));
    let target = select(&g, |a| a.verb == Verb::Cast && a.to == 1);
    g.play(target).unwrap();
    let mut stopped = g.clone();
    go(&mut stopped, Verb::Trigger);
    assert!(stopped.p[1].traps[1].is_some());
    assert_eq!(stopped.p[0].deck.len(), old);
    assert!(stopped.p[0].traps.iter().all(Option::is_none));
    go(&mut g, Verb::Pass);
    assert!(g.p[1].traps[1].is_none());
    assert_eq!(g.p[0].deck.len(), old - 1);
    assert!(g.p[0]
        .traps
        .iter()
        .flatten()
        .any(|x| x.face && x.piece == pc("PN25")));
}

#[test]
fn archive_finishes_above_the_hand_limit_before_discard() {
    let mut g = game();
    g.p[0].hand = ["X1", "X2", "X3", "X4", "X5", "PK4", "TG-16", "Q13"]
        .map(pc)
        .to_vec();
    g.p[0].deck.push(pc("X6"));

    let mut discard = g.clone();
    go(&mut discard, Verb::End);
    assert_eq!(discard.phase(), Phase::Discard);
    for _ in 0..2 {
        let a = select(&discard, |a| a.verb == Verb::Discard && a.from == 5);
        discard.play(a).unwrap();
    }
    assert_eq!(discard.p[0].hand.len(), 6);
    assert_eq!(discard.active(), 1);
    assert!(!discard.over());

    go(&mut g, Verb::Cast);
    assert_eq!(g.winner(), 0);
    assert_eq!(g.reason, "Đủ 6 mảnh Phong Ấn");
    assert_eq!(g.p[0].hand.len(), 8);
    assert_eq!(g.view(1).sides[0].hand, vec![HIDDEN; 8]);
    assert!(g.actions().is_empty());
}

#[test]
fn archive_counter_window_and_winning_draw_never_reveal_the_hand() {
    let mut g = game();
    g.p[0].field[0] = Some(fighter(pc("PK4"), 1600));
    g.p[1].hand = ["X1", "X2", "X3", "X4", "X5"].map(pc).to_vec();
    g.p[1].deck.push(pc("X6"));
    set(&mut g, 0, 0, sk(Skill::Counter));
    set(&mut g, 1, 0, pc("SV-16"));
    go(&mut g, Verb::Battle);
    go(&mut g, Verb::Attack);
    go(&mut g, Verb::Trigger);
    let before = g.view(0);
    assert_eq!(before.chain.len(), 2);
    assert_eq!(before.sides[1].hand, vec![HIDDEN; 5]);
    assert!(!g.over());
    let mut alternate = g.clone();
    let other = &mut alternate.p[1];
    std::mem::swap(&mut other.hand[0], other.deck.last_mut().unwrap());
    assert_eq!(before, alternate.view(0));

    let mut stopped = g.clone();
    go(&mut stopped, Verb::Trigger);
    assert!(!stopped.over());
    assert_eq!(stopped.p[1].hand.len(), 5);
    assert_eq!(stopped.p[1].deck.last().unwrap().id, pc("X6").id);

    go(&mut g, Verb::Pass);
    assert_eq!(g.winner(), 1);
    assert_eq!(g.reason, "Đủ 6 mảnh Phong Ấn");
    assert_eq!(g.view(0).sides[1].hand, vec![HIDDEN; 6]);
    assert_eq!(g.p[1].hand.last().unwrap().id, pc("X6").id);
    let cues = g.events();
    assert_eq!(cues.last().unwrap().kind, "finish");
    assert!(cues.iter().all(|e| e.id != pc("X6").id as i32));
    go(&mut alternate, Verb::Pass);
    assert_eq!(g.view(0), alternate.view(0));
    assert_ne!(g.view(1), alternate.view(1));
}

#[test]
fn archive_sixth_piece_does_not_override_a_failed_second_draw() {
    let mut g = game();
    g.p[0].hand = ["X1", "X2", "X3", "X4", "X5", "PK4", "PT30"]
        .map(pc)
        .to_vec();
    g.p[0].deck = vec![pc("X6")];
    let filter = select(&g, |a| a.verb == Verb::Cast && a.to == 5);
    g.play(filter).unwrap();
    assert_eq!(g.p[0].hand.last().unwrap().id, pc("X6").id);
    assert_eq!(g.winner(), 1);
    assert_eq!(g.reason, "Cạn bộ khi rút bài");
    assert_eq!(g.events().iter().filter(|e| e.kind == "finish").count(), 1);
}

#[test]
fn phong_an_tuner_can_draw_the_sixth_piece_on_the_opponents_turn() {
    let deck = catalog().preset("phong-an").unwrap();
    let tuner = pc("N15");
    assert!(deck.main.contains(&tuner.card().id));
    assert!(tuner.card().tuner && tuner.card().level == 3);
    let mut g = game();
    g.p[0].field[0] = Some(fighter(pc("PK4"), 1800));
    g.p[1].field[2] = Some(Unit::new(tuner, true));
    g.p[1].hand = ["X1", "X2", "X3", "X4", "X5"].map(pc).to_vec();
    g.p[1].deck.push(pc("X6"));
    go(&mut g, Verb::Battle);
    go(&mut g, Verb::Attack);
    assert_eq!(g.winner(), 1);
    assert_eq!(g.reason, "Đủ 6 mảnh Phong Ấn");
    assert_eq!(g.p[1].grave.last().unwrap().id, tuner.id);
    assert_eq!(g.p[1].hand.last().unwrap().id, pc("X6").id);
}

#[test]
fn archive_opening_draw_can_finish_for_either_seat_before_any_input() {
    // These two stock shuffles deal five different seals, with the sixth on top.
    for (home, away, seed, seat) in [
        ("phong-an", "meo", 1_042_028, 0),
        ("meo", "phong-an", 11_173_124, 1),
    ] {
        let g = Game::preset(home, away, seed, seat).unwrap();
        assert_eq!(g.revision(), 0);
        assert_eq!(g.winner(), seat as i32);
        assert_eq!(g.reason, "Đủ 6 mảnh Phong Ấn");
        assert_eq!(g.p[seat].units().count(), 0);
        assert_eq!(g.view(1 - seat).sides[seat].hand, vec![HIDDEN; 6]);
        assert_eq!(Game::replay(g.tape()).unwrap().view(0), g.view(0));
        assert!(g.events().iter().all(|e| e.id < 0));
        assert_eq!(g.events().last().unwrap().kind, "finish");
        assert!(g.actions().is_empty());
    }
}
