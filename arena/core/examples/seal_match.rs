//! Stock Phong Ấn before and after one Tuner substitution. No file I/O.
//! Arguments: rounds, seed offset, common bot level, Phong Ấn seat, workers.
//! Optional sixth argument --novice-summon or --novice-set compares two decisions
//! at level 3 with N15 in both decks. These experiments never modify the live bot.
use meme_duel_core::{
    card, catalog, decide_level, Action, Deck, Game, Seat, Skill, Verb, View, RULESET,
};
use std::{env, thread};

const ARCHIVE: &str = "Đủ 6 mảnh Phong Ấn";

#[derive(Clone, Copy)]
struct Schedule {
    rounds: usize,
    offset: u64,
    level: u8,
    seat: Seat,
    experiment: Option<Verb>,
}

fn seal(id: i32) -> bool {
    id >= 0 && card(id as usize).skill == Skill::Archive
}

// Only the acting side's public view is available. When an enemy seal is visible,
// try one different preparation before going into battle, if it is legal.
fn choose(v: &View, level: u8, experiment: Option<Verb>) -> Result<Action, String> {
    let normal = v.actions[decide_level(v, level).ok_or("No legal move")?];
    let Some(verb) = experiment else {
        return Ok(normal);
    };
    if normal.verb != Verb::Battle
        || !v.sides[1 - v.actor]
            .units
            .iter()
            .any(|u| !u.hidden && seal(u.id))
    {
        return Ok(normal);
    }
    let alternative = v.actions.iter().find(|&&a| {
        if a.verb != verb {
            return false;
        }
        let c = card(v.source(a) as usize);
        match verb {
            Verb::Summon => !a.guard && a.material == 0 && c.atk >= 1300,
            Verb::Set => matches!(
                c.skill,
                Skill::Deny | Skill::Silence | Skill::Counter | Skill::Nope | Skill::Shrink
            ),
            _ => false,
        }
    });
    Ok(alternative.copied().unwrap_or(normal))
}

#[derive(Default)]
struct Counts {
    won: [usize; 2], // Phong Ấn first, then second
    draws: usize,
    seals: usize,
    first_turn: usize,
    lost_at_five: usize,
    exiled_own_piece: usize,
    lost_after_exiling: usize,
    discarded_piece: usize,
}

impl Counts {
    fn wins(&self) -> usize {
        self.won.iter().sum()
    }

    fn record(&mut self, mut game: Game, schedule: Schedule) -> Result<(), String> {
        let Schedule { seat, level, .. } = schedule;
        let second = usize::from(game.active() != seat);
        let mut peak = 0;
        let mut banished = false;
        let mut discarded = false;
        loop {
            // Read the measured side separately. The bot receives only its own view.
            let view = game.view(seat);
            let p = &view.sides[seat];
            if view.chain.is_empty() {
                // The deck validator enforces the one-copy limit on every piece.
                let held = p.hand.iter().filter(|&&id| seal(id)).count();
                let board = p.units.iter().filter(|u| !u.hidden && seal(u.id)).count();
                peak = peak.max(held + board);
            }
            if game.over() {
                let won = view.winner == seat as i32;
                let complete = won && view.reason == ARCHIVE;
                self.won[second] += usize::from(won);
                self.draws += usize::from(view.winner == -1);
                self.seals += usize::from(complete);
                self.first_turn += usize::from(complete && view.turn == 1);
                self.lost_at_five += usize::from(view.winner == (1 - seat) as i32 && peak == 5);
                self.exiled_own_piece += usize::from(banished);
                self.lost_after_exiling +=
                    usize::from(banished && view.winner == (1 - seat) as i32);
                self.discarded_piece += usize::from(discarded);
                return Ok(());
            }
            if view.rev > 4096 {
                return Err("Action limit exceeded".into());
            }
            let actor = if view.actor == seat {
                &view
            } else {
                &game.view(view.actor)
            };
            let action = choose(actor, level, schedule.experiment)?;
            if view.actor == seat {
                discarded |= action.verb == Verb::Discard && seal(view.source(action));
                banished |= action.verb == Verb::Special
                    && action.a >= 0
                    && seal(p.grave[action.a as usize]);
            }
            game.play(action)?;
        }
    }
}

// A sample is the paired change for one shuffle, averaged across both starting orders.
#[derive(Default)]
struct Change {
    sum: i64,
    squares: i64,
}
impl Change {
    fn record(&mut self, before: usize, after: usize) {
        let delta = after as i64 - before as i64;
        self.sum += delta;
        self.squares += delta * delta;
    }
    fn report(&self, metric: &str, n: usize) {
        let n = n as f64;
        let mean = self.sum as f64 / n;
        let variance = (self.squares as f64 - n * mean * mean).max(0.) / (n - 1.);
        let radius = 1.96 * (variance / n).sqrt();
        println!(
            "{metric} delta {:+.3} pp, approximate 95% CI [{:+.3}, {:+.3}]",
            mean * 50.,
            (mean - radius) * 50.,
            (mean + radius) * 50.
        );
    }
}

