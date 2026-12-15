//! One short, reproducible seat-zero demonstration per playable card in the Rust album.
//! cargo run --release --locked -p meme-duel-core --example album_lines -- [--check] [--output FILE]
//! Generate with stock decks only. --check replays the file without running a search or writing.
//! Hidden opponent cards and the unopened extra deck never appear on the board. The featured
//! card may have pending art. For the two Toang rituals the mandatory spell may instead
//! be pending, only if it is actually consumed by the featured summon.
use meme_duel_core::{
    card, catalog, decide_level, Action, Game, Id, Kind, Route, Skill, Verb, View, RULESET,
};
use serde::{Deserialize, Serialize};
use std::{collections::BTreeMap, env, fs, path::PathBuf};

type Result<T> = std::result::Result<T, String>;
const MAX_SCENE: usize = 4;
const CURATED_SEEDS: u64 = 4096;
const SCORING_SEEDS: u64 = 180;
const COVERAGE_SEEDS: u64 = 1024;

#[derive(Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
struct Album {
    version: u32,
    lines: Vec<Line>,
}

#[derive(Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
struct Line {
    code: String,
    home: String,
    away: String,
    seed: u32,
    first: usize,
    step: usize,
    moves: Vec<Action>,
}

fn data_file(name: &str) -> PathBuf {
    PathBuf::from(env!("CARGO_MANIFEST_DIR"))
        .join("../data")
        .join(name)
}

fn art_flags(file: &str, pending: bool) -> Result<Vec<bool>> {
    let raw = fs::read(data_file(file)).map_err(|e| format!("{file}: {e}"))?;
    let index: BTreeMap<String, serde_json::Value> =
        serde_json::from_slice(&raw).map_err(|e| e.to_string())?;
    let mut result = vec![false; catalog().cards.len()];
    for (key, value) in index {
        let id = catalog()
            .code(&key)
            .ok_or_else(|| format!("{file}: unknown code {key}"))?;
        result[id] = !pending || value["mode"] == "pending";
    }
    Ok(result)
}

// Retain a single pending ID for the entire recording. Two IDs can never be admissible.
// Include known face-down cards, costs, chains, and even the buried graveyard entries.
#[derive(Default, Clone, Copy)]
struct Exposure(Option<Id>);
impl Exposure {
    fn observe(&mut self, v: &View, pending: &[bool]) -> bool {
        let mut visit = |id: i32| {
            if id < 0 || !pending[id as usize] {
                return true;
            }
            *self.0.get_or_insert(id as usize) == id as usize
        };
        for p in &v.sides {
            if !visit(p.ground)
                || !p
                    .hand
                    .iter()
                    .chain(&p.grave)
                    .chain(&p.out)
                    .chain(&p.high)
                    .all(|&id| visit(id))
                || !p.supports.iter().all(|t| visit(t.id))
                || !p
                    .units
                    .iter()
                    .all(|u| visit(u.id) && u.overlay.iter().all(|&id| visit(id)))
            {
                return false;
            }
        }
        v.chain.iter().all(|link| visit(link.id))
            && v.cues
                .iter()
                .all(|cue| visit(cue.id) && cue.paid.iter().all(|cost| visit(cost.id)))
    }
    fn allows(self, id: Id) -> bool {
        self.0.is_none_or(|seen| {
            seen == id
                || card(seen).code == "TG-13" && matches!(card(id).code.as_str(), "TG-11" | "TG-12")
        })
    }
    fn matches_action(self, id: Id, before: &View, a: Action) -> bool {
        self.allows(id)
            && self.0.is_none_or(|seen| {
                seen == id || (a.verb == Verb::Ritual && before.via_id(a) == seen as i32)
            })
    }
}

fn entry(a: Action) -> bool {
    matches!(
        a.verb,
        Verb::Summon | Verb::Special | Verb::Ritual | Verb::Fuse | Verb::Merge | Verb::Pendulum
    ) && !a.guard
}

// Match Studio/Choreography.cs. The four low-level reaction prints can be
// previewed on an ordinary entry. Prefer the Pendulum entrance for DD9 and DD23.
fn portrait_entry(id: Id, a: Action) -> bool {
    let c = card(id);
    c.is_monster()
        && entry(a)
        && (matches!(c.code.as_str(), "MM-01" | "MM-05" | "Q15" | "Q16")
            || c.level >= 7
            || matches!(a.verb, Verb::Pendulum | Verb::Merge | Verb::Ritual)
            || a.verb == Verb::Fuse
                && matches!(c.style.as_str(), "fusion" | "synchro" | "xyz" | "link"))
}

