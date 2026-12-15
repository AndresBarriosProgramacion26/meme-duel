use meme_duel_core::{catalog, Game, Replay};
use meme_duel_studio::request;
use serde_json::{json, Value};

#[test]
fn results_match_real_bot_pairings_and_reject_in_place_reconfiguration() {
    let bytes = serde_json::to_vec(catalog()).unwrap();
    let seed = 0x0123_4567_89ab_cdefu64;
    let mut turns = 0;
    let mut wins = [0; 2];
    for (first, count) in wins.iter_mut().enumerate() {
        for k in 0..4 {
            let mut game = Game::preset("meo", "ai-hoi", seed + k, first).unwrap();
            while !game.over() {
                assert!(game.revision() < Replay::MAX_MOVES);
                game.bot(1).unwrap();
            }
            turns += game.turn();
            *count += i32::from(game.winner() == 0);
        }
    }
    let input = json!({
        "op":"simulate", "code":"MM-01", "home":"meo", "away":"ai-hoi",
        "seed":format!("{seed:016x}"), "pairs":4, "bot":1,
        "draft":{"name":"Mèo chấm công","skill":"Double","atk":3600,"route":"Chase"}
    })
    .to_string();
    let fetch = || serde_json::from_str::<Value>(&request(input.as_bytes())).unwrap();
    let result = fetch();
    assert_eq!(result["ok"], true, "{}", result["issues"]);
    assert_eq!(result["before"]["turns"], turns);
    assert_eq!(result["before"]["firstWins"], wins[0]);
    assert_eq!(result["before"]["secondWins"], wins[1]);
    assert!(result["changed"].as_u64().unwrap() > 0);
    assert_ne!(result["before"]["turns"], result["after"]["turns"]);
    for key in ["before", "after"] {
        let s = &result[key];
        assert_eq!(s["games"], 8);
        assert_eq!(s["errors"], 0);
        assert!(s["plays"].as_u64().unwrap() > 0);
        assert_eq!(s["examples"].as_array().unwrap().len(), 2);
        for first in [0, 1] {
            let ex = &s["examples"][first];
            assert_eq!(ex["first"], first);
            assert_eq!(ex["seed"], result["before"]["examples"][first]["seed"]);
            assert!((1..=3).contains(&ex["log"].as_array().unwrap().len()));
        }
    }
    let rejected = fetch();
    assert_eq!(rejected["ok"], false);
    assert!(rejected.get("after").is_none());
    assert_eq!(catalog().cards.len(), 933);
    assert_eq!(serde_json::to_vec(catalog()).unwrap(), bytes);
}
