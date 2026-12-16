//! Meme Duel • Rules and replay engine shared between the Rust client and Unity.
//! No system clock, network or renderer participates in deciding a duel.
mod catalog;
mod materials;
#[cfg(test)]
mod tests;
mod traits;
pub use materials::slots;
pub use traits::Route;
mod bot;
// Unity owns the native C-string ABI. The room worker exposes only bounded byte buffers.
#[cfg(not(target_arch = "wasm32"))]
mod bridge;
mod choices;
mod resolve;
mod skills;
mod view;
pub use bot::*;
pub use catalog::*;
use serde::{Deserialize, Serialize};
pub use skills::*;
pub use view::*;

#[derive(Clone, Copy, PartialEq, Eq, Debug, Serialize, Deserialize)]
#[serde(rename_all = "lowercase")]
pub enum Phase {
    Main,
    Battle,
    Encore,
    Discard,
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Serialize, Deserialize)]
#[serde(rename_all = "lowercase")]
pub enum Verb {
    Summon,
    Special,
    Fuse,
    Ritual,
    Merge,
    Detach,
    Scale,
    Pendulum,
    StopPendulum,
    Set,
    Cast,
    Open,
    Attack,
    Turn,
    Flip,
    Trigger,
    Hand,
    Pass,
    Battle,
    Encore,
    End,
    Discard,
}

/// Slots 0..4 are personal, 5..6 are shared. A negative index means no card.
/// For an attack, to == -1 is direct. The index of source is in the zone implied by verb.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Serialize, Deserialize)]
pub struct Action {
    pub verb: Verb,
    pub from: i32,
    pub to: i32,
    pub side: Seat,
    pub guard: bool,
    pub a: i32,
    pub b: i32,
    pub material: u64,
    pub via: i32,
    pub reserve: bool,
}
impl Action {
    fn new(verb: Verb, side: Seat) -> Self {
        Self {
            verb,
            from: -1,
            to: -1,
            side,
            guard: false,
            a: -1,
            b: -1,
            material: 0,
            via: -1,
            reserve: false,
        }
    }
    fn from(mut self, i: usize) -> Self {
        self.from = i as i32;
        self
    }
    fn to(mut self, s: Seat, i: usize) -> Self {
        self.side = s;
        self.to = i as i32;
        self
    }
}

/// A print ID can have several physical copies. The serial is unique within a side,
/// including its reserve. Re-entry into play is a fresh target, even at the same slot.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
struct Piece {
    id: Id,
    serial: u8,
    visit: u16,
    returned: bool,
}
impl Piece {
    fn new(id: Id, serial: u8) -> Self {
        Self {
            id,
            serial,
            visit: 0,
            returned: false,
        }
    }
    fn moved(self) -> Self {
        Self {
            visit: self.visit + 1,
            ..self
        }
    }
    fn card(self) -> &'static Card {
        card(self.id)
    }
    fn skill(self) -> Skill {
        self.card().skill
    }
}

