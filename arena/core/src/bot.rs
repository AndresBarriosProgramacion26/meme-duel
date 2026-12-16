//! Public-information opponent. It receives the exact same fog-of-war projection as a player.
use super::*;
impl SideView {
    pub fn occupied(&self) -> usize {
        self.units.iter().filter(|u| !u.empty()).count()
    }
    fn max_power(&self) -> i32 {
        self.units
            .iter()
            .filter(|u| !u.empty())
            .map(Fighter::strength)
            .max()
            .unwrap_or(0)
    }
    fn attacking(&self) -> usize {
        self.units
            .iter()
            .filter(|u| !u.empty() && !u.guard && !u.used && !u.frozen)
            .count()
    }
}
impl View {
    pub fn source(&self, a: Action) -> i32 {
        let p = &self.sides[self.actor];
        let k = a.from as usize;
        match a.verb {
            Verb::Attack | Verb::Turn | Verb::Flip | Verb::Detach => p.units[k].id,
            Verb::Open | Verb::Trigger => p.supports[k].id,
            Verb::Fuse | Verb::Merge => p.extra[k],
            Verb::Pendulum if a.reserve => p.high[k],
            Verb::End | Verb::Encore | Verb::Battle | Verb::StopPendulum | Verb::Pass => EMPTY,
            _ => p.hand[k],
        }
    }
    pub fn via_id(&self, a: Action) -> i32 {
        if a.via < 0 {
            return EMPTY;
        }
        let p = &self.sides[self.actor];
        let i = a.via as usize;
        if a.reserve {
            p.supports[i].id
        } else {
            p.hand[i]
        }
    }
}
fn costs_attack(a: Action, p: &SideView) -> bool {
    slots(a.material)
        .any(|i| i < SLOTS && !p.units[i].used && !p.units[i].guard && p.units[i].atk > 700)
}
fn keep(id: i32) -> i32 {
    if id < 0 {
        return 0;
    }
    let c = card(id as usize);
    if c.skill == Skill::Archive {
        return 19000;
    }
    if c.is_monster() {
        c.atk.max(c.def / 2) + if c.tributes() > 0 { 0 } else { 600 }
    } else if c.kind == Kind::Trap {
        1800
    } else {
        1350
    }
}
pub fn decide(v: &View) -> Option<usize> {
    decide_level(v, 1)
}
/// Levels 0 and 1 keep the campaign and original default. Level 2 is expert, level 3 novice.
pub fn decide_level(v: &View, difficulty: u8) -> Option<usize> {
    if v.actions.is_empty() {
        return None;
    }
    // Keep the two original scoring paths and tie order stable for campaign replays.
    if difficulty == 2 {
        if !v.chain.is_empty() {
            return react(v);
        }
        if v.phase == Phase::Battle {
            return Battle::choose(v);
        }
    }
    let tactics = (difficulty == 2).then(|| Tactics::new(v));
    let p = &v.sides[v.actor];
    let q = &v.sides[1 - v.actor];
    let enemies = q.occupied();
    let ours = p.occupied();
    let threat = q.max_power();
    let can_push = v.turn > 1 && v.phase == Phase::Main;
    let ready = p.attacking();
    let finish_now = can_push
        && enemies == 0
        && p.units
            .iter()
            .filter(|u| u.id >= 0 && !u.used && !u.guard && !u.frozen)
            .map(|u| u.atk)
            .sum::<i32>()
            >= q.lp;
    let seal_race = difficulty == 3 && q.units.iter().any(|u| !u.hidden && seal_piece(u.id));
    let mut top = i32::MIN;
    let mut chosen = 0;
    for (idx, &a) in v.actions.iter().enumerate() {
        let id = v.source(a);
        let k = a.from as usize;
        let j = a.to as usize;
        let src = || card(id as usize);
        let zone = if (0..=4).contains(&a.to) {
            3 - (a.to - 2).abs()
        } else {
            0
        };
        let mut score = match a.verb {
            Verb::End => 0,
            Verb::Battle => {
                if finish_now {
                    1300
                } else if ready > 0 {
                    35
                } else {
                    -10
                }
            }
            Verb::Encore => 25,
            Verb::StopPendulum => 15,
            Verb::Pass => 10,
            Verb::Discard => -keep(id),
            Verb::Turn => {
                let u = &p.units[k];
                if a.guard {
                    if u.atk < threat && u.def >= u.atk {
                        180
                    } else {
                        -10
                    }
                } else if !u.frozen && (u.atk >= threat || enemies == 0) && can_push {
                    190
                } else {
                    -10
                }
            }
            Verb::Flip => {
                if can_push && src().atk >= threat || src().role == "Mở đường" {
                    175
                } else {
                    -5
                }
            }
            Verb::Attack => {
                let atk = p.units[k].atk;
                if j >= SLOTS {
                    if atk >= q.lp {
                        1500
                    } else if atk > 0 {
                        500 + atk / 16
                    } else {
                        -50
                    }
                } else {
                    let t = &q.units[j];
                    let gap = atk - t.strength();
                    if t.id < 0 && atk >= 1100 {
                        202
                    } else if gap >= q.lp && !t.guard {
                        1500
                    } else if gap > 0 {
                        400 + t.strength() / 20 + (if t.guard { 0 } else { gap / 15 })
                    } else if gap == 0
                        && !t.guard
                        && atk > 0
                        && (ours >= enemies || p.units[k].shield)
                    {
                        170
                    } else if src().skill == Skill::Trade
                        && t.atk <= 1800
                        && gap < 0
                        && p.lp > -gap
                        && !t.guard
                    {
                        60
                    } else {
                        -100
                    }
                }
            }
            Verb::Trigger | Verb::Hand => {
                let c = src();
                let root = &v.chain[0];
                let sub = v.chain.len() > 1;
                let risk = if root.id >= 0 {
                    card(root.id as usize).atk
                } else {
                    0
                };
                let bad_hit = root.verb == Verb::Attack
                    && root.to >= 0
                    && q.units[root.from as usize].atk <= p.units[root.to as usize].strength();
                if !sub && bad_hit && c.skill != Skill::Reflect {
                    0
                } else if sub {
                    280
                } else {
                    match c.skill {
                        Skill::Reflect => 380 + risk / 20,
                        Skill::Ambush if risk <= 2100 => 440,
                        Skill::Kick | Skill::Snare | Skill::Troll => 330,
                        Skill::Rescue => 300,
                        Skill::Silence => {
                            if p.lp < 1600 && risk < 1300 {
                                5
                            } else {
                                105
                            }
                        }
                        Skill::Clap | Skill::Surprise => 175,
                        Skill::Shrink => 250,
                        Skill::Deny if risk < 1000 => 115,
                        _ => 270,
                    }
                }
            }
            Verb::Scale => {
                let other = &p.supports[MAIN - 1 - j];
                let other_scale = if !other.hidden && other.id >= 0 {
                    card(other.id as usize).scale
                } else {
                    0
                };
                let useful = other_scale > 0
                    && p.hand.iter().chain(&p.high).any(|&x| {
                        let c = card(x as usize);
                        c.is_main_unit()
                            && c.level > other_scale.min(src().scale)
                            && c.level < other_scale.max(src().scale)
                    });
                let pair = p
                    .hand
                    .iter()
                    .filter(|&&x| {
                        x != id
                            && card(x as usize).scale > 0
                            && (src().scale - card(x as usize).scale).abs() > 1
                    })
                    .count()
                    > 0;
                let can_normal = p
                    .hand
                    .iter()
                    .filter(|&&id| card(id as usize).is_main_unit() && card(id as usize).level <= 4)
                    .count();
                if useful {
                    440
                } else if pair && (ours > 0 || can_normal > 1) {
                    320
                } else {
                    -1
                }
            }
            Verb::Set => {
                let c = src();
                if c.kind == Kind::Trap {
                    if c.route == Route::Hand && ours == 0 {
                        -5
                    } else {
                        145 + zone
                    }
                } else if c.style == "quickplay"
                    && !can_push
                    && p.supports.iter().filter(|u| u.id == EMPTY).count() >= 2
                {
                    49
                } else {
                    -20
                }
            }
            Verb::Detach => {
                if can_push && !p.units[k].guard {
                    207
                } else {
                    -5
                }
            }
            Verb::Summon
            | Verb::Special
            | Verb::Fuse
            | Verb::Ritual
            | Verb::Merge
            | Verb::Pendulum => {
                let c = src();
                let mut priority = if c.extra || c.style == "ritual" {
                    295
                } else if a.verb == Verb::Special {
                    253
                } else {
                    228
                };
                match c.route {
                    Route::Pair
                        if a.verb == Verb::Summon
                            && p.hand.iter().any(|&x| {
                                x != id
                                    && card(x as usize).is_main_unit()
                                    && card(x as usize).level <= 4
                                    && c.related(card(x as usize))
                            }) =>
                    {
                        priority += 115
                    }
                    Route::Chase if a.verb == Verb::Special => priority += 160,
                    _ => {}
                }
                if a.verb == Verb::Pendulum {
                    priority += 75
                }
                if c.is_link() && c.level >= 3 {
                    priority += (c.level - 2) * 55
                }
                if c.extra && can_push && ready > 0 && threat < p.max_power() && costs_attack(a, p)
                {
                    priority -= 470
                }
                if matches!(c.skill, Skill::Archive | Skill::Swarm | Skill::Signal) {
                    priority += 113
                }
                if c.role == "Mở đường" {
                    priority += 35
                }
                let second = if c.skill == Skill::Double {
                    (c.atk - 600).max(0)
                } else {
                    0
                };
                let material_bonus = if c.style == "xyz" { 500 } else { 0 };
                let value = c.atk.max(if !can_push || threat > c.atk {
                    c.def * 4 / 5
                } else {
                    0
                }) + second * 2 / 3
                    + material_bonus
                    + if c.skill == Skill::Highroll { 450 } else { 0 }
                    + if c.is_link() && c.level >= 3 {
                        350 * (c.level - 2)
                    } else {
                        0
                    };
                let cost = slots(a.material)
                    .map(|ix| {
                        if ix < SLOTS {
                            let m = &p.units[ix];
                            let n = if m.id >= 0
                                && card(m.id as usize).skill == Skill::Double
                                && !m.guard
                            {
                                m.atk + (m.atk - 600).max(0) * 2 / 3
                            } else {
                                m.strength()
                            };
                            if m.used || m.frozen {
                                n * 2 / 3
                            } else {
                                n
                            }
                        } else {
                            keep(p.hand[ix - SLOTS]) / 2
                        }
                    })
                    .sum::<i32>();
                let want_guard = c.def > c.atk + 300
                    && (!can_push || c.atk < threat)
                    && c.role != "Mở đường"
                    && c.skill != Skill::Archive;
                let upgrade =
                    matches!(a.verb, Verb::Fuse | Verb::Merge | Verb::Ritual) || a.material != 0;
                if upgrade && a.verb != Verb::Ritual {
                    let sacrifices_best = slots(a.material).filter(|&ix| ix < SLOTS).any(|ix| {
                        let m = &p.units[ix];
                        !m.used && !m.frozen && m.strength() > value + 150
                    });
                    let can_clear = (c.is_link() && c.level >= 4 && p.units.iter().any(|m| m.used))
                        || matches!(
                            c.skill,
                            Skill::Swerve
                                | Skill::Swarm
                                | Skill::Phoenix
                                | Skill::Repost
                                | Skill::Chill
                                | Skill::Pierce
                        ) && enemies > 0;
                    if sacrifices_best && !can_clear {
                        priority -= 540
                    }
                    if cost > value + 700 && threat < value && !can_clear {
                        priority -= 360
                    }
                    if cost > value + 1800 && threat >= value && !can_clear {
                        priority -= 500
                    }
                }
                if a.guard != want_guard {
                    priority -= 70
                }
                if a.guard && a.verb == Verb::Summon && c.skill != Skill::Plain {
                    priority -= 85
                }
                priority + value / 22 - cost / 35 + zone + (if a.to >= 5 { 7 } else { 0 })
            }
            Verb::Cast | Verb::Open => {
                let sk = src().skill;
                let foe = || &q.units[j];
                let own = || &p.units[j];
                let offense = can_push && ready > 0;
                match sk {
                    Skill::Ping | Skill::DrainLife | Skill::Payback => {
                        if q.lp < 800 {
                            680
                        } else {
                            154
                        }
                    }
                    Skill::Exile
                    | Skill::Erase
                    | Skill::Return
                    | Skill::Eclipse
                    | Skill::Block
                    | Skill::Weak
                    | Skill::Jam => {
                        if foe().strength() < p.max_power()
                            && !foe().shield
                            && offense
                            && !foe().guard
                        {
                            24
                        } else {
                            318 + foe().strength() / 35
                        }
                    }
                    Skill::Clean => 350,
                    Skill::Quiet | Skill::RevealAll => {
                        if q.supports.iter().any(|t| t.id != EMPTY) {
                            421
                        } else {
                            157
                        }
                    }
                    Skill::Boost | Skill::Team | Skill::Revenge => {
                        if offense && (sk == Skill::Team || !own().guard) {
                            90
                        } else {
                            -10
                        }
                    }
                    Skill::Charge | Skill::Shell => {
                        if sk == Skill::Shell && own().shield {
                            -1
                        } else {
                            182 + own().atk / 45
                        }
                    }
                    Skill::Raise => 269 + keep(p.grave[j]) / 40,
                    Skill::Replay | Skill::Recover => {
                        if p.grave[j] == id {
                            -1
                        } else {
                            142 + keep(p.grave[j]) / 50
                        }
                    }
                    Skill::Filter => {
                        if keep(p.hand[j]) > 3500 {
                            -10
                        } else {
                            136 - keep(p.hand[j]) / 50
                        }
                    }
                    Skill::Gather | Skill::Collect | Skill::Reload | Skill::Hype => 235,
                    Skill::Fresh => {
                        if p.hand.len() < 4
                            && !p
                                .hand
                                .iter()
                                .any(|&x| card(x as usize).skill == Skill::Archive)
                        {
                            80
                        } else {
                            -2
                        }
                    }
                    Skill::Wind => {
                        if own().used && p.normal > 0 {
                            69
                        } else {
                            -5
                        }
                    }
                    Skill::Crash => {
                        if threat > own().strength() + 600 {
                            116 + (threat - own().strength()) / 20
                        } else {
                            -15
                        }
                    }
                    Skill::Swap => {
                        if a.side != v.actor && foe().guard && foe().strength() < p.max_power() {
                            125
                        } else {
                            -3
                        }
                    }
                    Skill::HealUp => {
                        if p.lp < 7550 {
                            170
                        } else {
                            8
                        }
                    }
                    _ => 124,
                }
            }
        };
        if let Some(plan) = &tactics {
            score = plan.rate(a, score);
        }
        if difficulty == 3 {
            score = novice(v, a, score, seal_race);
        }
        if difficulty == 0 && score > 40 {
            let x = (idx as u64)
                .wrapping_add((v.rev as u64) << 7)
                .wrapping_mul(0x9e3779b97f4a7c15);
            score += ((x >> 53) % 190) as i32;
        }
        if score > top {
            chosen = idx;
            top = score
        }
    }
    Some(chosen)
}
impl Game {
    pub fn bot(&mut self, level: u8) -> Result<(), String> {
        let v = self.view(self.actor());
        let i = decide_level(&v, level).ok_or("Không còn nước đi.")?;
        self.play(v.actions[i])
    }
}

