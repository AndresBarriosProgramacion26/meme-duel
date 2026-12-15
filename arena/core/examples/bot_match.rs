//! Paired, deterministic matchups for all presets. Arguments: challenger, reference,
//! rounds, seed offset, workers. Timing excludes View construction and game resolution.
use meme_duel_core::{catalog, decide_level, Game};
use std::{env, thread, time::Instant};

#[derive(Default, Clone, Copy)]
struct Record {
    wins: u64,
    draws: u64,
    losses: u64,
}
impl Record {
    fn count(self) -> u64 {
        self.wins + self.draws + self.losses
    }
    fn score(self) -> f64 {
        100. * (self.wins as f64 + self.draws as f64 / 2.) / self.count() as f64
    }
    fn result(&mut self, n: usize) {
        match n {
            2 => self.wins += 1,
            1 => self.draws += 1,
            _ => self.losses += 1,
        }
    }
    fn report(self, label: &str) {
        println!(
            "{label:19} {:>6} W {:>5} D {:>5} L {:>6}  {:>6.2}%",
            self.count(),
            self.wins,
            self.draws,
            self.losses,
            self.score()
        )
    }
}
#[derive(Clone, Copy)]
struct Match {
    deck: [usize; 2],
    seed: u64,
    first: usize,
}
struct Pair {
    scores: [usize; 2],
    steps: usize,
    turns: u64,
    hash: u64,
}
struct Worker {
    results: Vec<(usize, Pair)>,
    times: [Vec<u64>; 2],
}

fn mix(mut z: u64) -> u64 {
    z = (z ^ (z >> 30)).wrapping_mul(0xbf58476d1ce4e5b9);
    z = (z ^ (z >> 27)).wrapping_mul(0x94d049bb133111eb);
    z ^ (z >> 31)
}

fn run_pair(m: Match, levels: [u8; 2], times: &mut [Vec<u64>; 2]) -> Result<Pair, String> {
    let mut result = Pair {
        scores: [0, 0],
        steps: 0,
        turns: 0,
        hash: m.seed ^ m.first as u64,
    };
    for challenger in 0..2 {
        let mut game = Game::start(m.deck.map(|n| catalog().decks[n].clone()), m.seed, m.first)?;
        while !game.over() {
            if game.revision() > 4096 {
                return Err("Exceeded the action limit".into());
            }
            let v = game.view(game.actor());
            let seat = usize::from(v.actor != challenger);
            let now = Instant::now();
            let i = decide_level(&v, levels[seat]).ok_or("No choice before terminal state")?;
            times[seat].push(now.elapsed().as_nanos() as u64);
            let a = *v.actions.get(i).ok_or("Choice not in the public list")?;
            result.hash = mix(result.hash
                ^ (i as u64).wrapping_mul(0x9e3779b97f4a7c15)
                ^ (v.actions.len() as u64));
            game.play(a)?;
        }
        result.turns += u64::from(game.turn());
        result.steps += game.revision();
        result.scores[challenger] = if game.winner() < 0 {
            1
        } else if game.winner() == challenger as i32 {
            2
        } else {
            0
        };
        result.hash = mix(result.hash ^ (game.winner() + 1) as u64);
    }
    Ok(result)
}

