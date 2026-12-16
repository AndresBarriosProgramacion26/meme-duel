use super::*;
/// The card was already spent on a successful summon. A non-negative slot
/// denotes a public field position. A hand index is never sent to either seat.
#[derive(Clone, Debug, PartialEq, Eq, Serialize)]
pub struct Offering {
    pub id: i32,
    pub slot: i32,
}
#[derive(Clone, Debug, PartialEq, Eq, Serialize)]
pub struct Cue {
    #[serde(skip_serializing_if = "Vec::is_empty")]
    pub paid: Vec<Offering>,
    #[serde(skip_serializing_if = "Option::is_none")]
    pub entry: Option<Verb>,
    pub kind: &'static str,
    pub side: Seat,
    pub slot: i32,
    pub id: i32,
    pub n: i32,
    pub text: String,
    pub dest: Seat,
    pub target: i32,
}
impl Game {
    pub(super) fn put(
        &mut self,
        kind: &'static str,
        side: Seat,
        slot: i32,
        piece: Option<Piece>,
        n: i32,
        text: impl Into<String>,
    ) {
        self.events.push(Cue {
            paid: Vec::new(),
            entry: None,
            kind,
            side,
            slot,
            id: piece.map_or(-1, |x| x.id as i32),
            n,
            text: text.into(),
            dest: side,
            target: -1,
        })
    }
    pub(super) fn arrival(&mut self, entry: Verb, paid: Vec<Offering>) {
        let cue = self.events.last_mut().expect("placement has a cue");
        debug_assert!(matches!(cue.kind, "summon" | "extra"));
        cue.entry = Some(entry);
        cue.paid = paid;
    }
    pub(super) fn note(&mut self, kind: &'static str, side: Seat, text: impl Into<String>) {
        self.put(kind, side, -1, None, 0, text)
    }
    pub(super) fn points_to(&mut self, side: Seat, j: i32) {
        if let Some(e) = self.events.last_mut() {
            e.dest = side;
            e.target = j
        }
    }
}

/// -2 denotes an empty board slot, -1 a face-down card. Neither value indexes the library.
pub const EMPTY: i32 = -2;
pub const HIDDEN: i32 = -1;
#[derive(Clone, Debug, Serialize, PartialEq, Eq)]
pub struct Fighter {
    pub id: i32,
    pub atk: i32,
    pub def: i32,
    pub guard: bool,
    pub hidden: bool,
    pub used: bool,
    pub shield: bool,
    pub muted: bool,
    pub frozen: bool,
    pub overlay: Vec<i32>,
}
impl Fighter {
    pub fn empty(&self) -> bool {
        self.id == EMPTY
    }
    pub fn strength(&self) -> i32 {
        if self.id < 0 {
            1200
        } else if self.guard {
            self.def
        } else {
            self.atk
        }
    }
}
#[derive(Clone, Debug, Serialize, PartialEq, Eq)]
pub struct Support {
    pub id: i32,
    pub hidden: bool,
    pub exposed: bool,
    pub bound: i32,
}
#[derive(Clone, Debug, Serialize, PartialEq, Eq)]
pub struct SideView {
    pub lp: i32,
    pub deck: usize,
    pub normal: i32,
    pub hand: Vec<i32>,
    pub extra: Vec<i32>,
    pub grave: Vec<i32>,
    pub out: Vec<i32>,
    pub high: Vec<i32>,
    pub units: Vec<Fighter>,
    pub supports: Vec<Support>,
    pub ground: i32,
    pub locked: bool,
}
#[derive(Clone, Debug, Serialize, PartialEq, Eq)]
pub struct LinkView {
    pub side: Seat,
    pub id: i32,
    pub verb: Verb,
    pub from: i32,
    pub to: i32,
    /// A spell may target either side's equally numbered slot. Only disclose a side
    /// when there is a public destination, never a private hand index.
    pub target: i32,
}
#[derive(Clone, Debug, Serialize, PartialEq, Eq)]
pub struct View {
    pub rev: usize,
    pub turn: u32,
    pub phase: Phase,
    pub active: Seat,
    pub actor: Seat,
    pub pendulum: bool,
    pub winner: i32,
    pub reason: String,
    pub sides: [SideView; 2],
    pub chain: Vec<LinkView>,
    pub actions: Vec<Action>,
    pub cues: Vec<Cue>,
}

