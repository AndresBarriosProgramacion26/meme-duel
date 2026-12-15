//! Executable examples referenced by docs/rust/VIET-HIEU-UNG.md.
//! Both use ordinary replay input. No setup modifies Game internals.
use meme_duel_core::{card, catalog, Action, Game, Replay, Verb, HIDDEN};
use serde::Deserialize;

#[derive(Deserialize)]
struct Sample {
    key: String,
    step: usize,
    tape: Replay,
}

#[derive(Deserialize)]
struct Samples {
    clips: Vec<Sample>,
}

fn sample(name: &str) -> Sample {
    let data = include_str!("../../../arena/data/showcase.json");
    serde_json::from_str::<Samples>(data)
        .unwrap()
        .clips
        .into_iter()
        .find(|c| c.key == name)
        .unwrap()
}

fn id(code: &str) -> i32 {
    catalog().code(code).unwrap() as i32
}

fn apply(g: &mut Game, a: Action) {
    let v = g.view(g.actor());
    let index = v.actions.iter().position(|x| x == &a).unwrap();
    g.select(v.rev, index).unwrap();
}

fn check_replay(g: &Game, tape: &Replay) {
    let replay = Game::replay(tape).unwrap();
    for seat in 0..=1 {
        assert_eq!(replay.view(seat), g.view(seat));
    }
}

#[test]
fn published_chain_end_to_end() {
    let Sample { step, tape, .. } = sample("chain");
    let mut g = Game::start(tape.decks.clone(), tape.seed, tape.first).unwrap();
    assert_eq!((step, tape.seed), (16, 0));
    for &a in &tape.moves[..step] {
        apply(&mut g, a);
    }
    assert_eq!(g.view(0).sides[0].lp, 4850);
    let expected = [
        ("AH-03", 0, Verb::Special, 1),
        ("BR-19", 1, Verb::Trigger, 2),
        ("AH-02", 0, Verb::Trigger, 3),
        ("BR-17", 1, Verb::Trigger, 3),
    ];
    assert_eq!(tape.moves.len() - step, expected.len());
    for (n, (code, seat, verb, speed)) in expected.into_iter().enumerate() {
        let v = g.view(g.actor());
        let a = tape.moves[step + n];
        let c = card(v.source(a) as usize);
        assert_eq!(
            (c.code.as_str(), v.actor, a.verb, c.speed),
            (code, seat, verb, speed)
        );
        assert_eq!(v.chain.len(), n);
        assert!(g.view(1 - seat).actions.is_empty());
        println!(
            "rev={} seat={} {} {:?} {:?} speed={}",
            v.rev, seat, code, c.skill, c.route, c.speed
        );
        if n == 3 {
            let mut decline = g.clone();
            let pass = v
                .actions
                .iter()
                .copied()
                .find(|a| a.verb == Verb::Pass)
                .unwrap();
            apply(&mut decline, pass);
            let branch = decline.view(1);
            assert_eq!(branch.sides[0].lp, 4850);
            assert!(branch.sides[1].grave.contains(&id("BR-19")));
            assert_eq!(branch.sides[1].supports[2].id, id("BR-17"));
        }
        apply(&mut g, a);
    }
    let end = g.view(1);
    assert!(end.chain.is_empty());
    assert_eq!((end.sides[0].lp, end.sides[1].lp), (3950, 8000));
    assert_eq!(end.sides[0].units[2].id, id("AH-03"));
    assert!(end.sides[0].grave.contains(&id("AH-02")));
    assert!(end.sides[1].grave.contains(&id("BR-17")));
    assert_eq!(end.sides[1].supports[1].id, id("BR-19"));
    assert!(!end.sides[1].supports[1].hidden);
    let events = end
        .cues
        .iter()
        .map(|e| (e.kind, e.id, e.n))
        .collect::<Vec<_>>();
    assert_eq!(
        events,
        [
            ("trap", id("BR-17"), 0),
            ("damage", HIDDEN, 300),
            ("cancel", id("AH-02"), 0),
            ("damage", HIDDEN, 600),
            ("draw", HIDDEN, 0),
            ("summon", id("AH-03"), 0),
            ("draw", HIDDEN, 0),
        ]
    );
    println!("LP 4850 -> {}, {:?} ", end.sides[0].lp, events);
    check_replay(&g, &tape);
}

#[test]
fn published_cat_opener_pays_for_exactly_one_synchro() {
    let Sample { step, tape, .. } = sample("synchro");
    let mut g = Game::start(tape.decks.clone(), tape.seed, tape.first).unwrap();
    assert_eq!((step, tape.seed, tape.moves.len()), (0, 105, 2));
    let first = tape.moves[0];
    let second = tape.moves[1];
    assert_eq!(g.view(0).source(first), id("MM-01"));
    apply(&mut g, first);
    let middle = g.view(0);
    let units = &middle.sides[0].units;
    assert_eq!(units[1].id, id("MM-01"));
    assert_eq!(units[0].id, id("MM-03"));
    assert!(units[0].guard);
    assert_eq!(middle.sides[0].deck, 33);
    assert!(middle.cues.iter().all(|e| e.kind != "roll"));
    assert_eq!(middle.source(second), id("MM-E1"));
    assert_eq!((second.verb, second.material), (Verb::Fuse, 3));
    apply(&mut g, second);
    let arrived = g
        .events()
        .iter()
        .find(|e| e.kind == "extra" && e.id == id("MM-E1"))
        .unwrap();
    assert_eq!(arrived.paid.len(), 2);
    for (code, slot) in [("MM-01", 1), ("MM-03", 0)] {
        assert!(arrived
            .paid
            .iter()
            .any(|p| p.id == id(code) && p.slot == slot));
    }
    check_replay(&g, &tape);
}