fn main() -> Result<(), String> {
    let args: Vec<_> = env::args().skip(1).collect();
    let arg = |i: usize, default: u64| {
        args.get(i).map_or(Ok(default), |n| {
            n.parse::<u64>()
                .map_err(|_| format!("Invalid argument {n}"))
        })
    };
    let left = arg(0, 2)?;
    let right = arg(1, 1)?;
    let rounds = arg(2, 1)?;
    let offset = arg(3, 70101)?;
    let workers = arg(4, 3)? as usize;
    if left > 3
        || right > 3
        || !(1..=128).contains(&workers)
        || rounds == 0
        || rounds > 1024
        || offset.checked_add(rounds).is_none()
    {
        return Err("Expected levels 0..3, 1..1024 rounds, seed offset and 1..128 workers".into());
    }
    let levels = [left as u8, right as u8];
    let decks = &catalog().decks;
    let mut schedules = Vec::new();
    for n in offset..offset + rounds {
        for a in 0..decks.len() {
            for b in a + 1..decks.len() {
                let seed =
                    mix(n.wrapping_mul(0x9e3779b97f4a7c15) ^ ((a as u64) << 16) ^ (b as u64));
                for first in 0..2 {
                    schedules.push(Match {
                        deck: [a, b],
                        seed,
                        first,
                    })
                }
            }
        }
    }
    let now = Instant::now();
    let results = thread::scope(|scope| {
        let handles = (0..workers)
            .map(|w| {
                let jobs = &schedules;
                scope.spawn(move || {
                    let mut output = Worker {
                        results: Vec::new(),
                        times: [Vec::new(), Vec::new()],
                    };
                    for j in (w..jobs.len()).step_by(workers) {
                        let m = jobs[j];
                        let pair = run_pair(m, levels, &mut output.times).map_err(|e| {
                            format!(
                                "Pair {} vs {}, seed {}, first {}: {e}",
                                m.deck[0], m.deck[1], m.seed, m.first
                            )
                        })?;
                        output.results.push((j, pair));
                    }
                    Ok(output)
                })
            })
            .collect::<Vec<_>>();
        handles
            .into_iter()
            .map(|h| h.join().map_err(|_| "Match worker stopped".to_owned())?)
            .collect::<Result<Vec<Worker>, String>>()
    })?;
    let elapsed = now.elapsed();
    let mut total = Record::default();
    let mut seats = [Record::default(); 2];
    let mut by_deck = vec![Record::default(); decks.len()];
    let mut by_ref = vec![Record::default(); decks.len()];
    let mut both = Record::default();
    let (mut steps, mut turns, mut hash) = (0usize, 0u64, 0u64);
    let mut times = [Vec::new(), Vec::new()];
    for worker in results {
        for (dest, src) in times.iter_mut().zip(worker.times) {
            dest.extend(src);
        }
        for (j, pair) in worker.results {
            let m = schedules[j];
            for (i, n) in pair.scores.into_iter().enumerate() {
                total.result(n);
                seats[usize::from(i != m.first)].result(n);
                by_deck[m.deck[i]].result(n);
                by_ref[m.deck[1 - i]].result(2 - n);
            }
            both.result(match pair.scores.iter().sum::<usize>() {
                0 | 1 => 0,
                2 => 1,
                _ => 2,
            });
            steps += pair.steps;
            turns += pair.turns;
            hash ^= mix(pair.hash ^ (j as u64));
        }
    }
    println!("levels {left} vs {right} rounds {rounds} offset {offset} workers {workers}, elapsed {:.3}s, steps {steps}, turns {turns}, fingerprint {hash:016x}",elapsed.as_secs_f64());
    total.report("All games");
    seats[0].report("First");
    seats[1].report("Second");
    both.report("Paired score");
    for (level, mut ns) in levels.into_iter().zip(times) {
        ns.sort_unstable();
        let nth = |pct: usize| ns[(ns.len() - 1) * pct / 100] as f64 / 1000.;
        println!(
            "Level {level}: {} choices, us mean {:.2} p50 {:.2} p95 {:.2} p99 {:.2} max {:.2}",
            ns.len(),
            ns.iter().sum::<u64>() as f64 / ns.len() as f64 / 1000.,
            nth(50),
            nth(95),
            nth(99),
            nth(100)
        );
    }
    for ((deck, stats), other) in decks.iter().zip(by_deck).zip(by_ref) {
        println!(
            "{:19} {:>6} W {:>5} D {:>5} L {:>6}  {:>6.2}% vs {:>6.2}%, {:+.2} pp",
            deck.id,
            stats.count(),
            stats.wins,
            stats.draws,
            stats.losses,
            stats.score(),
            other.score(),
            stats.score() - other.score()
        );
    }
    Ok(())
}
