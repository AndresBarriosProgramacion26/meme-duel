//! Development tools. Run from the repository root. The game itself loads the Rust DLL.
use meme_duel_core::*;
use std::collections::{BTreeMap, BTreeSet};
use std::fs::{self, File};
use std::io::{BufWriter, Write};
use std::path::Path;
type Result<T> = std::result::Result<T, Box<dyn std::error::Error>>;

fn main() -> Result<()> {
    let args: Vec<_> = std::env::args().collect();
    let dir = args.get(2).map_or("arena/out/lab", String::as_str);
    let path = Path::new(dir);
    match args.get(1).map(String::as_str) {
        Some("balance") => balance(
            path,
            args.get(3).map(|s| s.parse()).transpose()?.unwrap_or(2),
            args.get(4)
                .map(|s| s.parse())
                .transpose()?
                .unwrap_or(20261215),
        ),
        Some("art") => art::export(path),
        Some("framing-input") => art::framing_input(dir),
        Some("catalog") => {
            fs::create_dir_all(path)?;
            fs::write(path.join("library.json"), serde_json::to_vec(catalog())?)?;
            Ok(())
        }
        _ => {
            println!(
                "meme-lab balance <folder> [seeds] [base-seed] | art <folder> | framing-input <code> | catalog <folder>"
            );
            Ok(())
        }
    }
}
mod art;

