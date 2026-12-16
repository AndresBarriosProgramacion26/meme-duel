//! Exercise the same seat-zero checkpoints that Unity opens in Academy.cs.
use meme_duel_core::{card, catalog, slots, Game, Replay, Verb, View, EMPTY, HIDDEN, LIFE, SLOTS};
use serde::Deserialize;
use std::collections::{HashMap, HashSet};

#[derive(Deserialize)]
struct Book {
    lessons: Vec<Lesson>,
}

#[derive(Deserialize)]
#[serde(deny_unknown_fields)]
struct Lesson {
    key: String,
    start: usize,
    level: usize,
    title: String,
    intro: String,
    question: String,
    choices: [String; 3],
    feedback: [String; 3],
    answer: usize,
    turns: Vec<Exercise>,
    summary: String,
}

#[derive(Deserialize)]
#[serde(deny_unknown_fields)]
struct Exercise {
    verb: Verb,
    code: String,
    goal: String,
    hint: String,
    result: String,
}

fn lessons() -> Vec<Lesson> {
    serde_json::from_str::<Book>(include_str!("../../data/academy.json"))
        .unwrap()
        .lessons
}

#[test]
fn study_progress_and_three_choice_quizzes() {
    // The profile stores key-start, not the row index. Two lessons share chapter1.
    let checkpoints = [
        ("duo-0", 2),
        ("chapter1-0", 4),
        ("chapter1-18", 5),
        ("reflect-7", 1),
        ("final-37", 1),
        ("meo-0", 3),
        ("xyz-4", 3),
        ("link-0", 2),
        ("ritual-0", 2),
        ("fusion-3", 1),
        ("pendulum-0", 4),
        ("chain-17", 1),
        ("trieu-dinh-0", 2),
        ("chapter8-30", 5),
        ("seal-0", 3),
    ];
    let book = lessons();
    assert_eq!(book.len(), checkpoints.len());
    let mut tokens = HashSet::new();
    for (i, lesson) in book.iter().enumerate() {
        let key = format!("{}-{}", lesson.key, lesson.start);
        assert!(tokens.insert(key.clone()), "duplicate progress token {key}");
        assert_eq!((key.as_str(), lesson.turns.len()), checkpoints[i]);
        assert_eq!(lesson.level, i / 5, "{key}");
        for text in [
            &lesson.title,
            &lesson.intro,
            &lesson.question,
            &lesson.summary,
        ] {
            assert!(!text.trim().is_empty(), "{key}: missing text");
        }
        assert!(lesson.answer < 3, "{key}: invalid answer");
        let mut choices = HashSet::new();
        for (n, choice) in lesson.choices.iter().enumerate() {
            let label = choice.trim().to_lowercase();
            assert!(
                !label.is_empty() && choices.insert(label),
                "{key}: choice {n}"
            );
            let feedback = lesson.feedback[n].trim();
            assert!(!feedback.is_empty(), "{key}: missing feedback {n}");
            // The Vietnamese book marks exactly one explanation as correct.
            assert_eq!(
                feedback.starts_with("Đúng"),
                n == lesson.answer,
                "{key}: choice {n}"
            );
        }
        assert!(
            lesson.turns.iter().any(|t| !t.code.is_empty()),
            "{key}: missing cover"
        );
    }
}

fn recordings() -> HashMap<String, Replay> {
    #[derive(Deserialize)]
    struct Reel {
        clips: Vec<Clip>,
    }
    #[derive(Deserialize)]
    struct Clip {
        key: String,
        tape: Replay,
    }
    let mut tapes = HashMap::new();
    for data in [
        include_str!("../../data/showcase.json"),
        include_str!("../../data/tutorials.json"),
        include_str!("../../data/practice.json"),
    ] {
        for clip in serde_json::from_str::<Reel>(data).unwrap().clips {
            assert!(
                !tapes.contains_key(&clip.key),
                "ambiguous clip {}",
                clip.key
            );
            tapes.insert(clip.key, clip.tape);
        }
    }
    tapes
}

fn id(code: &str) -> i32 {
    catalog()
        .code(code)
        .unwrap_or_else(|| panic!("unknown card {code}")) as i32
}