fn illustrates(before: &View, a: Action, id: Id) -> bool {
    if before.actor != 0 || !before.actions.contains(&a) {
        return false;
    }
    let source = before.source(a);
    match card(id).kind {
        Kind::Monster => entry(a) && source == id as i32,
        Kind::Spell if matches!(a.verb, Verb::Merge | Verb::Ritual) => {
            before.via_id(a) == id as i32
        }
        Kind::Spell | Kind::Trap => {
            matches!(a.verb, Verb::Cast | Verb::Open | Verb::Trigger | Verb::Hand)
                && source == id as i32
        }
    }
}

// Studio/Choreography.cs uses strict >, so the first event wins a tie. Reject a mere
// companion, a face-down set, a cancelled host, or a replacement in the destination.
fn landed(v: &View, a: Action, id: Id) -> bool {
    let primary = v
        .cues
        .iter()
        .find(|e| e.kind == "extra")
        .or_else(|| v.cues.iter().find(|e| e.kind == "summon"));
    primary.is_some_and(|e| {
        e.side == 0
            && e.id == id as i32
            && e.entry == Some(a.verb)
            && e.slot == a.to
            && e.kind == if card(id).extra { "extra" } else { "summon" }
            && v.sides[0]
                .units
                .get(e.slot as usize)
                .is_some_and(|u| u.id == e.id && !u.hidden)
    })
}

// Always resolve the selected activation, even when the opponent can respond. Pass is
// a legal choice in that window. No later action may substitute another copy or effect.
fn scene(
    g: &mut Game,
    a: Action,
    id: Id,
    mut seen: Exposure,
    pending: &[bool],
) -> Result<Option<View>> {
    g.play(a)?;
    let activation = if matches!(a.verb, Verb::Trigger | Verb::Hand) {
        "trap"
    } else {
        "spell"
    };
    let mut activated = false;
    for _ in 0..MAX_SCENE {
        let view = g.view(0);
        if !seen.observe(&view, pending) || !seen.allows(id) {
            return Ok(None);
        }
        for e in view
            .cues
            .iter()
            .filter(|e| e.side == 0 && e.id == id as i32)
        {
            if e.kind == "cancel" {
                return Ok(None);
            }
            activated |= e.kind == activation;
        }
        if view.chain.is_empty() {
            let ok = if card(id).is_monster() {
                landed(&view, a, id)
            } else {
                activated
            };
            return Ok(ok.then_some(view));
        }
        let actor = g.actor();
        if actor != 1 {
            return Ok(None);
        }
        let reply = g.view(actor);
        let Some(&pass) = reply.actions.iter().find(|a| a.verb == Verb::Pass) else {
            return Ok(None);
        };
        g.play(pass)?;
    }
    Ok(None)
}

fn verify_line(line: &Line, id: Id, pending: &[bool]) -> Result<()> {
    if line.code != card(id).code
        || line.seed > i32::MAX as u32
        || line.step >= line.moves.len()
        || line.moves.len() - line.step > MAX_SCENE
        || line.moves.len() > meme_duel_core::Replay::MAX_MOVES
    {
        return Err("wrong card, seed or scene range".into());
    }
    let mut g = Game::preset(&line.home, &line.away, u64::from(line.seed), line.first)?;
    let mut seen = Exposure::default();
    for &a in &line.moves[..line.step] {
        if !seen.observe(&g.view(0), pending) || !seen.allows(id) {
            return Err("pending artwork in prelude".into());
        }
        g.play(a)?;
    }
    let before = g.view(0);
    let a = line.moves[line.step];
    if !seen.observe(&before, pending)
        || !illustrates(&before, a, id)
        || !seen.matches_action(id, &before, a)
    {
        return Err("wrong actor, source, entry or illustration".into());
    }
    let after = scene(&mut g, a, id, seen, pending)?
        .ok_or("missing main summon or successful activation")?;
    if g.tape().moves != line.moves || Game::replay(g.tape())?.view(0) != after {
        return Err("review tape differs from the legal scene".into());
    }
    Ok(())
}

