//! Executable examples referenced by docs/rust/VIET-HIEU-UNG.md.
//! These use ordinary replay input. No setup modifies Game internals.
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

// Reproduce the fourth decision twice, once by passing and once with the
// recorded counter. This also checks who can see the available actions.
fn run_chain(sample: &Sample, lp: i32, expected: [(&str, usize, Verb, i32); 4]) -> (Game, Game) {
    let step = sample.step;
    let tape = &sample.tape;
    let mut g = Game::start(tape.decks.clone(), tape.seed, tape.first).unwrap();
    for &a in &tape.moves[..step] {
        apply(&mut g, a);
    }
    assert_eq!(g.view(0).sides[0].lp, lp);
    assert_eq!(tape.moves.len() - step, expected.len());
    let mut passed = None;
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
            assert!(decline.view(1).chain.is_empty());
            passed = Some(decline);
        }
        apply(&mut g, a);
    }
    assert!(g.view(1).chain.is_empty());
    check_replay(&g, tape);
    (g, passed.unwrap())
}

#[test]
fn published_chain_end_to_end() {
    let clip = sample("chain");
    assert_eq!((clip.step, clip.tape.seed), (15, 2178));
    let (g, decline) = run_chain(
        &clip,
        5800,
        [
            ("BR-01", 0, Verb::Summon, 1),
            ("TN15", 1, Verb::Trigger, 2),
            ("BR-17", 0, Verb::Trigger, 3),
            ("CP20", 1, Verb::Trigger, 3),
        ],
    );
    let branch = decline.view(1);
    assert_eq!((branch.sides[0].lp, branch.sides[1].lp), (5800, 8000));
    assert_eq!(branch.sides[1].supports[1].id, id("CP20"));
    assert!(branch.sides[1].supports[1].hidden);
    assert!(branch.sides[1].grave.contains(&id("TN15")));
    assert_eq!(branch.sides[0].units[2].id, id("BR-01"));
    assert_eq!(
        branch
            .cues
            .iter()
            .map(|e| (e.kind, e.id))
            .collect::<Vec<_>>(),
        [("cancel", id("TN15")), ("summon", id("BR-01"))]
    );
    let end = g.view(1);
    assert_eq!((end.sides[0].lp, end.sides[1].lp), (4900, 8000));
    assert_eq!(end.sides[0].units[2].id, id("BR-01"));
    assert!(end.sides[0].grave.contains(&id("BR-17")));
    assert!(end.sides[1].grave.ends_with(&[id("CP20"), id("TN15")]));
    assert_eq!(end.sides[1].hand.len(), branch.sides[1].hand.len() + 1);
    assert_eq!(
        end.cues
            .iter()
            .map(|e| (e.kind, e.id, e.n))
            .collect::<Vec<_>>(),
        [
            ("trap", id("CP20"), 0),
            ("damage", HIDDEN, 300),
            ("cancel", id("BR-17"), 0),
            ("damage", HIDDEN, 600),
            ("draw", HIDDEN, 0),
            ("summon", id("BR-01"), 0),
        ]
    );
}

// Preserve coverage of the former example: the second trap stays face-up
// and a special summon still draws after both counters resolve.
#[test]
fn archived_chain_keeps_the_surviving_trap() {
    let clip: Sample = serde_json::from_str(include_str!("fixtures/chain-330.json")).unwrap();
    assert_eq!((clip.step, clip.tape.seed), (18, 330));
    let (g, decline) = run_chain(
        &clip,
        5100,
        [
            ("AH-05", 0, Verb::Special, 1),
            ("BR-19", 1, Verb::Trigger, 2),
            ("AH-02", 0, Verb::Trigger, 3),
            ("BR-17", 1, Verb::Trigger, 3),
        ],
    );
    let branch = decline.view(1);
    assert_eq!(branch.sides[0].lp, 5100);
    assert!(branch.sides[1].grave.contains(&id("BR-19")));
    assert_eq!(branch.sides[1].supports[2].id, id("BR-17"));
    let end = g.view(1);
    assert_eq!((end.sides[0].lp, end.sides[1].lp), (4200, 7700));
    assert_eq!(end.sides[0].units[2].id, id("AH-05"));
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
            ("summon", id("AH-05"), 0),
            ("draw", HIDDEN, 0),
        ]
    );
}

#[test]
fn published_cat_opener_pays_for_exactly_one_synchro() {
    let Sample { step, tape, .. } = sample("synchro");
    let mut g = Game::start(tape.decks.clone(), tape.seed, tape.first).unwrap();
    assert_eq!((step, tape.seed, tape.moves.len()), (0, 1488, 2));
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

#[test]
fn the_same_monster_can_lose_its_summon_or_just_its_attack() {
    // Counterexamples in KIEM-THU-THE.md. No hidden setup or manual deck edits.
    for (seed, first, rev, verb, trap) in [
        (260, 0, 26, Verb::Fuse, "AH-13"),
        (107, 1, 68, Verb::Attack, "AH-11"),
    ] {
        let mut g = Game::preset("meo", "ai-hoi", seed, first).unwrap();
        for _ in 0..rev {
            g.bot(1).unwrap();
        }
        let before = g.view(1);
        assert_eq!(before.actor, 1);
        assert_eq!(before.chain.len(), 1);
        let pending = &before.chain[0];
        assert_eq!(
            (pending.side, pending.id, pending.verb),
            (0, id("MM-E1"), verb)
        );
        g.bot(1).unwrap();
        let after = g.view(0);
        assert!(after.chain.is_empty());
        let event = |kind, code| {
            after
                .cues
                .iter()
                .any(|e| e.kind == kind && e.id == id(code))
        };
        assert!(event("trap", trap) && event("cancel", "MM-E1"));
        let cats = &after.sides[0];
        if verb == Verb::Fuse {
            let prior = &before.sides;
            assert_eq!((prior[0].lp, prior[1].lp), (7300, 8000));
            assert_eq!((cats.lp, after.sides[1].lp), (7000, 7400));
            assert_eq!(prior[0].lp - cats.lp, 300);
            assert_eq!(prior[1].lp - after.sides[1].lp, 600);
            assert!(before.sides[0]
                .grave
                .ends_with(&[id("MM-01"), id("CE1-MM4")]));
            assert_eq!(cats.grave.last(), Some(&id("MM-E1")));
            assert!(cats.units.iter().all(|u| u.id != id("MM-E1")));
        } else {
            assert_eq!(cats.units[pending.from as usize].id, id("MM-E1"));
            assert!(after.cues.iter().any(|e| e.kind == "draw" && e.side == 1));
        }
        check_replay(&g, g.tape());
    }
}