impl Game {
    fn perspective(&self, s: Seat, viewer: Seat) -> SideView {
        let p = &self.p[s];
        let own = s == viewer;
        let ids = |list: &[Piece], show: bool| {
            list.iter()
                .map(|pc| if show { pc.id as i32 } else { HIDDEN })
                .collect()
        };
        let units = p
            .field
            .iter()
            .enumerate()
            .map(|(i, v)| {
                let blank = Fighter {
                    id: EMPTY,
                    atk: 0,
                    def: 0,
                    guard: false,
                    hidden: false,
                    shield: false,
                    muted: false,
                    frozen: false,
                    used: false,
                    overlay: vec![],
                };
                let Some(u) = v else { return blank };
                if u.hidden && !own {
                    return Fighter {
                        id: HIDDEN,
                        guard: true,
                        hidden: true,
                        ..blank
                    };
                }
                let (atk, def) = if u.hidden { u.base() } else { self.stats(s, i) };
                Fighter {
                    id: u.piece.id as i32,
                    atk,
                    def,
                    guard: u.guard,
                    hidden: u.hidden,
                    shield: u.shield,
                    muted: u.muted,
                    frozen: u.rooted >= self.turn,
                    used: u.attacks >= if u.skill() == Skill::Double { 2 } else { 1 },
                    overlay: ids(&p.overlay[i], true),
                }
            })
            .collect();
        let supports = p
            .traps
            .iter()
            .map(|v| match v {
                Some(t) => Support {
                    id: if own || t.revealed || t.face {
                        t.piece.id as i32
                    } else {
                        HIDDEN
                    },
                    hidden: !t.face,
                    exposed: t.revealed && !t.face,
                    bound: t.bound,
                },
                None => Support {
                    id: EMPTY,
                    hidden: false,
                    exposed: false,
                    bound: -1,
                },
            })
            .collect();
        SideView {
            lp: p.lp,
            deck: p.deck.len(),
            normal: if self.active == s { p.normal as i32 } else { 0 },
            hand: ids(&p.hand, own),
            extra: ids(&p.extra, own),
            grave: ids(&p.grave, true),
            out: ids(&p.banished, true),
            high: ids(&p.high, true),
            units,
            supports,
            ground: p.ground.map_or(EMPTY, |pc| pc.id as i32),
            locked: p.locked,
        }
    }
    pub fn view(&self, viewer: Seat) -> View {
        let mut chain = Vec::new();
        if let Some(i) = &self.intent {
            let to = if i.piece.skill().aim() == Aim::Discard {
                HIDDEN
            } else {
                i.act.to
            };
            chain.push(LinkView {
                side: i.actor,
                id: i.piece.id as i32,
                verb: i.act.verb,
                from: i.public_source(),
                to,
                target: if to < 0 { HIDDEN } else { i.act.side as i32 },
            });
            for r in &i.replies {
                chain.push(LinkView {
                    side: r.side,
                    id: r.piece.id as i32,
                    verb: if r.slot < 0 {
                        Verb::Hand
                    } else {
                        Verb::Trigger
                    },
                    from: r.slot,
                    to: -1,
                    target: HIDDEN,
                })
            }
        }
        View {
            rev: self.revision(),
            turn: self.turn,
            phase: self.phase,
            active: self.active,
            actor: self.actor(),
            pendulum: self.pendulum_open,
            winner: self.winner,
            reason: self.reason.clone(),
            sides: [self.perspective(0, viewer), self.perspective(1, viewer)],
            chain,
            actions: if self.actor() == viewer {
                self.actions()
            } else {
                Vec::new()
            },
            cues: self.events.clone(),
        }
    }
}