fn verify(album: &Album, pending: &[bool]) -> Result<()> {
    let playable = catalog()
        .cards
        .iter()
        .enumerate()
        .filter_map(|(i, c)| (!c.held).then_some(i))
        .collect::<Vec<_>>();
    if album.version != RULESET || album.lines.len() != playable.len() {
        return Err("expected one example per card in current ruleset order".into());
    }
    let portraits = art_flags("portraits.json", false)?;
    let mut verbs = BTreeMap::new();
    let mut decks = BTreeMap::new();
    let mut lengths = vec![];
    let mut counts = [0; 3];
    let mut spans = [0; MAX_SCENE];
    for (id, l) in playable.into_iter().zip(&album.lines) {
        verify_line(l, id, pending).map_err(|e| format!("#{} {}: {e}", id + 1, card(id).code))?;
        if portraits[id] && !portrait_entry(id, l.moves[l.step]) {
            return Err(format!("{}: entry misses its animated portrait", l.code));
        }
        counts[match card(id).kind {
            Kind::Monster => 0,
            Kind::Spell => 1,
            Kind::Trap => 2,
        }] += 1;
        *verbs
            .entry(format!("{:?}", l.moves[l.step].verb))
            .or_insert(0) += 1;
        *decks.entry(&l.home).or_insert(0) += 1;
        lengths.push(l.moves.len());
        spans[l.moves.len() - l.step - 1] += 1;
    }
    lengths.sort_unstable();
    let n = lengths.len();
    let codes: Vec<_> = catalog()
        .cards
        .iter()
        .zip(pending)
        .filter(|(c, p)| !c.held && **p)
        .map(|(c, _)| c.code.as_str())
        .collect();
    println!("Rules v{RULESET}: {n} resolved demonstrations, {} monsters, {} spells, {} traps, {} home decks",
        counts[0],counts[1],counts[2],decks.len());
    println!("Featured actions: {verbs:?}. Visible moves [1..={MAX_SCENE}]: {spans:?}");
    println!(
        "Full tape moves: total {}, median {}, p95 {}, max {}. Animated portraits: {}",
        lengths.iter().sum::<usize>(),
        lengths[n / 2],
        lengths[n * 95 / 100],
        lengths[n - 1],
        portraits.iter().filter(|v| **v).count()
    );
    println!(
        "Pending art: {} playable prints. Only the featured print or its required Toang spell may be pending: {}",
        codes.len(),
        codes.join(" ")
    );
    Ok(())
}