struct Block {
    opponent: usize,
    results: [Counts; 2],
    wins: Change,
    seals: Change,
}
fn compare(schedule: Schedule, i: usize, decks: &[Deck; 2]) -> Result<Block, String> {
    let opponents = &catalog().decks;
    let mut block = Block {
        opponent: i,
        results: [Counts::default(), Counts::default()],
        wins: Change::default(),
        seals: Change::default(),
    };
    for round in 0..schedule.rounds {
        let seed = schedule.offset + round as u64 * 104729 + i as u64 * 1009 + 34 * 41;
        let snapshot = block.results.each_ref().map(|r| (r.wins(), r.seals));
        for (idx, (deck, data)) in decks.iter().zip(&mut block.results).enumerate() {
            let mut arm = schedule;
            if idx == 0 {
                arm.experiment = None;
            }
            for first in 0..=1 {
                let mut pair = [opponents[i].clone(), deck.clone()];
                if schedule.seat == 0 {
                    pair.swap(0, 1);
                }
                let game = Game::start(pair, seed, first)?;
                data.record(game, arm)
                    .map_err(|e| format!("{} seed {seed}, first {first}: {e}", opponents[i].id))?;
            }
        }
        let [a, b] = &block.results;
        block
            .wins
            .record(a.wins() - snapshot[0].0, b.wins() - snapshot[1].0);
        block
            .seals
            .record(a.seals - snapshot[0].1, b.seals - snapshot[1].1);
    }
    Ok(block)
}

fn main() -> Result<(), String> {
    let mut args = env::args().skip(1);
    let mut read = |default| {
        args.next().map_or(Ok(default), |s| {
            s.parse::<u64>()
                .map_err(|_| format!("Invalid argument {s}"))
        })
    };
    let rounds = read(512)?;
    let offset = read(215184787)?;
    let level = read(1)?;
    let seat = read(1)?;
    let workers = read(3)?;
    let (experiment, labels) = match args.next().as_deref() {
        Some("--novice-summon") if level == 3 => (Some(Verb::Summon), ["default", "summon"]),
        Some("--novice-set") if level == 3 => (Some(Verb::Set), ["default", "set"]),
        None => (None, ["TG-03", "N15"]),
        _ => return Err("Optional --novice-summon or --novice-set requires level 3".into()),
    };
    if args.next().is_some()
        || !(1..=4096).contains(&rounds)
        || offset.checked_add(rounds * 104729).is_none()
        || level > 3
        || seat > 1
        || !(1..=3).contains(&workers)
    {
        return Err(
            "Expected rounds 1..4096, seed offset, level 0..3, seat 0..1, workers 1..3".into(),
        );
    }
    let workers = workers as usize;
    let schedule = Schedule {
        rounds: rounds as usize,
        offset,
        level: level as u8,
        seat: seat as usize,
        experiment,
    };
    let c = catalog();
    let current = c.preset("phong-an").ok_or("Missing deck")?;
    if c.decks.len() != 35
        || c.decks.last() != Some(current)
        || current.main[37] != "xiu-ngang"
        || RULESET != 2
    {
        return Err("Expected the v2.1 deck list under rules v2".into());
    }
    let mut previous = current.clone();
    if experiment.is_none() {
        previous.main[37] = "cham-zn".into();
    }
    c.validate(&previous)?;
    let decks = [previous, current.clone()];
    let mut blocks = thread::scope(|scope| {
        let handles = (0..workers)
            .map(|w| {
                let decks = &decks;
                scope.spawn(move || {
                    (w..34)
                        .step_by(workers)
                        .map(|i| compare(schedule, i, decks))
                        .collect::<Result<Vec<_>, _>>()
                })
            })
            .collect::<Vec<_>>();
        let mut blocks = Vec::new();
        for h in handles {
            blocks.extend(h.join().map_err(|_| "Worker stopped")??);
        }
        Ok::<_, String>(blocks)
    })?;
    blocks.sort_by_key(|b| b.opponent);
    let pairs = 34 * schedule.rounds;
    println!(
        "rounds {rounds} offset {offset} level {level} seat {seat}, {} games per variant",
        2 * pairs
    );
    let [a, b] = labels;
    println!("opponent,{a} wins,{b} wins,{a} seal wins,{b} seal wins");
    let (mut wins, mut seals) = (Change::default(), Change::default());
    for block in &blocks {
        let [a, b] = &block.results;
        println!(
            "{},{},{},{},{}",
            c.decks[block.opponent].id,
            a.wins(),
            b.wins(),
            a.seals,
            b.seals
        );
        wins.sum += block.wins.sum;
        wins.squares += block.wins.squares;
        seals.sum += block.seals.sum;
        seals.squares += block.seals.squares;
    }
    for (i, key) in labels.iter().enumerate() {
        let sum = |f: fn(&Counts) -> usize| blocks.iter().map(|b| f(&b.results[i])).sum::<usize>();
        println!(
            "{key}: wins {} (first {}, second {}), draws {}, seal wins {} (turn 1 {}), \
             peak-five losses {}, self-exile {} (losses {}), discarded seal {}",
            sum(Counts::wins),
            sum(|r| r.won[0]),
            sum(|r| r.won[1]),
            sum(|r| r.draws),
            sum(|r| r.seals),
            sum(|r| r.first_turn),
            sum(|r| r.lost_at_five),
            sum(|r| r.exiled_own_piece),
            sum(|r| r.lost_after_exiling),
            sum(|r| r.discarded_piece)
        );
    }
    wins.report("wins", pairs);
    seals.report("seal wins", pairs);
    Ok(())
}