#[derive(Clone, Default)]
struct Stats {
    games: usize,
    wins: usize,
    ties: usize,
    starts: usize,
    first_wins: usize,
    turns: usize,
    extras: usize,
    rituals: usize,
    no_start: usize,
    moves: usize,
    offers: usize,
    main: usize,
    normal: usize,
    special: usize,
    replies: usize,
    bonus: usize,
    arch: usize,
}
fn balance(path: &Path, seeds: u64, base_seed: u64) -> Result<()> {
    if !(1..=1000).contains(&seeds) {
        return Err("seeds must be 1..1000".into());
    }
    let c = catalog();
    const SEED_STEP: u64 = 104729;
    let last = c.decks.len().saturating_sub(1) as u64;
    let max_offset = (seeds - 1) * SEED_STEP + last.saturating_sub(1) * 1009 + last * 41;
    if base_seed.checked_add(max_offset).is_none() {
        return Err("base-seed too high for this many games".into());
    }
    fs::create_dir_all(path)?;
    let mut results = BufWriter::new(File::create(path.join("games.csv"))?);
    writeln!(
        results,
        "home,away,seed,first,winner,turns,commands,reason,home_lp,away_lp"
    )?;
    let mut stats = vec![Stats::default(); c.decks.len()];
    let mut shown = vec![0usize; c.cards.len()];
    let mut used = vec![0usize; c.cards.len()];
    let mut play_count = BTreeMap::<String, usize>::new();
    let mut turn_lengths = vec![];
    let mut cap = 0;
    let mut starts = 0;
    let mut ties = 0;
    let mut max_chain = 0;
    let mut terminals = BTreeMap::<String, usize>::new();
    for (i, d) in c.decks.iter().enumerate() {
        for (j, e) in c.decks.iter().enumerate().skip(i + 1) {
            for rep in 0..seeds {
                // Same hands, swapped first player. Bot decisions depend only on visible information.
                let seed = base_seed + rep * SEED_STEP + i as u64 * 1009 + j as u64 * 41;
                for first in 0..2 {
                    let mut g = Game::preset(&d.id, &e.id, seed, first)?;
                    let mut played = [false; 2];
                    let mut extra = [false; 2];
                    let mut can_extra = [false; 2];
                    let mut ritual = [false; 2];
                    let mut seen = BTreeSet::new();
                    while !g.over() {
                        let s = g.actor();
                        let v = g.view(s);
                        if v.rev > 1800 {
                            return Err(format!("loop {} {} seed {seed}", d.id, e.id).into());
                        }
                        let mut options = BTreeSet::new();
                        for a in &v.actions {
                            let id = v.source(*a);
                            if id >= 0 {
                                options.insert(id);
                            }
                            let via = v.via_id(*a);
                            if via >= 0 {
                                options.insert(via);
                            }
                            if matches!(a.verb, Verb::Fuse | Verb::Merge) {
                                can_extra[s] = true
                            }
                        }
                        for id in options {
                            if seen.insert((v.turn, s, id)) {
                                shown[id as usize] += 1
                            }
                        }
                        let index = decide(&v).ok_or("missing choice")?;
                        let a = v.actions[index];
                        let id = v.source(a);
                        let idx = [i, j][s];
                        let r = &mut stats[idx];
                        r.moves += 1;
                        max_chain = max_chain.max(v.chain.len());
                        if !matches!(
                            a.verb,
                            Verb::Turn | Verb::Attack | Verb::Discard | Verb::Detach | Verb::Set
                        ) && id >= 0
                        {
                            used[id as usize] += 1
                        }
                        let via = v.via_id(a);
                        if via >= 0 {
                            used[via as usize] += 1
                        }
                        *play_count.entry(format!("{:?}", a.verb)).or_default() += 1;
                        match a.verb {
                            Verb::Summon => r.normal += 1,
                            Verb::Special | Verb::Pendulum => r.special += 1,
                            Verb::Trigger | Verb::Hand => r.replies += 1,
                            Verb::Open | Verb::Cast | Verb::Ritual | Verb::Merge => r.main += 1,
                            _ => {}
                        }
                        g.play(a)?;
                        for event in g.events() {
                            if event.side > 1 {
                                continue;
                            }
                            if event.kind == "extra" {
                                extra[event.side] = true
                            }
                            if event.kind == "extra"
                                || event.kind == "summon"
                                || event.kind == "setunit"
                            {
                                if g.turn() <= 2 {
                                    played[event.side] = true
                                }
                                if event.id >= 0 {
                                    let c = card(event.id as usize);
                                    if c.style == "ritual" {
                                        ritual[event.side] = true
                                    }
                                    if c.extra {
                                        *play_count.entry(c.style.clone()).or_default() += 1;
                                    }
                                }
                            }
                            if event.kind == "roll" {
                                stats[[i, j][event.side]].bonus += 1
                            }
                        }
                    }
                    let v = g.view(0);
                    writeln!(
                        results,
                        "{},{},{seed},{first},{},{},{},{},{},{}",
                        d.id, e.id, v.winner, v.turn, v.rev, v.reason, v.sides[0].lp, v.sides[1].lp
                    )?;
                    if v.winner == first as i32 {
                        starts += 1
                    }
                    if v.winner < 0 {
                        ties += 1
                    }
                    if v.turn == MAX_TURNS {
                        cap += 1
                    }
                    *terminals.entry(v.reason.clone()).or_default() += 1;
                    turn_lengths.push(v.turn);
                    for (s, k) in [(0, i), (1, j)] {
                        let r = &mut stats[k];
                        let win = v.winner == s as i32;
                        r.games += 1;
                        r.wins += win as usize;
                        r.ties += (v.winner < 0) as usize;
                        r.starts += (s == first) as usize;
                        r.first_wins += (s == first && win) as usize;
                        r.turns += v.turn as usize;
                        r.no_start += (!played[s]) as usize;
                        r.extras += extra[s] as usize;
                        r.offers += can_extra[s] as usize;
                        r.rituals += ritual[s] as usize;
                        r.arch += (win && v.reason.contains("Phong Ấn")) as usize;
                    }
                }
            }
        }
    }
    let mut file = BufWriter::new(File::create(path.join("decks.csv"))?);
    writeln!(file,"deck,games,wins,draws,win_pct,win_first_pct,win_second_pct,avg_turns,no_open_unit_pct,extra_possible_pct,extra_summoned_pct,ritual_pct,replies_per_duel,special_per_duel,spells_per_duel,seal_wins")?;
    let pct = |n: usize, t: usize| 100. * n as f64 / t.max(1) as f64;
    for (d, r) in c.decks.iter().zip(stats) {
        let n = r.games;
        let x = n as f64;
        writeln!(
            file,
            "{},{n},{},{},{:.2},{:.2},{:.2},{:.2},{:.2},{:.2},{:.2},{:.2},{:.2},{:.2},{:.2},{}",
            d.id,
            r.wins,
            r.ties,
            pct(r.wins, n),
            pct(r.first_wins, r.starts),
            pct(r.wins - r.first_wins, n - r.starts),
            r.turns as f64 / x,
            pct(r.no_start, n),
            pct(r.offers, n),
            pct(r.extras, n),
            pct(r.rituals, n),
            r.replies as f64 / x,
            r.special as f64 / x,
            r.main as f64 / x,
            r.arch
        )?;
    }
    let mut usage = BufWriter::new(File::create(path.join("cards.csv"))?);
    writeln!(usage, "code,id,family,presets,offered_turns,played")?;
    for (idx, x) in c.cards.iter().enumerate() {
        let count = c
            .decks
            .iter()
            .filter(|d| d.main.contains(&x.id) || d.extra.contains(&x.id))
            .count();
        writeln!(
            usage,
            "{},{},{},{},{},{}",
            x.code, x.id, x.family, count, shown[idx], used[idx]
        )?;
    }
    turn_lengths.sort_unstable();
    let n = turn_lengths.len();
    let summary = serde_json::json!({"games":n,"first_wins":starts,"first_pct":pct(starts,n),"draws":ties,
        "turns_p50":turn_lengths[n/2],"turns_p95":turn_lengths[n*95/100],"max_chain":max_chain,
        "turn_limit":cap,"ends":terminals,"actions":play_count,"seeds_per_pair":seeds,
        "base_seed":base_seed,"seed_step":SEED_STEP,
        "distinct_played":used.iter().filter(|u|**u>0).count(),"distinct_offered":shown.iter().filter(|u|**u>0).count()});
    fs::write(
        path.join("summary.json"),
        serde_json::to_vec_pretty(&summary)?,
    )?;
    println!("{summary}");
    Ok(())
}