// Rank only scenes already proven to resolve. Prefer a visible use of the printed
// ability, a distinctive route, the centre of the stage, and short lead-ins.
fn quality(before: &View, a: Action, end: &View, id: Id) -> i32 {
    let c = card(id);
    let (old, foe) = (&before.sides[0], &before.sides[1]);
    let (p, q) = (&end.sides[0], &end.sides[1]);
    let ally = |u: &meme_duel_core::Fighter| u.id >= 0 && !u.hidden && c.related(card(u.id as Id));
    let allies = p
        .units
        .iter()
        .enumerate()
        .filter(|(i, u)| (!c.is_monster() || *i != a.to as usize) && ally(u))
        .map(|(_, u)| u);
    let group = allies.clone().next().is_some();
    let visitor = allies.clone().any(|u| card(u.id as Id).family != c.family);
    let event = |kind: &str, side| end.cues.iter().any(|e| e.kind == kind && e.side == side);
    let support = |s: &meme_duel_core::SideView| s.supports.iter().any(|t| t.id >= 0);
    let reinforcement = end
        .cues
        .iter()
        .any(|e| e.kind == "summon" && e.side == 0 && e.entry.is_none());
    let draws = event("draw", 0);
    let useful = match c.skill {
        Skill::Chill => foe
            .units
            .iter()
            .zip(&q.units)
            .any(|(a, b)| b.frozen && !a.frozen),
        Skill::Drain | Skill::Pivot | Skill::Swerve => foe.units != q.units,
        Skill::Copy => foe.units.iter().any(|u| {
            u.id >= 0 && !u.hidden && u.atk > c.atk && p.units[a.to as usize].atk >= u.atk
        }),
        Skill::Comeback | Skill::Payback => old.lp < foe.lp,
        Skill::Heal | Skill::HealUp | Skill::Clap | Skill::DrainLife => event("heal", 0),
        Skill::Phoenix | Skill::Rescue | Skill::Swarm => reinforcement,
        Skill::Shell => old
            .units
            .iter()
            .zip(&p.units)
            .any(|(a, b)| !a.shield && b.shield),
        Skill::Cache | Skill::Backup => event("return", 0),
        Skill::Solo => p.units.iter().filter(|u| u.id >= 0 && !u.hidden).count() == 1,
        Skill::Rally | Skill::Squad => p
            .units
            .iter()
            .enumerate()
            .any(|(i, u)| i != a.to as usize && u.id >= 0 && !u.hidden),
        Skill::Pact | Skill::Hype => group,
        Skill::Ambush | Skill::Erase => event("break", 1),
        Skill::Clean | Skill::Pop => event("clean", 1),
        Skill::RevealAll | Skill::Reveal => q
            .supports
            .iter()
            .zip(&foe.supports)
            .any(|(b, a)| b.exposed && !a.exposed),
        Skill::Reflect => end
            .cues
            .iter()
            .any(|e| e.kind == "damage" && e.side == 1 && e.n == 1200),
        Skill::Team => old.units.iter().filter(|u| u.id >= 0 && !u.hidden).count() > 1,
        Skill::Mute | Skill::Quiet => foe.supports.iter().any(|t| t.hidden),
        _ => true,
    };
    let route = match c.route {
        Route::Hand => a.verb == Verb::Hand,
        Route::Chase | Route::Relay | Route::Returnee => a.verb == Verb::Special,
        Route::Pair => reinforcement && a.verb == Verb::Summon,
        Route::Kin | Route::Leader | Route::Crowd => group,
        Route::Cover | Route::Backbeat => support(p),
        Route::Cross => visitor,
        Route::CrossDraw => visitor && draws,
        Route::Sting => group && event("damage", 1),
        Route::Sip => group && event("heal", 0),
        Route::PassOn => group && event("return", 0),
        Route::Rival => q.occupied() > p.occupied(),
        _ => false,
    };
    let has_code = |code: &str| {
        end.cues
            .iter()
            .any(|e| e.id >= 0 && card(e.id as Id).code == code)
    };
    let paid = |code: &str| {
        end.cues
            .iter()
            .any(|e| e.paid.iter().any(|cost| card(cost.id as Id).code == code))
    };
    let signature = match c.code.as_str() {
        "MM-01" => has_code("MM-03"),
        "MM-E1" => paid("MM-01") && paid("MM-03"),
        "DD23" | "DD9" => a.verb == Verb::Pendulum,
        "TG-13" => has_code("TG-11"),
        "BR-15" => has_code("BR-E4"),
        "PK13" => has_code("PK5"),
        "PK14" => has_code("PK13"),
        "PN25" => has_code("Q6"),
        "X1" | "X2" | "X3" | "X4" | "X5" | "X6" => end.winner == 0,
        _ => false,
    };
    let center = entry(a) && (a.to == 2 || c.is_link() && a.to >= 5);
    let direct = c.kind == Kind::Spell && matches!(a.verb, Verb::Cast | Verb::Open);
    let one = end.rev == before.rev + 1;
    70 * i32::from(signature)
        + 35 * i32::from(useful)
        + 14 * i32::from(route)
        + 18 * i32::from(center)
        + 8 * i32::from(direct)
        + 19 * i32::from(one)
        - end.rev as i32
}

#[derive(Clone, Copy)]
enum Path {
    Bot(u8),
    // Keep extending the main board before spending its materials.
    Build,
    // Put a responder in the back row, then let the opponent make a play.
    Reply,
    // Establish an opposing target for spells and monster entry effects.
    Target,
    // A spell cost or a tribute can make healing and graveyard effects visible.
    Recover,
}