// The expert has no reference to a Game, its RNG, a deck list, or previous private positions.
fn ability(u: &Fighter) -> Skill {
    if u.id < 0 || u.muted || u.hidden {
        Skill::Plain
    } else {
        card(u.id as usize).skill
    }
}
fn route(u: &Fighter) -> Route {
    if u.id < 0 || u.muted || u.hidden {
        Route::Base
    } else {
        card(u.id as usize).route
    }
}
fn ready(u: &Fighter) -> bool {
    u.id >= 0 && !u.guard && !u.frozen && !u.used
}
fn hits(u: &Fighter) -> i32 {
    if !ready(u) {
        return 0;
    }
    u.atk
        + if ability(u) == Skill::Double {
            (u.atk - 600).max(0)
        } else {
            0
        }
}
fn matching(p: &SideView, c: &Card) -> bool {
    p.units
        .iter()
        .any(|u| u.id >= 0 && !u.hidden && c.related(card(u.id as usize)))
}
fn concealed(q: &SideView) -> bool {
    q.supports.iter().any(|s| {
        s.hidden
            && (s.id == HIDDEN || !q.locked || s.id >= 0 && card(s.id as usize).kind == Kind::Spell)
    })
}
fn revealed(q: &SideView, sk: Skill) -> bool {
    q.supports.iter().any(|s| {
        s.hidden && s.exposed && s.id >= 0 && {
            let c = card(s.id as usize);
            c.skill == sk && (!q.locked || c.kind == Kind::Spell)
        }
    })
}
fn reserve_value(id: i32) -> i32 {
    use Skill::*;
    if id < 0 {
        return 0;
    }
    let c = card(id as usize);
    if c.skill == Archive {
        return 30_000;
    }
    if c.is_main_unit() {
        let extra = match c.skill {
            Double => 650,
            Draw | Scout | Recruit | Swarm | Ward | Signal | Swerve => 400,
            _ => 0,
        };
        let route = match c.route {
            Route::Pair | Route::Relay | Route::Returnee | Route::Chase => 450,
            _ => 0,
        };
        return c.atk.max(c.def * 2 / 3)
            + extra
            + route
            + if c.tributes() == 0 { 300 } else { -900 };
    }
    if c.is_monster() {
        return if c.extra { 700 } else { 1350 };
    }
    match c.skill {
        Quiet | Nope | Clean | Reload | Troll | Kick | Shrink | Ambush | Parry => 2550,
        Deny | Intercept | Counter | Snare | Reflect | Collect | Gather | Hype | Gamble | Erase
        | Return | Exile | Charge => 2180,
        Silence | Revenge | Team | Boost | Fresh | RevealAll => 1520,
        HealUp | Payback | DrainLife | Ping | Filter => 1050,
        _ => 1360,
    }
}