#[derive(Clone, Copy, Debug)]
#[cfg_attr(test, derive(PartialEq, Eq))]
struct Unit {
    piece: Piece,
    guard: bool,
    hidden: bool,
    used: bool,
    attacks: u8,
    turned: bool,
    shield: bool,
    rooted: u32,
    muted: bool,
    pierce: bool,
    flip: bool,
    atk: i32,
    def: i32,
    boost: i32,
    focus: i32,
}
impl Unit {
    fn new(piece: Piece, guard: bool) -> Self {
        Self {
            piece: piece.moved(),
            guard,
            hidden: false,
            used: false,
            attacks: 0,
            turned: true,
            shield: false,
            rooted: 0,
            muted: false,
            pierce: false,
            flip: false,
            atk: 0,
            def: 0,
            boost: 0,
            focus: 0,
        }
    }
    fn skill(self) -> Skill {
        if self.muted || self.hidden {
            Skill::Plain
        } else {
            self.piece.skill()
        }
    }
    fn pierces(self) -> bool {
        self.skill() == Skill::Pierce || self.pierce
    }
    fn route(self) -> Route {
        if self.muted || self.hidden {
            Route::Base
        } else {
            self.piece.card().route
        }
    }
    fn base(self) -> (i32, i32) {
        let c = self.piece.card();
        if self.flip {
            (c.def, c.atk)
        } else {
            (c.atk, c.def)
        }
    }
}
#[derive(Clone, Copy, Debug)]
#[cfg_attr(test, derive(PartialEq, Eq))]
struct Trap {
    piece: Piece,
    set_on: u32,
    revealed: bool,
    face: bool,
    bound: i32,
}
#[derive(Clone, Debug)]
#[cfg_attr(test, derive(PartialEq, Eq))]
struct Player {
    lp: i32,
    normal: u8,
    bonus: bool,
    deck: Vec<Piece>,
    hand: Vec<Piece>,
    extra: Vec<Piece>,
    grave: Vec<Piece>,
    field: [Option<Unit>; SLOTS],
    traps: [Option<Trap>; MAIN],
    ground: Option<Piece>,
    spent: Vec<(Id, u8)>,
    banished: Vec<Piece>,
    high: Vec<Piece>,
    overlay: [Vec<Piece>; SLOTS],
    locked: bool,
    pendulum: bool,
    cross_draw: bool,
}
impl Player {
    fn new(deck: &Deck, rng: &mut Rng) -> Self {
        let mut editions = 0u8..;
        let mut by_id = |s: &String| {
            let id = catalog().id(s).expect("deck validated");
            #[cfg(feature = "studio")]
            let id = studio::piece_id(deck, id);
            Piece::new(id, editions.next().expect("deck size checked"))
        };
        let mut cards = deck.main.iter().map(&mut by_id).collect::<Vec<_>>();
        rng.shuffle(&mut cards);
        // One playable unit in the opening hand makes the first turn interactive.
        let cut = cards.len() - 5;
        if !cards[cut..]
            .iter()
            .any(|p| p.card().is_main_unit() && p.card().tributes() == 0)
        {
            if let Some(i) = cards[..cut]
                .iter()
                .rposition(|p| p.card().is_main_unit() && p.card().tributes() == 0)
            {
                cards.swap(i, cut);
            }
        }
        let hand = cards.split_off(cut);
        Self {
            lp: LIFE,
            normal: 1,
            bonus: false,
            deck: cards,
            hand,
            extra: deck.extra.iter().map(by_id).collect(),
            grave: Vec::new(),
            field: [None; SLOTS],
            traps: [None; MAIN],
            ground: None,
            spent: vec![],
            banished: vec![],
            high: vec![],
            overlay: std::array::from_fn(|_| Vec::new()),
            locked: false,
            pendulum: false,
            cross_draw: false,
        }
    }
    fn used(&self, id: Id, which: u8) -> bool {
        self.spent.contains(&(id, which))
    }
    fn claim(&mut self, id: Id, which: u8) -> bool {
        if self.used(id, which) {
            false
        } else {
            self.spent.push((id, which));
            true
        }
    }
    fn grant_normal(&mut self) {
        if !self.bonus {
            self.normal += 1;
            self.bonus = true
        }
    }
    fn units(&self) -> impl Iterator<Item = (usize, Unit)> + '_ {
        self.field
            .iter()
            .enumerate()
            .filter_map(|(i, u)| u.map(|u| (i, u)))
    }
}

#[derive(Clone, Debug)]
#[cfg_attr(test, derive(PartialEq, Eq))]
struct Reply {
    side: Seat,
    piece: Piece,
    slot: i32,
}
#[derive(Clone, Debug)]
#[cfg_attr(test, derive(PartialEq, Eq))]
struct Intent {
    act: Action,
    piece: Piece,
    target: Option<Piece>,
    // Last link observed to make this exact target (or attacking copy) invalid.
    lost_by: usize,
    actor: Seat,
    replies: Vec<Reply>,
    materials: Vec<Piece>,
    offerings: Vec<Offering>,
    boost: i32,
}
impl Intent {
    fn current(&self) -> (Seat, Piece) {
        self.replies
            .last()
            .map(|r| (r.side, r.piece))
            .unwrap_or((self.actor, self.piece))
    }
    // Only positions of cards already in play are public. Do not reveal an index
    // into the opponent’s hand/reserve, including the host of a Ritual.
    fn public_source(&self) -> i32 {
        match self.act.verb {
            Verb::Attack | Verb::Open => self.act.from,
            Verb::Merge | Verb::Ritual if self.act.reserve => self.act.via,
            _ => HIDDEN,
        }
    }
    fn window(&self) -> Window {
        if !self.replies.is_empty() {
            Window::Reply
        } else {
            match self.act.verb {
                Verb::Attack => Window::Attack,
                Verb::Cast | Verb::Open | Verb::Ritual | Verb::Merge => Window::Cast,
                _ => Window::Entry,
            }
        }
    }
}
#[derive(Clone, Debug)]
#[cfg_attr(test, derive(PartialEq, Eq))]
struct Rng(u64);
impl Rng {
    fn next(&mut self) -> u64 {
        self.0 = self.0.wrapping_add(0x9e3779b97f4a7c15);
        let mut z = self.0;
        z = (z ^ (z >> 30)).wrapping_mul(0xbf58476d1ce4e5b9);
        z = (z ^ (z >> 27)).wrapping_mul(0x94d049bb133111eb);
        z ^ (z >> 31)
    }
    fn roll(&mut self, num: u64) -> i32 {
        ((self.next() as u128 * num as u128) >> 64) as i32 + 1
    }
    fn shuffle<T>(&mut self, d: &mut [T]) {
        for i in (1..d.len()).rev() {
            let j = self.roll((i + 1) as u64) as usize - 1;
            d.swap(i, j);
        }
    }
}