fn advance(v: &View, path: Path) -> Action {
    if let Path::Bot(level) = path {
        return v.actions[decide_level(v, level).expect("active bot")];
    }
    let priority = |a: Action| {
        if a.verb == Verb::Pass {
            return 5000;
        }
        if a.guard {
            return -100;
        }
        let id = v.source(a);
        let ability = || card(id as usize).skill;
        let home = v.actor == 0;
        let value = if matches!(path, Path::Reply) && home {
            match a.verb {
                Verb::Set
                    if v.rev == 0
                        && card(id as Id).kind == Kind::Trap
                        && card(id as Id).route != Route::Hand =>
                {
                    100
                }
                Verb::End => 90,
                _ => 0,
            }
        } else if matches!(path, Path::Target) && !home {
            match a.verb {
                Verb::Ritual | Verb::Merge
                    if v.sides[1].occupied() == 0 && card(id as Id).atk > 2600 =>
                {
                    145
                }
                Verb::Summon if v.sides[1].occupied() == 0 => {
                    110 + card(id as Id).atk / 100 + 8 * i32::from(ability() == Skill::Boast)
                }
                Verb::Set if !v.sides[1].supports.iter().any(|u| u.hidden) => 100,
                Verb::End => 90,
                _ => 0,
            }
        } else if matches!(path, Path::Recover) && home {
            match a.verb {
                Verb::Set if v.rev == 0 && card(id as Id).kind == Kind::Trap => 190,
                Verb::Cast if ability() == Skill::Filter => 180,
                Verb::Summon if ability() == Skill::Boast => 170,
                Verb::Summon
                    if card(id as Id).route == Route::Pair || ability() == Skill::Swarm =>
                {
                    165
                }
                Verb::Special | Verb::Summon if v.rev < 3 => 160,
                Verb::Cast if matches!(ability(), Skill::Revenge | Skill::Reload) => 150,
                Verb::Fuse | Verb::Merge | Verb::Ritual if v.sides[0].grave.is_empty() => 140,
                Verb::Detach if v.sides[0].grave.is_empty() => 135,
                Verb::End => 100,
                _ => 0,
            }
        } else if !home {
            match a.verb {
                Verb::Summon if ability() == Skill::Burn => 115,
                Verb::Summon | Verb::Special => 110,
                Verb::Cast | Verb::Ritual | Verb::Merge if v.rev < 4 => 100,
                Verb::Battle | Verb::Attack => 90,
                Verb::End | Verb::Encore => 80,
                _ => 0,
            }
        } else {
            match a.verb {
                Verb::Pendulum => 160,
                Verb::StopPendulum => 159,
                Verb::Scale
                    if v.sides[0]
                        .hand
                        .iter()
                        .any(|&k| k != id && card(k as Id).scale > 0)
                        || v.sides[0]
                            .supports
                            .iter()
                            .any(|t| t.id >= 0 && card(t.id as Id).scale > 0) =>
                {
                    155
                }
                Verb::Special => 150,
                Verb::Summon
                    if card(id as Id).route == Route::Pair
                        || matches!(ability(), Skill::Swarm | Skill::Signal) =>
                {
                    145
                }
                Verb::Summon => 140,
                Verb::Cast
                    if matches!(
                        ability(),
                        Skill::Raise | Skill::Reload | Skill::Collect | Skill::Gather
                    ) =>
                {
                    130
                }
                Verb::Fuse
                    if matches!(ability(), Skill::Swarm | Skill::Phoenix | Skill::Signal) =>
                {
                    115
                }
                Verb::Fuse | Verb::Ritual | Verb::Merge => 110,
                Verb::Cast => 100,
                Verb::End => 90,
                _ => 0,
            }
        };
        let dest = if home && entry(a) {
            if v.sides[0].units[1].empty() {
                1
            } else {
                3
            }
        } else {
            2
        };
        value * 10 - (a.to - dest).abs()
    };
    *v.actions
        .iter()
        .rev()
        .max_by_key(|&&a| priority(a))
        .expect("live position")
}