// Search short sequences of attacks. Replan from the next View after every actual
// attack, reveal or interruption. No hypothetical move is submitted to the game.
#[derive(Clone, Copy)]
struct Line {
    ready: u8,
    blockers: u8,
    shields: u8,
    lp: i32,
    foe: i32,
}
const FINISH: i32 = 100_000;
struct Battle<'a> {
    own: &'a SideView,
    foe: &'a SideView,
    guards: u8,
}
impl<'a> Battle<'a> {
    fn new(own: &'a SideView, foe: &'a SideView) -> (Self, Line) {
        let bits = |s: &SideView, test: fn(&Fighter) -> bool| {
            s.units
                .iter()
                .enumerate()
                .fold(0u8, |m, (i, u)| if test(u) { m | (1 << i) } else { m })
        };
        let line = Line {
            ready: bits(own, ready),
            blockers: bits(foe, |t| !t.empty()),
            shields: bits(foe, |u| u.shield),
            lp: own.lp,
            foe: foe.lp,
        };
        (
            Self {
                own,
                foe,
                guards: bits(foe, |u| ability(u) == Skill::Guard),
            },
            line,
        )
    }
    fn strike(&self, mut state: Line, i: usize, j: usize) -> Option<(Line, i32)> {
        use Skill::*;
        let attacker = &self.own.units[i];
        let power = attacker.atk;
        let skill = ability(attacker);
        state.ready &= !(1 << i);
        if j >= SLOTS {
            state.foe -= power;
            return (power > 0).then_some((state, power));
        }
        let victim = &self.foe.units[j];
        let target = ability(victim);
        let guard = victim.guard;
        let shielded = state.shields & (1 << j) != 0;
        let mut def = victim.strength();
        if victim.id == HIDDEN {
            if power < 1100 || state.lp < 900 && power < 1950 {
                return None;
            }
            def = power.min(1500) - 1;
        }
        let contact = if target == Thorns { 400 } else { 0 };
        let gap = power - def;
        if gap < 0 || gap == 0 && (guard || power == 0) {
            if skill == Triple && power + 250 > def && state.lp > contact + (def - power) {
                return Some((state, 455));
            }
            if skill == Trade && !guard && victim.atk <= 1800 && state.lp > contact - gap {
                return Some((state, 120));
            }
            return None;
        }
        state.lp -= contact;
        if state.lp <= 0 {
            return None;
        }
        let damage = if guard && skill != Pierce { 0 } else { gap };
        state.foe -= damage;
        if damage > 0 && skill == Leech {
            state.lp = (state.lp + 600).min(LIFE);
        }
        let mut value = damage - contact;
        if shielded {
            state.shields &= !(1 << j);
            value += 500;
        } else {
            state.blockers &= !(1 << j);
            value += 1050 + def / 2;
            if target == Last {
                state.lp -= 700;
                value -= 700
            }
            if matches!(target, Legacy | Repost) || route(victim) == Route::Heritage {
                value -= 550
            }
            if skill == Viral || route(attacker) == Route::Salvage {
                value += 450
            }
        }
        if gap == 0 {
            if attacker.shield {
                value -= 450
            } else {
                value -= 1060 + power / 2;
                if skill == Last {
                    state.foe -= 700;
                    value += 700
                }
                if matches!(skill, Legacy | Repost) || route(attacker) == Route::Heritage {
                    value += 550
                }
            }
        }
        if state.lp <= 0 {
            return None;
        }
        if victim.id == HIDDEN {
            value = 200 + (power - 1200).clamp(0, 1000)
        }
        Some((state, value))
    }
    fn continuation(&self, state: Line, depth: u8, budget: &mut u32) -> i32 {
        if state.foe <= 0 {
            return FINISH;
        }
        if state.ready == 0 {
            return 0;
        }
        if state.blockers == 0 {
            let amount = self
                .own
                .units
                .iter()
                .enumerate()
                .filter(|(i, _)| state.ready & (1 << i) != 0)
                .map(|(_, u)| u.atk)
                .sum::<i32>();
            return amount + if amount >= state.foe { FINISH } else { 0 };
        }
        if depth == 0 || *budget == 0 {
            return 0;
        }
        *budget -= 1;
        let guards = self.guards & state.blockers;
        let victims = if guards != 0 { guards } else { state.blockers };
        let mut best = 0;
        let mut actors = state.ready;
        while actors > 0 {
            let i = actors.trailing_zeros() as usize;
            actors &= actors - 1;
            let mut targets = victims;
            while targets > 0 {
                let j = targets.trailing_zeros() as usize;
                targets &= targets - 1;
                if let Some((next, balance)) = self.strike(state, i, j) {
                    let score = balance + self.continuation(next, depth - 1, budget);
                    best = best.max(score);
                    if best >= FINISH {
                        return best;
                    }
                }
            }
        }
        best
    }
    fn choose(v: &'a View) -> Option<usize> {
        let (board, state) = Self::new(&v.sides[v.actor], &v.sides[1 - v.actor]);
        let risk = concealed(board.foe);
        // Only a card explicitly exposed by a reveal is identifiable.
        let reflect = revealed(board.foe, Skill::Reflect);
        let ambush = revealed(board.foe, Skill::Ambush);
        let buff = revealed(board.foe, Skill::Boost);
        let mut best = 0;
        let mut chosen = None;
        for (index, a) in v.actions.iter().enumerate() {
            if a.verb != Verb::Attack {
                continue;
            }
            let (i, j) = (a.from as usize, a.to as usize);
            let attack = board.own.units[i].atk;
            if reflect && (attack / 2).min(1200) >= board.own.lp {
                continue;
            }
            let Some((next, gain)) = board.strike(state, i, j) else {
                continue;
            };
            if next.foe <= 0 {
                return Some(index);
            }
            let mut left = (1024 / v.actions.len().max(1)).max(8) as u32;
            let mut score = gain * 10 + board.continuation(next, 3, &mut left) * 10;
            let attacker = &board.own.units[i];
            // A second attack may remain for Double. The public view intentionally
            // has no exact attack counter, so recheck the next action list.
            if ability(attacker) == Skill::Double {
                score += 400
            }
            if risk && state.ready.count_ones() > 1 {
                score -= attacker.atk / 5
            } else {
                score += gain / 10
            }
            if ambush && attack <= 2100 && !attacker.shield {
                score -= 8_000
            }
            if buff && j < SLOTS && attack < board.foe.units[j].strength() + 900 {
                score -= 4_000
            }
            if score > best {
                best = score;
                chosen = Some(index);
            }
        }
        chosen.or_else(|| v.actions.iter().position(|a| a.verb == Verb::Encore))
    }
}