#[derive(Clone, Debug, PartialEq, Eq, Serialize, Deserialize)]
pub struct Replay {
    pub version: u32,
    pub decks: [Deck; 2],
    pub seed: u64,
    pub first: Seat,
    pub moves: Vec<Action>,
}
impl Replay {
    /// Offline review and the room worker must agree on replay limits.
    pub const MAX_MOVES: usize = 3_000;
}

#[derive(Clone, Debug)]
#[cfg_attr(test, derive(PartialEq, Eq))]
pub struct Game {
    p: [Player; 2],
    turn: u32,
    active: Seat,
    phase: Phase,
    rng: Rng,
    intent: Option<Intent>,
    winner: i32,
    reason: String,
    events: Vec<Cue>,
    resolution: Vec<ResolvedLink>,
    tape: Replay,
    pendulum_open: bool,
}
impl Game {
    pub fn start(decks: [Deck; 2], seed: u64, first: Seat) -> Result<Self, String> {
        Self::deal(decks, seed, first, false)
    }
    fn deal(mut decks: [Deck; 2], seed: u64, first: Seat, saved: bool) -> Result<Self, String> {
        if first > 1 {
            return Err("Vị trí người chơi không hợp lệ.".into());
        }
        for deck in &mut decks {
            catalog().prepare_deck(deck, saved)?
        }
        let mut rng = Rng(seed);
        let p = [
            Player::new(&decks[0], &mut rng),
            Player::new(&decks[1], &mut rng),
        ];

        let tape = Replay {
            version: RULESET,
            decks,
            seed,
            first,
            moves: vec![],
        };
        let mut game = Self {
            p,
            turn: 1,
            active: first,
            phase: Phase::Main,
            rng,
            intent: None,
            winner: -2,
            reason: String::new(),
            events: vec![],
            resolution: vec![],
            pendulum_open: false,
            tape,
        };
        game.draw_for_turn();
        game.check();
        Ok(game)
    }
    pub fn preset(home: &str, away: &str, seed: u64, first: Seat) -> Result<Self, String> {
        let get = |key: &str| {
            catalog()
                .preset(key)
                .cloned()
                .ok_or_else(|| format!("Không có bộ {key}"))
        };
        Self::start([get(home)?, get(away)?], seed, first)
    }
    pub fn tape(&self) -> &Replay {
        &self.tape
    }
    pub fn replay(tape: &Replay) -> Result<Self, String> {
        Self::replay_to(tape, tape.moves.len())
    }
    fn replay_to(tape: &Replay, step: usize) -> Result<Self, String> {
        if tape.version != RULESET {
            return Err("Bản ghi thuộc bộ luật khác.".into());
        }
        if tape.moves.len() > Replay::MAX_MOVES {
            return Err("Bản ghi vượt giới hạn 3.000 nước.".into());
        }
        if step > tape.moves.len() {
            return Err("Mốc xem lại không hợp lệ.".into());
        }
        let mut game = Self::deal(tape.decks.clone(), tape.seed, tape.first, true)?;
        for (n, &m) in tape.moves.iter().take(step).enumerate() {
            game.play(m).map_err(|e| format!("Bước {} • {e}", n + 1))?
        }
        Ok(game)
    }
    pub fn actor(&self) -> Seat {
        self.intent
            .as_ref()
            .map_or(self.active, |i| 1 - i.current().0)
    }
    pub fn over(&self) -> bool {
        self.winner != -2
    }
    pub fn winner(&self) -> i32 {
        self.winner
    }
    pub fn turn(&self) -> u32 {
        self.turn
    }
    pub fn active(&self) -> Seat {
        self.active
    }
    pub fn phase(&self) -> Phase {
        self.phase
    }
    pub fn revision(&self) -> usize {
        self.tape.moves.len()
    }
    pub fn events(&self) -> &[Cue] {
        &self.events
    }
    pub fn play(&mut self, act: Action) -> Result<(), String> {
        if !self.actions().contains(&act) {
            return Err("Nước đi không còn hợp lệ.".into());
        }
        self.tape.moves.push(act);
        self.events.clear();
        self.resolution.clear();
        self.commit(act);
        self.check();
        Ok(())
    }
    pub fn select(&mut self, revision: usize, index: usize) -> Result<(), String> {
        if self.revision() != revision {
            return Err("Lượt đã thay đổi.".into());
        }
        let act = *self.actions().get(index).ok_or("Không có nước đi này.")?;
        self.play(act)
    }
    fn stats(&self, s: Seat, i: usize) -> (i32, i32) {
        self.stats_with(s, i, |_, _, _| {})
    }

