use meme_duel_core::*;
use std::collections::HashSet;
#[test]
fn exported_inventory_is_complete() {
    let c = catalog();
    assert_eq!(c.cards.len(), 933);
    assert_eq!(c.decks.len(), 35);
    assert_eq!(
        c.cards
            .iter()
            .filter(|v| v.art.is_none())
            .map(|v| v.code.as_str())
            .collect::<Vec<_>>(),
        vec!["BD12"]
    );
    assert_eq!(c.cards.iter().filter(|v| v.extra).count(), 96);
    let all: HashSet<_> = c.cards.iter().map(|v| v.skill).collect();
    assert_eq!(
        all.len(),
        Skill::ALL.len(),
        "{:?}",
        Skill::ALL
            .iter()
            .filter(|s| !all.contains(s))
            .collect::<Vec<_>>()
    );
    for x in &c.cards {
        assert!(!x.text.is_empty() && !x.role.is_empty());
        if x.is_link() {
            assert_eq!(x.level as usize, x.arrows.len(), "{}", x.code)
        }
        assert!(x.kind == Kind::Monster || x.level == 0);
    }
    for d in &c.decks {
        c.validate(d).unwrap()
    }
}
#[test]
fn names_do_not_replace_ids() {
    let c = catalog();
    let (a, b) = (c.code("BR-03").unwrap(), c.code("RL3").unwrap());
    assert_ne!(a, b);
    assert_eq!(card(a).name, card(b).name);
    assert_eq!((card(a).atk, card(b).atk), (1700, 300));
    let mut bad = c.decks[0].clone();
    bad.main[1] = bad.extra[0].clone();
    assert!(c.validate(&bad).is_err());
    bad.main.fill(c.cards[0].id.clone());
    assert!(c.validate(&bad).is_err())
}