fn react(v: &View) -> Option<usize> {
    use Skill::*;
    let p = &v.sides[v.actor];
    let q = &v.sides[1 - v.actor];
    let first = &v.chain[0];
    let source = card(first.id as usize);
    let pressing = first.verb == Verb::Attack;
    let threat = if pressing {
        q.units[first.from as usize].atk
    } else {
        source.atk
    };
    let defender = if pressing && first.to >= 0 {
        Some(&p.units[first.to as usize])
    } else {
        None
    };
    let gap = threat - defender.map_or(0, Fighter::strength);
    let stops = defender.is_some_and(|t| gap < 0 || gap == 0 && t.guard);
    let danger = if defender.is_some_and(|t| t.guard) && source.skill != Pierce {
        0
    } else {
        gap.max(0)
    };
    let draws = |sk| matches!(sk, Clap | Surprise | Parry | Nope | Wind);
    let mut best = 0;
    let mut chosen = None;
    for (i, &a) in v.actions.iter().enumerate() {
        if a.verb == Verb::Pass {
            continue;
        }
        let c = card(v.source(a) as usize);
        let sk = c.skill;
        if draws(sk) && p.deck == 0 {
            continue;
        }
        let sting = if c.route == Route::Sting && matching(p, c) {
            300
        } else {
            0
        };
        let burn = match sk {
            Reflect => (threat / 2).min(1200),
            Surprise => 600,
            _ => 0,
        } + sting;
        if burn >= q.lp {
            return Some(i);
        }
        let mut score = if v.chain.len() > 1 {
            if sk == Counter {
                600
            } else if sk == Nope {
                720
            } else {
                190
            }
        } else if pressing {
            if stops {
                continue;
            }
            let multi = q.attacking() > 1 || source.skill == Double;
            match sk {
                Troll if multi => 760,
                Ambush if threat <= 2100 && !q.units[first.from as usize].shield => 700,
                Kick if source.extra || threat >= 2150 => 680,
                Parry => 595,
                Rescue
                    if p.grave.iter().any(|&k| {
                        let x = card(k as usize);
                        x.is_main_unit() && x.atk <= 1700
                    }) =>
                {
                    580
                }
                Snare | Jam | Eclipse => 565,
                Kick | Return => 535,
                Reflect => 370 + burn / 7,
                Boost | Charge | Weak | Block => {
                    let change = match sk {
                        Boost => 900,
                        Charge => 450,
                        Weak => 700,
                        _ => 500,
                    };
                    if defender.is_some() && change > gap {
                        650
                    } else if defender.is_some() && change == gap {
                        410
                    } else if danger >= p.lp && danger - change < p.lp {
                        320
                    } else {
                        0
                    }
                }
                Shell if defender.is_some_and(|t| !t.shield) && danger < p.lp => 315,
                Shell => 0,
                Silence
                    if danger >= p.lp
                        || defender.is_some_and(|t| t.strength() >= 1700)
                        || danger > 1350 =>
                {
                    150
                }
                Silence => 0,
                Clap if danger < p.lp + 700 && danger >= p.lp => 180,
                Clap if danger < p.lp => 95,
                Clap => 0,
                _ => 235,
            }
        } else {
            let strong = threat >= 1700
                || matches!(
                    source.skill,
                    Archive
                        | Double
                        | Signal
                        | Swarm
                        | Draw
                        | Recruit
                        | Scout
                        | Swerve
                        | Mute
                        | Pop
                        | Phoenix
                        | Highroll
                )
                || source.route == Route::Pair;
            match sk {
                Nope => 610,
                Counter => 430,
                Intercept => 585,
                Deny if strong || threat >= p.lp || p.occupied() == 0 => 470,
                Deny => 95,
                Shrink if strong => 510,
                Shrink => 295,
                Surprise => 390,
                Clap => 315,
                Silence
                    if strong
                        || matches!(
                            source.skill,
                            Quiet
                                | Clean
                                | Rite
                                | Merge
                                | Reload
                                | Exile
                                | Erase
                                | Return
                                | Raise
                                | Crash
                        ) =>
                {
                    275
                }
                Silence if source.kind == Kind::Spell && p.lp <= 1200 => 125,
                Silence => 0,
                _ => 165,
            }
        };
        if sk.activation_cost() > 0 && p.lp < 1700 && danger < p.lp {
            score -= 125
        }
        if score > best {
            best = score;
            chosen = Some(i);
        }
    }
    chosen.or_else(|| v.actions.iter().position(|x| x.verb == Verb::Pass))
}

struct Tactics<'a> {
    v: &'a View,
    p: &'a SideView,
    q: &'a SideView,
    can_attack: bool,
    closes: bool,
    threat: i32,
    power: i32,
    outgoing: i32,
    normal: usize,
    unknown: bool,
    free: bool,
}
impl<'a> Tactics<'a> {
    fn new(v: &'a View) -> Self {
        let p = &v.sides[v.actor];
        let q = &v.sides[1 - v.actor];
        let can_attack = v.turn > 1 && v.phase == Phase::Main;
        let threat = q.max_power();
        let outgoing = p.units.iter().map(hits).sum();
        let power = p
            .units
            .iter()
            .filter(|u| ready(u))
            .map(|u| u.atk)
            .max()
            .unwrap_or(0);
        let normal = p
            .hand
            .iter()
            .filter(|&&id| card(id as usize).is_main_unit() && card(id as usize).tributes() == 0)
            .count();
        let closes = can_attack
            && outgoing >= q.lp
            && (q.occupied() == 0 || {
                let (board, state) = Battle::new(p, q);
                board.continuation(state, 3, &mut 160) >= FINISH
            });
        let free = v.actions.iter().any(|x| {
            matches!(x.verb, Verb::Special | Verb::Summon | Verb::Pendulum) && x.material == 0
        });
        Self {
            v,
            p,
            q,
            free,
            can_attack,
            closes,
            threat,
            power,
            outgoing,
            normal,
            unknown: concealed(q),
        }
    }
    fn rate(&self, a: Action, base: i32) -> i32 {
        use Skill::*;
        let (v, p, q) = (self.v, self.p, self.q);
        let (k, j) = (a.from as usize, a.to as usize);
        if a.verb == Verb::Battle {
            if self.closes {
                return 1600;
            }
            return if self.outgoing > 0 { 35 } else { -10 };
        }
        let id = v.source(a);
        if id < 0 {
            return base;
        }
        let c = card(id as usize);
        {
            let entry = matches!(
                a.verb,
                Verb::Flip
                    | Verb::Special
                    | Verb::Fuse
                    | Verb::Merge
                    | Verb::Ritual
                    | Verb::Pendulum
            ) || a.verb == Verb::Summon && !a.guard;
            let casting = matches!(a.verb, Verb::Open | Verb::Cast);
            if entry || casting {
                let bonus = if c.route == Route::Sting && matching(p, c) {
                    300
                } else {
                    0
                };
                let damage = bonus
                    + match c.skill {
                        Burn => 500,
                        Pop if q.supports.iter().all(|t| t.id == EMPTY) => 300,
                        Ping => 700,
                        DrainLife => 450,
                        Payback if p.lp < q.lp => 1000,
                        Payback => 400,
                        _ => 0,
                    };
                if c.skill == Boast && p.lp <= 400 {
                    return -1600;
                }
                if p.deck == 0
                    && !(c.skill == Clean && a.to < 0)
                    && matches!(
                        c.skill,
                        Draw | Reveal
                            | Highroll
                            | Gamble
                            | Gather
                            | Collect
                            | Filter
                            | Hype
                            | Clean
                            | Quiet
                            | Wind
                            | Fresh
                            | Reload
                            | RevealAll
                    )
                {
                    return -1600;
                }
                if damage >= q.lp {
                    return 2400 + if casting { 150 } else { 0 };
                }
                if self.closes
                    && self.unknown
                    && !q.locked
                    && a.material == 0
                    && matches!(c.skill, Quiet | Clean | Mute | Pop)
                {
                    return 2000;
                }
            }
        }
        match a.verb {
            Verb::Summon
            | Verb::Special
            | Verb::Ritual
            | Verb::Merge
            | Verb::Fuse
            | Verb::Pendulum => self.summon(a, c),
            Verb::Cast | Verb::Open => self.spell(a, c, base),
            Verb::Discard => -reserve_value(id),
            Verb::Set => {
                let free = p.supports.iter().filter(|u| u.id == EMPTY).count();
                let pendulum = p
                    .hand
                    .iter()
                    .chain(&p.high)
                    .any(|&n| card(n as usize).scale > 0);
                let edge = if pendulum && (j == 0 || j == MAIN - 1) {
                    35
                } else {
                    0
                };
                if c.kind == Kind::Trap {
                    if c.route == Route::Hand && p.occupied() == 0 {
                        return -1;
                    }
                    if free >= 2 && p.units.iter().any(|u| route(u) == Route::Backbeat) {
                        return 540 + base / 10 - edge;
                    }
                    return base - edge + if c.skill == Counter { 32 } else { 0 };
                }
                if c.reacts_to_attack() && !self.can_attack && free >= 2 {
                    return 82 - edge;
                }
                if p.hand.len() > 6 && free >= 3 && c.style != "quickplay" {
                    return 14 - edge;
                }
                base
            }
            Verb::Turn => {
                let u = &p.units[k];
                if a.guard {
                    if u.atk < self.threat && u.def >= u.atk {
                        62
                    } else if !self.can_attack && u.atk < 1200 && u.def > u.atk {
                        60
                    } else {
                        -8
                    }
                } else if self.can_attack
                    && !u.frozen
                    && (u.atk >= self.threat
                        || self.power > self.threat
                        || u.atk >= 1400
                        || q.units.iter().any(|t| !t.empty() && u.atk > t.strength()))
                {
                    182
                } else {
                    -8
                }
            }
            Verb::Flip => {
                if self.can_attack && c.skill != Boast && c.atk >= 900 {
                    return 381;
                }
                if !self.can_attack || c.skill == Boast && p.lp <= 400 {
                    -8
                } else if c.atk >= self.threat
                    || self.power > self.threat
                    || matches!(
                        c.skill,
                        Draw | Recruit
                            | Scout
                            | Swerve
                            | Archive
                            | Swarm
                            | Highroll
                            | Cache
                            | Signal
                            | Pop
                            | Chill
                            | Reveal
                            | Pivot
                            | Mute
                            | Ward
                            | Drain
                            | Boast
                            | Burn
                    )
                {
                    350
                } else {
                    base
                }
            }
            Verb::Detach => {
                let u = &p.units[k];
                if self.can_attack
                    && ready(u)
                    && (q.occupied() == 0
                        || u.atk + 500 >= self.threat
                        || q.units
                            .iter()
                            .any(|t| !t.empty() && t.strength() <= u.atk + 500))
                {
                    178
                } else {
                    -12
                }
            }
            _ => base,
        }
    }
}