struct Shelf {
    pending: Vec<bool>,
    portraits: Vec<bool>,
    best: Vec<Option<(i32, Line)>>,
}
impl Shelf {
    fn inspect(&mut self, g: &Game, v: &View, seen: Exposure) -> Result<()> {
        // Equivalent destinations are common. Try one central legal action per source,
        // including the enabling spell of a Ritual or Fusion as a separate candidate.
        let mut choices: Vec<(Id, Action)> = Vec::new();
        for &a in &v.actions {
            if !entry(a) && !matches!(a.verb, Verb::Cast | Verb::Open | Verb::Trigger | Verb::Hand)
            {
                continue;
            }
            for index in [v.source(a), v.via_id(a)] {
                if index < 0 || !seen.allows(index as Id) {
                    continue;
                }
                let id = index as Id;
                if !seen.matches_action(id, v, a) || self.portraits[id] && !portrait_entry(id, a) {
                    continue;
                }
                let pref = |b: Action| {
                    let alt = match b.verb {
                        Verb::Pendulum => 2,
                        Verb::Special => 1,
                        _ => 0,
                    };
                    let signature = matches!(
                        (
                            card(id).code.as_str(),
                            card(v.source(b) as Id).code.as_str()
                        ),
                        ("BR-15", "BR-E4") | ("PK13", "PK5") | ("TG-13", "TG-11")
                    );
                    20 * i32::from(signature) + 10 * alt - (b.to - 2).abs()
                };
                match choices.iter_mut().find(|(key, _)| *key == id) {
                    None => choices.push((id, a)),
                    Some((_, current)) if pref(a) > pref(*current) => *current = a,
                    _ => {}
                }
            }
        }
        for (id, a) in choices {
            if self.best[id]
                .as_ref()
                .is_some_and(|(_, line)| line.step + 12 < v.rev)
            {
                continue;
            }
            let mut trial = g.clone();
            let Some(end) = scene(&mut trial, a, id, seen, &self.pending)? else {
                continue;
            };
            let score = quality(v, a, &end, id);
            if self.best[id].as_ref().is_none_or(|(prev, _)| score > *prev) {
                let t = trial.tape();
                let line = Line {
                    code: card(id).code.clone(),
                    home: t.decks[0].id.clone(),
                    away: t.decks[1].id.clone(),
                    seed: t.seed as u32,
                    first: t.first,
                    step: v.rev,
                    moves: t.moves.clone(),
                };
                self.best[id] = Some((score, line));
            }
        }
        Ok(())
    }

    fn walk(&mut self, mut game: Game, path: Path, limit: usize) -> Result<()> {
        let mut seen = Exposure::default();
        while !game.over() && game.revision() < limit {
            let view = game.view(0);
            if !seen.observe(&view, &self.pending) {
                break;
            }
            let a = if view.actor == 0 {
                self.inspect(&game, &view, seen)?;
                advance(&view, path)
            } else {
                advance(&game.view(1), path)
            };
            game.play(a)?;
        }
        Ok(())
    }

