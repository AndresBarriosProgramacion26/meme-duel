use meme_duel_core::{card, catalog, studio, Game, Skill};

#[test]
fn mirror_opponent_and_any_ordinary_replay_keep_the_official_print() {
    let db = catalog();
    let original = serde_json::to_vec(db).unwrap();
    let id = db.code("MM-01").unwrap();
    let deck = db.preset("meo").unwrap();
    let seed = (0..2000)
        .find(|seed| {
            let g = Game::preset("meo", "meo", *seed, 0).unwrap();
            (0..=1).all(|s| g.view(s).sides[s].hand.contains(&(id as i32)))
        })
        .unwrap();
    let clean = Game::preset("meo", "meo", seed, 0).unwrap();
    let mut print = card(id).clone();
    print.atk = 3400;
    print.original.name = "Chỉ bên thử".into();
    print.skill = Skill::Double;
    studio::describe(&mut print);
    let (copy, slot) = studio::trial(deck, print).unwrap();
    let test = Game::start([copy, deck.clone()], seed, 0).unwrap();
    let us = &test.view(0).sides[0];
    let them = &test.view(1).sides[1];
    let count = |hand: &[i32], target| hand.iter().filter(|v| **v == target).count();
    assert_eq!(
        count(&us.hand, slot as i32),
        count(&clean.view(0).sides[0].hand, id as i32)
    );
    assert!(!us.hand.contains(&(id as i32)));
    assert!(!them.hand.contains(&(slot as i32)));
    assert_eq!(them, &clean.view(1).sides[1]);
    assert_eq!(card(slot).atk, 3400);
    assert_eq!(card(slot).code, card(id).code);
    assert_eq!(card(slot).id, card(id).id);
    assert_ne!(card(slot).atk, card(id).atk);
    assert_eq!(catalog().code("MM-01"), Some(id));
    assert_eq!(catalog().id(&card(slot).id), Some(id));
    let replay = Game::replay(clean.tape()).unwrap();
    for s in [0, 1] {
        assert_eq!(clean.view(s), replay.view(s));
    }
    assert_eq!(catalog().cards.len(), 933);
    assert_eq!(original, serde_json::to_vec(catalog()).unwrap());
}