impl Tactics<'_> {
    fn spell(&self, a: Action, c: &Card, base: i32) -> i32 {
        use Skill::*;
        let (p, q) = (self.p, self.q);
        let j = a.to as usize;
        let is_attack = self.can_attack && self.outgoing > 0;
        let synergy = if c.route == Route::CrossDraw
            && p.units.iter().any(|u| {
                u.id >= 0
                    && !u.hidden
                    && card(u.id as usize).family != c.family
                    && c.related(card(u.id as usize))
            }) {
            110
        } else if c.route == Route::Crowd && is_attack && matching(p, c) {
            70
        } else {
            0
        };
        match c.skill {
            Quiet => {
                if self.unknown && !q.locked {
                    720
                } else {
                    217 + synergy
                }
            }
            Clean if a.to < 0 => {
                if matching(p, c) {
                    210
                } else {
                    85
                }
            }
            Clean => {
                if j == MAIN {
                    return 412;
                }
                let target = &q.supports[j];
                if target.hidden {
                    if target.id == HIDDEN {
                        565
                    } else {
                        622
                    }
                } else {
                    421
                }
            }
            RevealAll => {
                if self.unknown {
                    510
                } else {
                    222 + synergy
                }
            }
            Exile | Erase | Return | Weak | Jam | Eclipse | Block => {
                let t = &q.units[j];
                let strength = t.strength();
                let ready_to_hit = is_attack && self.power > strength;
                if c.skill == Erase && t.shield {
                    return 62;
                }
                if c.skill == Exile && p.lp <= 1600 && ready_to_hit && !t.shield {
                    return -7;
                }
                if ready_to_hit && !t.guard && !t.shield && q.occupied() == 1 {
                    return if matches!(c.skill, Weak | Block) {
                        74 + synergy
                    } else {
                        16
                    };
                }
                if matches!(c.skill, Jam | Eclipse)
                    && !t.guard
                    && t.def > t.atk
                    && is_attack
                    && ready_to_hit
                {
                    return -4;
                }
                if c.skill == Jam && t.frozen {
                    return -2;
                }
                let bonus = if matches!(ability(t), Double | Guard | Viral | Trade) {
                    40
                } else {
                    0
                };
                let high = if t.shield && matches!(c.skill, Return | Exile) {
                    64
                } else {
                    0
                };
                245 + strength / 21 + bonus + high + synergy
            }
            Boost | Charge | Revenge | Shell => {
                let u = &p.units[j];
                if c.skill == Shell {
                    return if u.shield {
                        -1
                    } else {
                        93 + (u.strength() / 38) + if ability(u) == Double { 40 } else { 0 }
                    };
                }
                if c.skill == Charge {
                    return 135
                        + u.atk / 55
                        + if ability(u) == Double { 76 } else { 0 }
                        + if u.guard { -18 } else { 0 };
                }
                if !is_attack || !ready(u) {
                    return -7;
                }
                let boost = if c.skill == Revenge { 1200 } else { 900 };
                let double = ability(u) == Double;
                let crosses = q
                    .units
                    .iter()
                    .filter(|t| !t.empty())
                    .any(|t| u.atk <= t.strength() && u.atk + boost > t.strength());
                if q.occupied() == 0 && self.outgoing + boost * (if double { 2 } else { 1 }) >= q.lp
                {
                    return 1050 + u.atk / 100;
                }
                83 + synergy
                    + if crosses { 119 } else { 0 }
                    + if double { 60 } else { 0 }
                    + u.atk / 90
            }
            Team => {
                if is_attack {
                    120 + synergy
                } else {
                    -8
                }
            }
            Swap => {
                if a.side == self.v.actor {
                    let u = &p.units[j];
                    if u.guard && !u.used && !u.frozen && self.can_attack && u.def > self.threat {
                        140
                    } else {
                        -6
                    }
                } else if q.units[j].guard && is_attack && self.power > q.units[j].def {
                    128
                } else {
                    -6
                }
            }
            Crash => {
                let u = &p.units[j];
                let upside = if u.shield || matches!(ability(u), Legacy | Repost | Trade | Last) {
                    115
                } else {
                    0
                };
                if self.threat > u.strength() + 450 || upside > 0 {
                    145 + (self.threat - u.strength()) / 23 + upside
                } else {
                    -9
                }
            }
            Gather | Collect | Reload => 429 + synergy,
            Hype => {
                if !self.can_attack && p.occupied() > 0 {
                    152
                } else {
                    212 + synergy
                }
            }
            Filter => {
                if p.deck < 2 {
                    return -9;
                }
                let cost = reserve_value(p.hand[j]);
                if cost >= 2400 {
                    return -3;
                }
                189 - cost / 20 + synergy
            }
            Fresh => {
                if p.hand.iter().any(|&x| card(x as usize).skill == Archive) || p.hand.len() > 4 {
                    return -9;
                }
                41 + synergy
            }
            Replay | Recover => {
                let x = p.grave[j];
                if x == self.v.source(a) {
                    return -9;
                }
                160 + reserve_value(x) / 16 + synergy
            }
            Raise => {
                let x = card(p.grave[j] as usize);
                190 + x.def / 38
                    + if matches!(x.skill, Guard | Thorns | Trade | Pact | Rally) {
                        50
                    } else {
                        0
                    }
            }
            Wind => {
                let u = &p.units[j];
                if u.used
                    && p.normal > 0
                    && !card(u.id as usize).extra
                    && card(u.id as usize).tributes() == 0
                {
                    117
                } else if u.used && u.atk < 1100 && p.occupied() >= 2 {
                    56
                } else {
                    -3
                }
            }
            Gamble => {
                if p.lp <= 300 || p.deck < 2 {
                    -2
                } else {
                    312 + synergy
                }
            }
            HealUp => {
                if p.lp <= 6700 {
                    191 + synergy
                } else {
                    -5
                }
            }
            Payback => {
                if p.lp < q.lp {
                    486
                } else {
                    93 + synergy
                }
            }
            Ping | DrainLife => 82 + synergy,
            _ => base,
        }
    }
}

