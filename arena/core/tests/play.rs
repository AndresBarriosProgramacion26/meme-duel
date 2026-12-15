use meme_duel_core::*;
#[test]
fn presets_can_finish_on_each_seat_and_replay() {
    let cat = catalog();
    for (i, deck) in cat.decks.iter().enumerate() {
        let other = &cat.decks[(i * 13 + 11) % cat.decks.len()];
        for first in 0..2 {
            let mut g =
                Game::start([deck.clone(), other.clone()], 0xcee + i as u64, first).unwrap();
            let mut n = 0;
            while !g.over() {
                let v = g.view(g.actor());
                assert!(!v.actions.is_empty(), "{} {} {n}", deck.id, other.id);
                assert!(g.view(1 - g.actor()).actions.is_empty());
                assert!(v.sides[1 - g.actor()].hand.iter().all(|&x| x == HIDDEN));
                assert!((5..7).all(|k| v.sides[0].units[k].empty() || v.sides[1].units[k].empty()));
                assert!(v.sides.iter().all(|p| p.lp >= 0 && p.lp <= LIFE));
                assert!(n < 1400, "{} {} {}", deck.id, other.id, n);
                g.bot(1).unwrap();
                n += 1;
            }
            let r = Game::replay(g.tape()).unwrap();
            for s in 0..2 {
                assert_eq!(g.view(s), r.view(s))
            }
        }
    }
}
#[test]
fn hidden_actions_and_stale_input() {
    let mut g = Game::preset("meo", "brainrot", 511, 0).unwrap();
    let v = g.view(0);
    assert_eq!(v.turn, 1);
    assert!(v.actions.iter().all(|a| a.verb != Verb::Battle));
    let i = v
        .actions
        .iter()
        .position(|a| a.verb == Verb::Summon && a.guard)
        .unwrap();
    let slot = v.actions[i].to as usize;
    g.select(0, i).unwrap();
    let after = g.view(1);
    assert_eq!(after.sides[0].units[slot].id, HIDDEN);
    assert_eq!(after.sides[0].units[slot].def, 0);
    assert_eq!(after.cues.last().unwrap().id, HIDDEN);
    assert!(g.select(0, i).is_err());
    assert_eq!(g.view(1), after);
    let mut t = g.tape().clone();
    t.moves[0].to = 1000;
    assert!(Game::replay(&t).is_err())
}
