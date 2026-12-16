//! Replay the four curated lists with genuinely independent seat and first-player assignments.
//! Args: first_seed rounds workers [level_a level_b]. Default: each of 1, 2, 3 against itself.
//! If the levels differ, also exchange the bots, keeping the seed, seats and first player fixed.
//! CSV rows are perspectives: each game belongs to both decks. "*" pools a deck's three rivals.
use meme_duel_core::{catalog, decide_level, Game, Replay, Verb};
use std::{collections::BTreeMap, env, thread};

const ALL: usize = usize::MAX;
type Key = (u8, u8, usize, usize);
type Totals = BTreeMap<Key, [u64; 18]>;

fn add(totals: &mut Totals, key: Key, row: [u64; 18]) {
    for (dst, n) in totals.entry(key).or_default().iter_mut().zip(row) {
        *dst += n;
    }
}
#[derive(Default, Clone, Copy)]
struct Activity {
    chance: bool,
    opened: bool,
    extra: bool,
    pendulum: bool,
}

fn play(totals: &mut Totals, seed: u64, ids: [usize; 2], first: usize, levels: [u8; 2]) {
    let lists = ids.map(|i| &catalog().curated[i].deck);
    let mut g = Game::preset(&lists[0].id, &lists[1].id, seed, first).unwrap();
    assert_eq!([&g.tape().decks[0], &g.tape().decks[1]], lists);
    let mut activity = [Activity::default(); 2];
    while !g.over() {
        assert!(g.revision() < Replay::MAX_MOVES);
        let v = g.view(g.actor());
        let i = decide_level(&v, levels[v.actor]).expect("No legal action");
        if v.turn <= 2 && v.active == v.actor {
            activity[v.actor].chance = true;
        }
        g.play(v.actions[i]).unwrap();
        for cue in g.events() {
            if matches!(cue.kind, "summon" | "extra" | "setunit") {
                let a = &mut activity[cue.side];
                a.opened |= v.turn <= 2 && cue.side == v.active;
                a.extra |= cue.kind == "extra";
                a.pendulum |= cue.entry == Some(Verb::Pendulum);
            }
        }
    }

    let replay = Game::replay(g.tape()).expect("Invalid replay");
    assert!(replay.over());
    assert_eq!(replay.tape().moves, g.tape().moves);
    for s in 0..2 {
        let other = 1 - s;
        let end = g.view(s);
        assert_eq!(
            serde_json::to_vec(&end).unwrap(),
            serde_json::to_vec(&replay.view(s)).unwrap()
        );
        let win = g.winner() == s as i32;
        let a = activity[s];
        let row = [
            1,
            win as u64,
            (g.winner() < 0) as u64,
            (g.winner() == other as i32) as u64,
            (s == first) as u64,
            (win && s == first) as u64,
            (s != first) as u64,
            (win && s != first) as u64,
            (win && s == 0) as u64,
            (win && s == 1) as u64,
            (win && end.reason == "Đủ 6 mảnh Phong Ấn") as u64,
            (win && end.reason == "Cạn bộ khi rút bài") as u64,
            a.chance as u64,
            a.opened as u64,
            a.extra as u64,
            a.pendulum as u64,
            u64::from(g.turn()),
            g.revision() as u64,
        ];
        for rival in [ids[other], ALL] {
            add(totals, (levels[s], levels[other], ids[s], rival), row);
        }
    }
}

fn run(base: u64, count: u64, workers: usize, levels: [u8; 2]) {
    let decks = &catalog().curated;
    assert_eq!(decks.len(), 4);
    let crossed = levels[0] != levels[1];
    let totals = thread::scope(|scope| {
        let jobs = (0..workers)
            .map(|n| {
                scope.spawn(move || {
                    let mut local = Totals::new();
                    for seed in (base..base + count).skip(n).step_by(workers) {
                        for i in 0..decks.len() {
                            for j in i + 1..decks.len() {
                                for pair in [[i, j], [j, i]] {
                                    for first in 0..2 {
                                        play(&mut local, seed, pair, first, levels);
                                        if crossed {
                                            play(
                                                &mut local,
                                                seed,
                                                pair,
                                                first,
                                                [levels[1], levels[0]],
                                            );
                                        }
                                    }
                                }
                            }
                        }
                    }
                    local
                })
            })
            .collect::<Vec<_>>();
        let mut combined = Totals::new();
        for job in jobs {
            for (key, row) in job.join().unwrap() {
                add(&mut combined, key, row);
            }
        }
        combined
    });
    assert_eq!(totals.len(), if crossed { 32 } else { 16 });
    for ((level, opp, deck, rival), row) in totals {
        let opponent = if rival == ALL {
            "*"
        } else {
            &decks[rival].deck.id
        };
        let [n, w, d, l, n1, w1, n2, w2, ws0, ws1, ..] = row;
        assert_eq!(n, count * if rival == ALL { 12 } else { 4 });
        assert_eq!((n, w, w, n1), (w + d + l, w1 + w2, ws0 + ws1, n2));
        let pct = |wins, matches| 100.0 * wins as f64 / matches as f64;
        print!("{level},{opp},{},{opponent}", decks[deck].deck.id);
        for v in row {
            print!(",{v}");
        }
        println!(",{:.4},{:.4},{:.4}", pct(w, n), pct(w1, n1), pct(w2, n2));
    }
    let games = count * if crossed { 48 } else { 24 };
    eprintln!(
        "Replayed {games} games at {levels:?}, seeds {base}..={}",
        base + count - 1
    );
}

fn main() {
    let args = env::args()
        .skip(1)
        .map(|s| s.parse::<u64>().expect("Expected integer"))
        .collect::<Vec<_>>();
    let (base, n, workers, levels) = match args.as_slice() {
        [] => (83_215_513, 2048, 3, vec![[1, 1], [2, 2], [3, 3]]),
        &[b, k, w] => (b, k, w, vec![[1, 1], [2, 2], [3, 3]]),
        &[b, k, w, a, c] if (1..=3).contains(&a) && (1..=3).contains(&c) => {
            (b, k, w, vec![[a as u8, c as u8]])
        }
        _ => panic!("Usage: curated_pairs first_seed rounds workers [level_a level_b]"),
    };
    assert!(
        (1..=3).contains(&workers)
            && n > 0
            && base.checked_add(n).is_some_and(|x| x <= 2_147_483_648)
    );
    println!("level,rival_level,deck,rival,games,wins,draws,losses,first_games,first_wins,second_games,second_wins,seat0_wins,seat1_wins,seal_wins,deckout_wins,opening_turns,opening_units,extra_games,pendulum_games,sum_turns,sum_moves,win_pct,first_pct,second_pct");
    for pair in levels {
        run(base, n, workers as usize, pair)
    }
}