impl Tactics<'_> {
    fn summon(&self, a: Action, c: &Card) -> i32 {
        use Skill::*;
        let (p, q) = (self.p, self.q);
        let entry = a.verb != Verb::Summon || !a.guard;
        let j = a.to as usize;
        let mut allies = 0;
        let mut related = false;
        let mut guest = false;
        let mut attack = c.atk;
        let mut defense = c.def;
        let mut aura = 0;
        for (i, u) in p.units.iter().enumerate() {
            if u.id < 0 || u.hidden || a.material & (1 << i) != 0 {
                continue;
            }
            allies += 1;
            let m = card(u.id as usize);
            if c.related(m) {
                related = true;
                guest |= c.family != m.family;
                if route(u) == Route::Leader {
                    attack += 300
                }
                if c.route == Route::Leader {
                    aura += 300
                }
            }
            if ability(u) == Rally {
                attack += 300
            }
            if m.is_link() && !u.muted && Game::points(self.v.actor, i, j, m) {
                attack += 300
            }
            if c.is_link() && Game::points(self.v.actor, j, i, c) {
                aura += 300
            }
            if c.skill == Rally {
                aura += 300
            }
        }
        if p.ground >= 0 && c.related(card(p.ground as usize)) {
            attack += 300
        }
        let back = p.supports.iter().filter(|s| s.id != EMPTY).count() as i32;
        match c.route {
            Route::Cross if guest => {
                attack += 500;
                defense += 500
            }
            Route::Cover if back > 0 => defense += 500,
            Route::Backbeat => attack += 250 * back.min(3),
            Route::Rival if q.occupied() > allies as usize + 1 => attack += 500,
            Route::Kin if related => attack += 300,
            Route::Finish if q.lp <= 3000 => attack += 400,
            _ => {}
        }
        match c.skill {
            Squad => attack += 300 * allies,
            Comeback if p.lp < q.lp => attack += 700,
            Triple => attack += 300,
            Solo if allies == 0 => attack += 500,
            Pact if related => {
                attack += 500;
                defense += 500
            }
            Boast if entry => attack += 800,
            Highroll if entry => attack += 300,
            Trend => attack += 200 * (p.hand.len().saturating_sub(1).min(5) as i32),
            Copy if entry => attack = attack.max(q.units.iter().map(|u| u.atk).max().unwrap_or(0)),
            _ => {}
        }
        let second = if c.skill == Double {
            (attack - 600).max(0)
        } else {
            0
        };
        let power = attack + if c.style == "xyz" { 500 } else { 0 };
        let mut benefit = match c.skill {
            Archive => 310,
            Signal if self.normal > 1 && p.normal < 2 => 185,
            Draw | Scout | Recruit | Reveal => 66,
            Swarm => 66,
            Highroll => 52,
            Swerve if q.occupied() != 0 => 109,
            Mute | Pop if self.unknown => 146,
            Ward => 58,
            Focus => 33,
            Chill | Drain if self.threat >= attack => 45,
            Pivot if q.units.iter().any(|t| !t.guard && t.atk > t.def + 650) => 44,
            Cache if p.grave.iter().any(|&x| !card(x as usize).is_monster()) => 55,
            _ => 0,
        };
        if c.route == Route::Pair
            && a.verb == Verb::Summon
            && p.hand.iter().any(|&x| {
                let other = card(x as usize);
                c.id != other.id && other.is_main_unit() && other.level <= 4 && c.related(other)
            })
        {
            benefit += 118
        }
        let mut priority = if a.verb == Verb::Special {
            286
        } else if a.verb == Verb::Pendulum {
            350
        } else {
            212
        };
        if a.verb == Verb::Special && c.route == Route::Chase {
            priority += 205
        }
        if a.verb == Verb::Summon
            && p.hand.iter().any(|&x| {
                let other = card(x as usize);
                c.id != other.id && other.route == Route::Relay && c.related(other)
            })
        {
            priority += 69
        }
        if a.verb == Verb::Special && a.a >= 0 {
            priority -= reserve_value(p.grave[a.a as usize]) / 75
        }
        let mut placement = if j >= MAIN { 9 } else { 3 - (a.to - 2).abs() };
        if a.guard {
            let worth = if !self.can_attack || attack < self.threat {
                defense - attack
            } else {
                -1000
            };
            placement += if worth > 280 { 45 } else { -118 };
            if !entry
                && (benefit > 0 || c.skill == Boast || c.skill == Signal || c.route == Route::Pair)
            {
                placement -= 122
            }
        }
        let value = (power + second * 2 / 3 + aura * 2 / 3) / 13;
        if a.material == 0 {
            if entry && matches!(c.skill, Draw | Scout | Recruit | Reveal | Archive | Signal) {
                priority += 60
            }
            if entry && a.verb == Verb::Special {
                priority += 180
            }
            if entry && self.can_attack && attack > self.threat {
                priority += 95
            }
            return priority + placement + value + if entry { benefit } else { 0 };
        }
        let mut cost = 0;
        let mut peak = 0;
        let mut unused = 0;
        let mut exposed = 0;
        let mut transfer = 0;
        for k in slots(a.material) {
            if k < SLOTS {
                let u = &p.units[k];
                if ability(u) == Archive {
                    return -1800;
                }
                if route(u) == Route::BoostHost && c.extra {
                    transfer += 300
                }
                if route(u) == Route::Memo {
                    transfer += 520
                }
                let mut amt = u.strength() + if u.shield { 500 } else { 0 };
                if ability(u) == Double {
                    amt += (u.atk - 600).max(0) / 2
                }
                peak = peak.max(amt);
                unused += hits(u);
                if u.atk < 1300 && !u.guard {
                    exposed += 350
                }
                cost += if u.used || u.frozen { amt * 3 / 4 } else { amt }
            } else {
                let id = p.hand[k - SLOTS];
                if card(id as usize).skill == Archive {
                    return -1800;
                }
                cost += reserve_value(id) / 2;
            }
        }
        let effective = power + second * 2 / 3 + aura + transfer + benefit * 6;
        let clears = self.threat > 0 && matches!(c.skill, Swerve | Drain | Chill | Pierce | Pivot);
        let overcomes = self.threat > 0 && self.threat >= self.power && power > self.threat;
        if self.can_attack
            && unused > 0
            && self.power > self.threat
            && power + second + aura <= unused + 900
        {
            return -8;
        }
        // Preserve existing bosses unless the replacement can actually break a wall.
        if !overcomes
            && slots(a.material)
                .any(|k| k < SLOTS && p.units[k].id >= 0 && card(p.units[k].id as usize).extra)
        {
            return -12;
        }
        if !overcomes && !clears && cost > effective + 100 {
            return -10;
        }
        if !overcomes && self.free {
            return 8;
        }
        if self.can_attack
            && unused > 0
            && !overcomes
            && !clears
            && peak > power
            && effective < cost + 300
        {
            return -8;
        }
        if peak > effective + 120 && !clears {
            return -12;
        }
        193 + placement
            + value
            + benefit
            + (effective - cost + exposed) / 24
            + if overcomes { 90 } else { 0 }
    }
}

// A muted Seal is still a piece of the win condition. Inspect its printed
// identity, not its currently active skill, and only in the player's View.
fn seal_piece(id: i32) -> bool {
    id >= 0 && card(id as usize).skill == Skill::Archive
}

fn novice_seals(p: &SideView) -> (usize, usize) {
    resolve::seal_count(
        p.hand.iter().filter_map(|&id| Id::try_from(id).ok()),
        p.units
            .iter()
            .filter(|u| !u.hidden)
            .filter_map(|u| Id::try_from(u.id).ok()),
    )
}

// A beginner protects the last small piece in hand behind another unit or a
// set trap. At four pieces, allow the search plus a possible extra summon.
fn novice_reserve(v: &View, reload: bool) -> bool {
    let p = &v.sides[v.actor];
    let (held, total) = novice_seals(p);
    if held == 0 || total >= 4 || p.hand.len() > 6 {
        return false;
    }
    if reload {
        return p.normal == 0 && p.occupied() > 0;
    }
    held == 1
        && (p.occupied() > 0
            || p.supports
                .iter()
                .any(|t| t.hidden && t.id >= 0 && card(t.id as usize).kind == Kind::Trap)
            || v.actions.iter().any(|&a| {
                a.verb == Verb::Summon && a.material == 0 && !a.guard && !seal_piece(v.source(a))
            }))
}

// A public Seal warrants another free attacker. If an existing unit could
// finish, preserve Battle even against DEF. Temporary piercing is not in View.
fn novice_pressure(v: &View, c: &Card) -> bool {
    let p = &v.sides[v.actor];
    let q = &v.sides[1 - v.actor];
    let mut force = p.units.iter().filter(|u| ready(u));
    let Some(top) = force.clone().map(|u| u.atk).max() else {
        return false;
    };
    // If all targets defend, an entry effect can still finish.
    let burn = c.skill == Skill::Burn && q.lp <= 500
        || c.skill == Skill::Pop && q.lp <= 300 && q.supports.iter().all(|t| t.id == EMPTY);
    (top > 0 && top < q.lp)
        || burn
            && q.units.iter().all(|u| u.empty() || u.guard)
            && !force.any(|u| ability(u) == Skill::Pierce)
}