    // Rules queries use a no-op callback. Only a public view collects the contributions.
    fn stats_with(&self, s: Seat, i: usize, mut record: impl FnMut(i32, i32, i32)) -> (i32, i32) {
        let p = &self.p[s];
        let Some(u) = p.field[i] else { return (0, 0) };
        if u.hidden {
            return (0, 0);
        }
        let card = u.piece.card();
        let link = card.is_link();
        let (mut atk, mut def) = u.base();
        atk += u.atk + u.boost;
        def += u.def;
        // Accumulated changes (including a stat swap) no longer identify their sources.
        record(-1, atk - card.atk, if link { 0 } else { def - card.def });
        let mut add = |source: Piece, a: i32, d: i32| {
            atk += a;
            def += d;
            record(source.id as i32, a, if link { 0 } else { d });
        };
        if u.focus != 0 {
            add(u.piece, u.focus, 0);
        }
        let mut allies = 0;
        let mut pact = false;
        let mut guest = false;
        for (j, other) in p.units() {
            if j == i || other.hidden {
                continue;
            }
            allies += 1;
            if other.skill() == Skill::Rally {
                add(other.piece, 300, 0)
            }
            if other.piece.card().related(card) {
                pact = true;
                guest |= other.piece.card().family != card.family;
                if other.route() == Route::Leader {
                    add(other.piece, 300, 0)
                }
            }
            if other.piece.card().is_link()
                && !other.muted
                && Self::points(s, j, i, other.piece.card())
            {
                add(other.piece, 300, 0)
            }
        }
        if let Some(ground) = p.ground.filter(|c| c.card().related(card)) {
            add(ground, 300, 0)
        }
        for support in p.traps.iter().flatten().filter(|t| t.face) {
            let c = support.piece.card();
            if c.style == "equip" && support.bound == i as i32 {
                add(support.piece, 350, 0)
            }
            if c.style == "continuous" && c.related(card) {
                add(support.piece, 0, 250)
            }
        }
        let back = p.traps.iter().flatten().count() as i32;
        match u.route() {
            Route::Cross if guest => add(u.piece, 500, 500),
            Route::Cover if back > 0 => add(u.piece, 0, 500),
            Route::Backbeat => add(u.piece, 250 * back.min(3), 0),
            Route::Rival if self.p[1 - s].units().count() > p.units().count() => {
                add(u.piece, 500, 0)
            }
            Route::Kin if pact => add(u.piece, 300, 0),
            Route::Finish if self.p[1 - s].lp <= 3000 => add(u.piece, 400, 0),
            _ => {}
        }
        match u.skill() {
            Skill::Squad => add(u.piece, allies * 300, 0),
            Skill::Comeback if p.lp < self.p[1 - s].lp => add(u.piece, 700, 0),
            Skill::Solo if allies == 0 => add(u.piece, 500, 0),
            Skill::Pact if pact => add(u.piece, 500, 500),
            Skill::Trend => add(u.piece, p.hand.len().min(5) as i32 * 200, 0),
            Skill::Double if u.attacks == 1 && s == self.active && self.phase == Phase::Battle => {
                add(u.piece, -600, 0)
            }
            _ => {}
        }
        // Include the zero floor in the unassigned delta, never a Link DEF bonus.
        record(-1, -atk.min(0), if link { 0 } else { -def.min(0) });
        (atk.max(0), if link { 0 } else { def.max(0) })
    }
    fn strongest(&self, s: Seat) -> Option<usize> {
        self.p[s]
            .units()
            .filter(|(_, u)| !u.hidden)
            .max_by_key(|(i, _)| self.stats(s, *i).0)
            .map(|x| x.0)
    }
    fn vacant(&self, s: Seat) -> Option<usize> {
        self.p[s].field[..MAIN].iter().position(Option::is_none)
    }
}