#[test]
fn each_guided_action_is_selectable_and_resumable() {
    let clips = recordings();
    let review: serde_json::Value =
        serde_json::from_str(include_str!("../../data/meme-review.json")).unwrap();
    let mut steps = 0;
    for lesson in lessons() {
        let key = format!("{}-{}", lesson.key, lesson.start);
        let tape = &clips[&lesson.key];
        for deck in &tape.decks {
            assert_eq!(catalog().preset(&deck.id), Some(deck), "{key}");
        }
        assert_eq!(Game::replay(tape).unwrap().tape(), tape, "{key}");
        assert!(
            lesson.start + lesson.turns.len() <= tape.moves.len(),
            "{key}"
        );
        // start is an absolute revision. A showcase clip's own step can differ.
        let mut prefix = tape.clone();
        prefix.moves.truncate(lesson.start);
        let mut game = Game::replay(&prefix).unwrap();
        let mut frames = vec![game.view(0)];
        for (offset, task) in lesson.turns.iter().enumerate() {
            let rev = lesson.start + offset;
            let action = tape.moves[rev];
            let board = &frames[offset];
            let at = format!("{key} rev {rev}");
            for text in [&task.goal, &task.hint, &task.result] {
                assert!(!text.trim().is_empty(), "{at}: missing instruction");
            }
            assert_eq!(
                (board.rev, board.actor, game.over()),
                (rev, 0, false),
                "{at}"
            );
            assert_eq!(action.verb, task.verb, "{at}");
            let index = board
                .actions
                .iter()
                .position(|a| *a == action)
                .unwrap_or_else(|| panic!("{at}: unavailable move {action:?}"));
            let source = board.source(board.actions[index]);
            if task.code.is_empty() {
                assert_eq!(source, EMPTY, "{at}: missing card code");
            } else {
                assert_eq!(source, id(&task.code), "{at}: expected {}", task.code);
                assert!(!card(source as usize).held, "{at}");
                let audit = &review[&task.code];
                assert_eq!(audit["status"], "confirmed", "{at}");
                assert_eq!(audit["art"], "match", "{at}");
            }
            if task.verb == Verb::Ritual {
                assert_eq!(board.via_id(action), id("PK13"), "{at}: Tiến Hoá");
            }
            game.select(rev, index)
                .unwrap_or_else(|e| panic!("{at}: {e}"));
            prefix.moves.push(action);
            let resumed = Game::replay(&prefix).unwrap().view(0);
            assert_eq!(game.view(0), resumed, "{at}: resume drift");
            // Verify the pieces the player picked against the actual arrival cue,
            // not just the card left in the destination after a follow-up effect.
            if action.material != 0 {
                let cue = resumed
                    .cues
                    .iter()
                    .find(|c| c.entry == Some(task.verb) && c.id == source && c.slot == action.to)
                    .unwrap_or_else(|| panic!("{at}: missing arrival"));
                let own = &board.sides[0];
                let mut paid = Vec::new();
                for k in slots(action.material) {
                    let material = if k < SLOTS {
                        (own.units[k].id, k as i32)
                    } else {
                        (own.hand[k - SLOTS], HIDDEN)
                    };
                    paid.push(material);
                }
                let mut shown: Vec<_> = cue.paid.iter().map(|p| (p.id, p.slot)).collect();
                paid.sort_unstable();
                shown.sort_unstable();
                assert_eq!(paid, shown, "{at}: material mismatch");
            }
            frames.push(resumed);
            steps += 1;
        }
        check_example(&key, &frames);
    }
    assert_eq!(steps, 39);
}

// A legal move can still teach the wrong lesson after a balance change.
fn check_example(key: &str, frames: &[View]) {
    let before = &frames[0];
    let end = frames.last().unwrap();
    let [me, them] = &end.sides;
    match key {
        "duo-0" => {
            assert_eq!((me.lp, them.lp, me.normal), (LIFE, LIFE, 0));
            assert_eq!((me.units[1].atk, me.units[3].atk), (1900, 800));
        }
        "chapter1-0" => {
            assert!(!frames[3].actions.iter().any(|a| a.verb == Verb::Battle));
            assert!(me.units[2].shield);
            assert_eq!((end.turn, me.units[2].atk, me.hand.len()), (2, 2600, 4));
        }
        "chapter1-18" => assert_eq!((frames[2].sides[1].lp, them.lp, me.lp), (6600, 3400, 7700)),
        "reflect-7" => {
            assert_eq!((before.active, before.sides[0].occupied()), (1, 0));
            assert_eq!((me.lp, before.sides[1].lp - them.lp), (LIFE, 1200));
        }
        "final-37" => assert_eq!((before.sides[1].lp, them.lp, end.winner), (2900, 0, 0)),
        "meo-0" => assert_eq!(me.units[3].atk, 1500),
        "xyz-4" => assert_eq!((me.units[2].overlay.len(), me.units[2].atk), (2, 2950)),
        "link-0" => assert_eq!((me.units[5].id, me.units[5].atk), (id("AH-E2"), 1650)),
        "ritual-0" => assert_eq!((me.units[2].atk, before.sides[1].lp - them.lp), (2800, 300)),
        "fusion-3" => {
            let paid = &end
                .cues
                .iter()
                .find(|c| c.entry == Some(Verb::Fuse))
                .unwrap()
                .paid;
            assert_eq!(paid.len(), 4);
            assert!(paid
                .iter()
                .any(|p| p.slot >= 0 && before.sides[0].units[p.slot as usize].guard));
            assert_eq!(
                (me.units[0].id, me.units[0].guard, me.units[2].atk),
                (id("BR-09"), true, 3500)
            );
        }
        "pendulum-0" => {
            let scale = |k: usize| card(me.supports[k].id as usize).scale;
            assert_eq!((scale(0), scale(4)), (1, 8));
            assert_eq!((me.occupied(), me.normal, me.units[3].atk), (2, 1, 1500));
            assert!(me.units[1].shield);
        }
        "chain-17" => {
            assert_eq!((before.chain.len(), end.chain.len(), end.actor), (2, 3, 1));
            assert_eq!(end.chain[2].id, id("BR-17"));
        }
        "trieu-dinh-0" => {
            let pair = &frames[1].sides[0].units;
            assert_eq!(pair[0].id, id("PT4"));
            assert!(card(pair[0].id as usize).tuner && !card(pair[2].id as usize).tuner);
            assert_eq!(me.units[2].atk, 2300);
        }
        "chapter8-30" => {
            let hit = &frames[3].sides[1];
            let target = &frames[2].sides[1].units[1];
            assert!(target.shield && !hit.units[1].shield);
            assert_eq!(hit.units[1].id, target.id);
            assert!(frames[4].sides[1].units[1].empty());
            assert_eq!((hit.lp, frames[4].sides[1].lp, them.lp), (4850, 3200, 2800));
            assert!(them.grave.contains(&id("X6")));
        }
        "seal-0" => {
            assert_eq!(end.winner, 0);
            for code in ["X1", "X2", "X5", "X6"] {
                assert!(me.hand.contains(&id(code)), "{code}");
            }
            for code in ["X3", "X4"] {
                assert!(
                    me.units.iter().any(|u| u.id == id(code) && !u.hidden),
                    "{code}"
                );
            }
        }
        _ => panic!("missing lesson outcome {key}"),
    }
}