// Novice commits to the first useful fight after establishing a board. It recognises
// visible power, basic protection and direct wins without planning a sequence.
fn novice(v: &View, a: Action, base: i32, seal_race: bool) -> i32 {
    let p = &v.sides[v.actor];
    let q = &v.sides[1 - v.actor];
    let id = v.source(a);
    let k = a.from as usize;
    let j = a.to as usize;
    match a.verb {
        Verb::Battle => {
            let ready = p
                .units
                .iter()
                .filter(|u| ready(u))
                .map(|u| u.atk)
                .max()
                .unwrap_or(0);
            let can_hit = ready > 0
                && (q.occupied() == 0
                    || q.units.iter().any(|t| !t.empty() && ready >= t.strength()));
            if can_hit {
                600
            } else {
                base
            }
        }
        Verb::Summon | Verb::Special | Verb::Fuse | Verb::Merge | Verb::Ritual | Verb::Pendulum => {
            let c = card(id as usize);
            if c.skill == Skill::Boast && p.lp <= 400 && (!a.guard || a.verb != Verb::Summon) {
                return -5;
            }
            if slots(a.material).any(|i| {
                seal_piece(if i < SLOTS {
                    p.units[i].id
                } else {
                    p.hand[i - SLOTS]
                })
            }) || a.verb == Verb::Special && a.a >= 0 && seal_piece(p.grave[a.a as usize])
            {
                return -5;
            }
            if c.skill == Skill::Archive
                && a.verb == Verb::Summon
                && (a.guard || c.level == 1 && q.lp > c.atk && novice_reserve(v, false))
            {
                return -5;
            }
            // Seals win by being face up or in hand, independent of their printed power.
            if c.skill == Skill::Archive && !a.guard {
                return if novice_seals(p).1 == 5 { 610 } else { 455 };
            }
            let strongest = slots(a.material)
                .filter(|&m| m < SLOTS)
                .map(|m| p.units[m].strength())
                .max()
                .unwrap_or(0);
            if a.material != 0 && c.atk <= strongest {
                return -6;
            }
            if seal_race
                && q.deck > 1
                && p.deck > 0
                && v.turn > 1
                && v.phase == Phase::Main
                && !a.guard
                && c.atk > 0
                && a.material == 0
                && (a.verb == Verb::Summon || a.verb == Verb::Special && a.a < 0)
                && novice_pressure(v, c)
            {
                // Above Battle at 600, below the search for a sixth piece at 610.
                return 601 + (c.atk / 500).min(8);
            }
            let stance = c.def > c.atk && (v.turn == 1 || q.max_power() > c.atk);
            162 + c.atk / 15
                + if a.guard == stance { 40 } else { 0 }
                + if a.verb == Verb::Summon { 25 } else { 0 }
        }
        Verb::Attack => {
            let actor = &p.units[k];
            if j >= SLOTS {
                return if actor.atk >= q.lp {
                    1500
                } else if actor.atk > 0 {
                    180
                } else {
                    -1
                };
            }
            let victim = &q.units[j];
            let gap = actor.atk - victim.strength();
            if gap >= q.lp
                && (!victim.guard || seal_race && !victim.hidden && ability(actor) == Skill::Pierce)
            {
                1500
            } else if seal_race
                && q.deck > 1
                && seal_piece(victim.id)
                && gap > 0
                && (q.occupied() == 1 || victim.guard && p.attacking() >= q.occupied())
            {
                // Save the hardest hit for the last target or a direct attack.
                // Do not supersede a possible temporary piercing finish.
                if gap >= q.lp {
                    1350
                } else {
                    800 - actor.atk / 35
                }
            } else if gap > 0 {
                165 + gap / 35
            } else if gap == 0 && !victim.guard && actor.atk > 0 {
                104
            } else if victim.id == HIDDEN && actor.atk >= 1000 {
                109
            } else {
                -12
            }
        }
        Verb::Trigger | Verb::Hand => {
            if base > 10 {
                140
            } else {
                base
            }
        }
        Verb::Turn | Verb::Flip => {
            let u = &p.units[k];
            let defend = a.guard && u.atk < q.max_power() && u.def >= u.atk;
            let advance =
                !a.guard && u.atk > u.def && !u.frozen && v.phase == Phase::Main && v.turn > 1;
            if defend || advance {
                95
            } else {
                -3
            }
        }
        Verb::Cast | Verb::Open => {
            let sk = card(id as usize).skill;
            if sk == Skill::Reload && novice_reserve(v, true) {
                return -5;
            }
            if matches!(sk, Skill::Recover | Skill::Raise)
                && card(p.grave[j] as usize).skill == Skill::Archive
            {
                return if novice_seals(p).1 == 5 { 620 } else { 449 };
            }
            let damage = match sk {
                Skill::Ping => 700,
                Skill::DrainLife => 450,
                Skill::Payback if p.lp < q.lp => 1000,
                Skill::Payback => 400,
                _ => 0,
            };
            if damage >= q.lp {
                1400
            } else if base > 25 {
                120
            } else {
                base
            }
        }
        Verb::Scale => {
            if base > 0 {
                96
            } else {
                base
            }
        }
        _ => base,
    }
}
// Controlled positions use the real resolver. Only the fixtures below can manipulate
// private state. Every decision under test goes through the public projection.
#[cfg(test)]
mod levels {
    use super::*;

    fn duel() -> Game {
        let mut g = Game::preset("meo", "ai-hoi", 7, 0).unwrap();
        g.turn = 3;
        for side in &mut g.p {
            side.hand.clear();
            side.extra.clear();
        }
        g
    }
    fn piece(code: &str, n: u8) -> Piece {
        Piece::new(catalog().code(code).unwrap(), n)
    }
    fn unit(g: &mut Game, s: Seat, i: usize, code: &str, atk: i32) {
        let pc = piece(code, i as u8);
        let mut unit = Unit::new(pc, false);
        unit.atk = atk - pc.card().atk;
        g.p[s].field[i] = Some(unit);
    }
    fn trap(g: &mut Game, i: usize, code: &str, exposed: bool) {
        g.p[1].traps[i] = Some(Trap {
            piece: piece(code, (10 + i) as u8),
            set_on: 1,
            revealed: exposed,
            face: false,
            bound: -1,
        });
    }
    fn selected(g: &Game, level: u8) -> Action {
        let v = g.view(g.actor());
        v.actions[decide_level(&v, level).unwrap()]
    }

    #[test]
    fn plan_keeps_the_only_attacker_that_can_clear_the_largest_threat() {
        let mut g = duel();
        g.phase = Phase::Battle;
        for (i, n) in [2600, 1800, 1300].into_iter().enumerate() {
            unit(&mut g, 0, i, "PK4", n)
        }
        for (i, n) in [2500, 1700].into_iter().enumerate() {
            unit(&mut g, 1, i, "PK4", n)
        }
        g.p[1].lp = 1200;
        let a = selected(&g, 2);
        assert_eq!(a.verb, Verb::Attack);
        assert_eq!(a.from, a.to);
        for _ in 0..3 {
            g.bot(2).unwrap();
        }
        assert_eq!(g.winner(), 0);
    }

    #[test]
    fn double_can_end_the_turn_before_spending_a_card() {
        let mut g = duel();
        unit(&mut g, 0, 0, "BR-01", 1600);
        g.p[0].hand.push(piece("PN21", 9));
        g.p[1].lp = 2600;
        assert_eq!(selected(&g, 2).verb, Verb::Battle);
        for _ in 0..3 {
            g.bot(2).unwrap();
        }
        assert_eq!(g.winner(), 0);
        assert_eq!(g.p[0].hand.len(), 1);
    }

    #[test]
    fn direct_effect_finish_is_visible_to_both_levels() {
        for level in [2, 3] {
            let mut g = duel();
            unit(&mut g, 0, 0, "PK4", 400);
            g.p[0].lp = 700;
            g.p[1].lp = 900;
            g.p[0].hand.push(piece("MC16", 9));
            assert_eq!(selected(&g, level).verb, Verb::Cast);
            g.bot(level).unwrap();
            assert_eq!(g.winner(), 0);
        }
    }

    #[test]
    fn expert_respects_thorns_and_defence_piercing() {
        let mut g = duel();
        g.phase = Phase::Battle;
        unit(&mut g, 0, 0, "5B5", 2400);
        unit(&mut g, 1, 1, "CK-01", 300);
        g.p[0].lp = 400;
        g.p[1].lp = 500;
        assert_eq!(selected(&g, 2).verb, Verb::Encore);
        unit(&mut g, 1, 1, "PK4", 300);
        let defender = g.p[1].field[1].as_mut().unwrap();
        defender.guard = true;
        defender.def = 1500 - defender.piece.card().def;
        defender.shield = true;
        g.bot(2).unwrap();
        assert_eq!(g.winner(), 0);
    }

    #[test]
    fn concealed_identity_cannot_change_a_choice_but_an_exposed_reflect_can() {
        let mut g = duel();
        g.phase = Phase::Battle;
        unit(&mut g, 0, 0, "PK4", 2600);
        unit(&mut g, 0, 1, "PK4", 900);
        g.p[0].lp = 1050;
        g.p[1].lp = 1700;
        trap(&mut g, 0, "CK-19", false);
        let before = g.view(0);
        assert_eq!(selected(&g, 2).from, 0);
        trap(&mut g, 0, "5B11", false);
        let after = g.view(0);
        assert_eq!(before, after);
        for level in [0, 1, 2, 3] {
            assert_eq!(decide_level(&before, level), decide_level(&after, level));
        }
        trap(&mut g, 0, "CK-19", true);
        assert_eq!(selected(&g, 2).from, 1);
    }

    #[test]
    fn novice_uses_first_good_response_expert_sees_the_second_attacker() {
        let mut g = duel();
        g.phase = Phase::Battle;
        unit(&mut g, 0, 0, "PK4", 1900);
        unit(&mut g, 0, 1, "PK4", 1750);
        trap(&mut g, 0, "5B11", false);
        trap(&mut g, 1, "CKG12", false);
        let attack = g
            .actions()
            .into_iter()
            .find(|a| a.verb == Verb::Attack && a.from == 0)
            .unwrap();
        g.play(attack).unwrap();
        assert_eq!(g.actor(), 1);
        assert_eq!(selected(&g, 3).from, 0);
        assert_eq!(selected(&g, 2).from, 1);
        g.bot(2).unwrap();
        assert_eq!(g.phase(), Phase::Encore);
    }