    // Some recognizable exchanges are easiest to read against a specific card.
    // Both sides use stock decks. A mirrored preset is legal in the offline viewer.
    fn exchange(
        &mut self,
        home: &str,
        away: &str,
        first: usize,
        script: &[(Verb, &str)],
        focus: &str,
    ) -> Result<()> {
        let id = catalog().code(focus).ok_or("unknown featured card")?;
        'seed: for seed in 0..CURATED_SEEDS {
            let mut g = Game::preset(home, away, seed, first)?;
            let mut seen = Exposure::default();
            if !card(id).extra && !g.view(0).sides[0].hand.contains(&(id as i32)) {
                continue;
            }
            for &(verb, code) in script {
                if !seen.observe(&g.view(0), &self.pending) || !seen.allows(id) {
                    continue 'seed;
                }
                let v = g.view(g.actor());
                let Some(&a) = v.actions.iter().find(|&&a| {
                    if a.verb != verb || a.guard {
                        return false;
                    }
                    if code.is_empty() {
                        return true;
                    }
                    [v.source(a), v.via_id(a)]
                        .iter()
                        .any(|&i| i >= 0 && card(i as Id).code == code)
                }) else {
                    continue 'seed;
                };
                g.play(a)?;
            }
            let view = g.view(0);
            if !seen.observe(&view, &self.pending) || !seen.allows(id) || view.actor != 0 {
                continue;
            }
            if view.actions.iter().any(|&a| illustrates(&view, a, id)) {
                self.inspect(&g, &view, seen)?;
                if self.best[id]
                    .as_ref()
                    .is_some_and(|(_, line)| line.away == away && line.seed == seed as u32)
                {
                    break;
                }
            }
        }
        Ok(())
    }

    fn generate(mut self) -> Result<Album> {
        use Verb::*;
        self.exchange(
            "pokemon",
            "pokemon",
            0,
            &[(Set, "PK14"), (End, ""), (Ritual, "PK13")],
            "PK14",
        )?;
        self.exchange("lat-keo", "lat-keo", 1, &[(Set, "Q6"), (End, "")], "PN25")?;
        self.exchange(
            "lat-keo",
            "brainrot",
            0,
            &[
                (End, ""),
                (Summon, "BR-06"),
                (Battle, ""),
                (Attack, "BR-06"),
            ],
            "LK-02",
        )?;
        self.exchange("dau-do", "meo", 0, &[(Scale, "DD3"), (Scale, "DD4")], "DD9")?;
        // Give Copy a stronger target, and Clap some lost LP to recover.
        self.exchange(
            "lat-keo",
            "pokemon",
            1,
            &[(Ritual, "PK5"), (End, ""), (Special, "LK-09"), (Summon, "")],
            "LK-E3",
        )?;
        self.exchange(
            "trieu-dinh",
            "dau-do",
            0,
            &[
                (Set, "PT31"),
                (End, ""),
                (Summon, "DD24"),
                (Pass, ""),
                (Battle, ""),
                (Attack, "DD24"),
            ],
            "PT31",
        )?;
        // The two Cats and the seal finish also used by the replay shelf. The
        // Pair opening is beyond the general search budget for this set of prints.
        self.walk(Game::preset("meo", "ai-hoi", 1488, 0)?, Path::Build, 4)?;
        self.walk(Game::preset("phong-an", "meo", 2266, 0)?, Path::Build, 4)?;
        let decks = &catalog().decks;
        for (i, home) in decks.iter().enumerate() {
            let ids = home
                .main
                .iter()
                .chain(&home.extra)
                .map(|x| catalog().id(x).expect("stock ID"))
                .collect::<Vec<_>>();
            // Once the scoring budget is spent, continue only for missing cards.
            for seed in 0..COVERAGE_SEEDS {
                let away = &decks[(i + 1 + seed as usize % (decks.len() - 1)) % decks.len()];
                let start = |first| Game::preset(&home.id, &away.id, seed, first);
                if seed < SCORING_SEEDS {
                    let g = start(0)?;
                    self.walk(g.clone(), Path::Build, 8)?;
                    self.walk(g.clone(), Path::Recover, 10)?;
                    self.walk(g, Path::Reply, 8)?;
                    self.walk(start(1)?, Path::Target, 9)?;
                } else if ids.iter().all(|&id| self.best[id].is_some()) {
                    break;
                }
                let level = if seed % 3 == 0 { 2 } else { 1 };
                self.walk(
                    start(seed as usize % 2)?,
                    Path::Bot(level),
                    if seed < SCORING_SEEDS { 14 } else { 36 },
                )?;
            }
            let absent = ids
                .iter()
                .filter(|&&id| self.best[id].is_none())
                .map(|&id| card(id).code.as_str())
                .collect::<Vec<_>>();
            if !absent.is_empty() {
                eprintln!("{} still missing: {absent:?}", home.id);
            }
        }
        let missing = self
            .best
            .iter()
            .enumerate()
            .filter(|(i, x)| x.is_none() && !card(*i).held)
            .map(|(i, _)| card(i).code.as_str())
            .collect::<Vec<_>>();
        if !missing.is_empty() {
            return Err(format!("{} unresolved cards: {missing:?}", missing.len()));
        }
        Ok(Album {
            version: RULESET,
            lines: self
                .best
                .into_iter()
                .flatten()
                .map(|(_, line)| line)
                .collect(),
        })
    }
}
fn main() -> Result<()> {
    let mut output = data_file("album-lines.json");
    let mut check = false;
    let mut args = env::args_os().skip(1);
    while let Some(opt) = args.next() {
        if opt == "--check" {
            check = true;
        } else if opt == "--output" {
            output = PathBuf::from(args.next().ok_or("--output expects a file")?);
        } else {
            return Err("usage: album_lines [--check] [--output FILE]".into());
        }
    }
    let pending = art_flags("illustrations.json", true)?;
    if check {
        let json = fs::read(&output).map_err(|e| format!("{}: {e}", output.display()))?;
        let album: Album = serde_json::from_slice(&json).map_err(|e| e.to_string())?;
        if serde_json::from_slice::<serde_json::Value>(&json).map_err(|e| e.to_string())?
            != serde_json::to_value(&album).map_err(|e| e.to_string())?
        {
            return Err("unexpected fields in serialized actions".into());
        }
        return verify(&album, &pending);
    }
    let shelf = Shelf {
        pending: pending.clone(),
        portraits: art_flags("portraits.json", false)?,
        best: (0..catalog().cards.len()).map(|_| None).collect(),
    };
    let album = shelf.generate()?;
    verify(&album, &pending)?;
    let mut bytes = format!("{{\"version\":{},\"lines\":[\n", album.version).into_bytes();
    for (i, line) in album.lines.iter().enumerate() {
        if i > 0 {
            bytes.extend_from_slice(b",\n");
        }
        serde_json::to_writer(&mut bytes, line).map_err(|e| e.to_string())?;
    }
    bytes.extend_from_slice(b"\n]}\n");
    if fs::read(&output).ok().as_deref() != Some(bytes.as_slice()) {
        fs::write(&output, bytes).map_err(|e| format!("{}: {e}", output.display()))?;
    }
    Ok(())
}