    #[test]
    fn novice_protects_the_last_small_piece_without_skipping_a_clear_play() {
        let mut g = duel();
        g.p[0].hand = vec![piece("X2", 2)];
        let open = selected(&g, 3);
        assert_eq!(open.verb, Verb::Summon);
        assert!(!open.guard);
        g.p[0].hand.push(piece("PT22", 22));
        let shield = selected(&g, 3);
        assert_eq!((shield.verb, shield.from), (Verb::Summon, 1));
        g.p[0].hand.truncate(1);
        unit(&mut g, 0, 0, "X1", 1300);
        unit(&mut g, 0, 1, "X3", 200);
        unit(&mut g, 0, 2, "X4", 200);
        assert!(!novice_reserve(&g.view(0), false));
        g.p[0].field[3] = Some(Unit::new(piece("X5", 5), false));
        g.p[0].deck = vec![piece("X6", 6)];
        g.bot(3).unwrap();
        assert_eq!(g.winner(), 0);
    }

    #[test]
    fn novice_recovers_the_sixth_piece_before_starting_a_fight() {
        let mut g = duel();
        for i in 0..4 {
            unit(&mut g, 0, i, &format!("X{}", i + 1), 200);
        }
        g.p[0].hand = vec![piece("X5", 5), piece("Q13", 7)];
        g.p[0].grave = vec![piece("X6", 6)];
        let move_now = selected(&g, 3);
        assert_eq!(move_now.verb, Verb::Cast);
        g.bot(3).unwrap();
        assert_eq!(g.winner(), 0);
    }

    #[test]
    fn novice_does_not_spend_a_muted_piece() {
        let mut g = duel();
        unit(&mut g, 0, 0, "X1", 1300);
        unit(&mut g, 0, 1, "N15", 1000);
        g.p[0].field[0].as_mut().unwrap().muted = true;
        g.p[0].extra = vec![piece("TL-E4", 22)];
        let v = g.view(0);
        assert!(v
            .actions
            .iter()
            .any(|a| a.verb == Verb::Fuse && a.material == 3));
        assert_ne!(selected(&g, 3).verb, Verb::Fuse);
    }

    #[test]
    fn novice_pressure_uses_visible_pieces_and_keeps_a_finishing_attack() {
        let mut g = duel();
        unit(&mut g, 0, 0, "MM-E2", 2800);
        unit(&mut g, 1, 0, "X2", 200);
        g.p[0].hand.push(piece("AH-05", 4));
        g.p[1].field[0].as_mut().unwrap().hidden = true;
        assert_eq!(selected(&g, 3).verb, Verb::Battle);
        g.p[1].field[0].as_mut().unwrap().hidden = false;
        assert_eq!(selected(&g, 3).verb, Verb::Summon);
        g.p[1].lp = 2600;
        assert_eq!(selected(&g, 3).verb, Verb::Battle);
    }

    #[test]
    fn novice_counts_printed_seal_ids_across_zones() {
        let mut g = duel();
        g.p[0].hand = vec![piece("X1", 1), piece("X2", 2), piece("X2", 3)];
        unit(&mut g, 0, 0, "X3", 200);
        unit(&mut g, 0, 1, "X4", 200);
        unit(&mut g, 0, 2, "X1", 1300);
        unit(&mut g, 0, 3, "X5", 200);
        g.p[0].field[3].as_mut().unwrap().hidden = true;
        g.p[0].field[1].as_mut().unwrap().muted = true;
        g.check();
        assert_eq!(novice_seals(&g.view(0).sides[0]), (2, 4));
        assert!(!g.over());
    }

    #[test]
    fn novice_finishes_through_defense_before_risking_a_summon() {
        let mut g = duel();
        unit(&mut g, 0, 0, "BR-05", 1700);
        unit(&mut g, 1, 0, "X2", 200);
        g.p[1].field[0].as_mut().unwrap().guard = true;
        trap(&mut g, 0, "AH-19", false);
        g.p[0].hand.push(piece("AH-05", 4));
        g.p[0].lp = 500;
        g.p[1].lp = 900;
        assert_eq!(selected(&g, 3).verb, Verb::Battle);
        g.bot(3).unwrap();
        g.bot(3).unwrap();
        assert_eq!(g.winner(), 0);
    }

    #[test]
    fn novice_keeps_possible_temporary_piercing_and_wins() {
        let mut g = duel();
        unit(&mut g, 0, 0, "MM-03", 1500);
        unit(&mut g, 1, 0, "X2", 200);
        g.p[1].field[0].as_mut().unwrap().guard = true;
        g.p[0].hand = vec![piece("AH-05", 5), piece("Q10", 7)];
        g.p[1].lp = 1900;
        let push = g
            .actions()
            .into_iter()
            .find(|a| a.verb == Verb::Cast && a.to == 0)
            .unwrap();
        g.play(push).unwrap();
        assert!(g.p[0].field[0].unwrap().pierce);
        assert_eq!(selected(&g, 3).verb, Verb::Battle);
        g.bot(3).unwrap();
        g.bot(3).unwrap();
        assert_eq!(g.winner(), 0);
    }

    #[test]
    fn novice_uses_small_attack_first_but_preserves_an_exposed_finish() {
        let mut g = duel();
        unit(&mut g, 0, 0, "AH-05", 1500);
        unit(&mut g, 0, 1, "MM-E2", 2800);
        unit(&mut g, 1, 0, "X2", 200);
        g.p[1].field[0].as_mut().unwrap().guard = true;
        g.bot(3).unwrap();
        let first = selected(&g, 3);
        assert_eq!((first.verb, first.from, first.to), (Verb::Attack, 0, 0));
        unit(&mut g, 1, 1, "AH-05", 1500);
        g.p[1].lp = 1300;
        assert_eq!(g.view(0).sides[1].units[1].strength(), 1500);
        let lethal = selected(&g, 3);
        assert_eq!((lethal.verb, lethal.from, lethal.to), (Verb::Attack, 1, 1));
        g.bot(3).unwrap();
        assert_eq!(g.winner(), 0);
    }

    #[test]
    fn novice_can_finish_by_effect_against_defense() {
        let mut g = duel();
        unit(&mut g, 0, 0, "MM-E2", 2800);
        unit(&mut g, 1, 0, "X4", 200);
        g.p[1].field[0].as_mut().unwrap().guard = true;
        g.p[0].hand = vec![piece("Q2", 5)];
        g.p[1].lp = 200;
        assert_eq!(selected(&g, 3).verb, Verb::Summon);
        g.bot(3).unwrap();
        assert_eq!(g.winner(), 0);
    }

    #[test]
    fn novice_pressure_never_overrides_the_last_piece() {
        let mut g = duel();
        unit(&mut g, 0, 0, "X1", 1300);
        unit(&mut g, 1, 0, "X2", 200);
        g.p[0].hand = (2..=5).map(|i| piece(&format!("X{i}"), i)).collect();
        g.p[0].hand.push(piece("AH-05", 20));
        g.p[0].deck = vec![piece("X6", 6)];
        g.bot(3).unwrap();
        assert_eq!(g.winner(), 0);
    }

    #[test]
    fn novice_leaves_an_immediate_deck_out_alone() {
        let mut g = duel();
        unit(&mut g, 0, 0, "AH-05", 1500);
        unit(&mut g, 1, 0, "X2", 200);
        g.p[1].field[0].as_mut().unwrap().guard = true;
        unit(&mut g, 1, 1, "N15", 100);
        g.p[1].deck.clear();
        g.p[0].hand.push(piece("MM-03", 4));
        assert_eq!(selected(&g, 3).verb, Verb::Battle);
        g.bot(3).unwrap();
        assert_eq!(selected(&g, 3).to, 1);
        g.bot(3).unwrap();
        assert_eq!(g.winner(), 0);
        assert_eq!(g.view(0).reason, "Cạn bộ khi rút bài");
    }

    #[test]
    fn novice_piercer_keeps_visible_finish_over_an_unknown_defender() {
        for guard in [false, true] {
            let mut g = duel();
            unit(&mut g, 0, 0, "LL20", 2400);
            unit(&mut g, 1, 0, "X1", 1300);
            unit(&mut g, 1, 1, "X2", 200);
            let face_down = g.p[1].field[0].as_mut().unwrap();
            face_down.guard = true;
            face_down.hidden = true;
            g.p[1].field[1].as_mut().unwrap().guard = guard;
            g.p[1].lp = 1150;
            g.bot(3).unwrap();
            let v = g.view(0);
            assert_eq!(v.sides[1].units[0].id, HIDDEN);
            assert_eq!(selected(&g, 3).to, 1);
            g.bot(3).unwrap();
            assert_eq!(g.winner(), 0);
        }
    }

    #[test]
    fn both_levels_keep_seals_face_up_to_finish_without_battle() {
        for level in [2, 3] {
            let mut g = duel();
            g.p[0].hand = (1..=5).map(|i| piece(&format!("X{i}"), i)).collect();
            g.p[0].deck = vec![piece("X6", 6)];
            let action = selected(&g, level);
            assert_eq!(action.verb, Verb::Summon);
            assert!(!action.guard);
            g.bot(level).unwrap();
            assert_eq!(g.winner(), 0);
        }
    }
}