#[cfg(test)]
mod tests {
    use super::*;

    fn recorded(code: &str) -> (Id, Line) {
        let json = fs::read(data_file("album-lines.json")).unwrap();
        let mut album: Album = serde_json::from_slice(&json).unwrap();
        let id = catalog().code(code).unwrap();
        let index = album.lines.iter().position(|l| l.code == code).unwrap();
        let line = album.lines.swap_remove(index);
        assert_eq!(line.code, code);
        (id, line)
    }

    // Validate the checked-in example under the currently compiled presets.
    #[test]
    fn shelf_replays_in_catalog_order() {
        let raw = fs::read(data_file("album-lines.json")).unwrap();
        let a: Album = serde_json::from_slice(&raw).unwrap();
        verify(&a, &art_flags("illustrations.json", true).unwrap()).unwrap();
    }

    #[test]
    fn side_effect_cannot_stand_in_for_the_selected_monster() {
        let (_, mut line) = recorded("MM-01");
        let guest = catalog().code("MM-03").unwrap();
        let pending = art_flags("illustrations.json", true).unwrap();
        let mut g = Game::preset(&line.home, &line.away, u64::from(line.seed), line.first).unwrap();
        for &a in &line.moves {
            g.play(a).unwrap();
        }
        assert!(g
            .events()
            .iter()
            .any(|e| e.kind == "summon" && e.id == guest as i32));
        line.code = card(guest).code.clone();
        assert!(verify_line(&line, guest, &pending).is_err());
    }

    #[test]
    fn setting_a_trap_is_not_its_activation() {
        let (id, mut line) = recorded("PK14");
        let pending = art_flags("illustrations.json", true).unwrap();
        let first = line.moves.iter().position(|a| a.verb == Verb::Set).unwrap();
        line.step = first;
        line.moves.truncate(first + 1);
        assert!(verify_line(&line, id, &pending).is_err());
    }

    #[test]
    fn pendulum_cut_ins_require_the_right_entry() {
        for code in ["DD9", "DD23"] {
            let (id, line) = recorded(code);
            let mut a = line.moves[line.step];
            assert_eq!(a.verb, Verb::Pendulum);
            assert!(portrait_entry(id, a));
            a.verb = Verb::Special;
            assert!(!portrait_entry(id, a));
        }
    }

    #[test]
    fn toang_exception_requires_the_exact_spell_and_a_ritual() {
        let spell = catalog().code("TG-13").unwrap();
        let seen = Exposure(Some(spell));
        let mut flags = vec![false; catalog().cards.len()];
        flags[spell] = true;
        for code in ["TG-11", "TG-12"] {
            let (id, line) = recorded(code);
            verify_line(&line, id, &flags).unwrap();
            let mut g =
                Game::preset(&line.home, &line.away, u64::from(line.seed), line.first).unwrap();
            for &a in &line.moves[..line.step] {
                g.play(a).unwrap();
            }
            let v = g.view(0);
            let mut a = line.moves[line.step];
            assert!(seen.matches_action(id, &v, a));
            a.via = -1;
            assert!(!seen.matches_action(id, &v, a));
            assert!(!Exposure(catalog().code("PK13")).allows(id));
        }
        assert!(!seen.allows(catalog().code("PK5").unwrap()));
    }

    #[test]
    fn pending_art_exception_is_only_for_the_featured_card_in_an_ordinary_pair() {
        let (id, line) = recorded("MM-01");
        let mut flags = vec![false; catalog().cards.len()];
        flags[id] = true;
        verify_line(&line, id, &flags).unwrap();
        flags[catalog().code("MM-03").unwrap()] = true;
        assert!(verify_line(&line, id, &flags).is_err());
    }
}
