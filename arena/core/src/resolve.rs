use super::*;

/// Count printed pieces once, even across zones and while their skills are
/// muted. The catalog has exactly six Seal IDs. Use the same fixed-size
/// storage for adjudication and for a bot's limited view of its own cards.
pub(super) fn seal_count(
    hand: impl Iterator<Item = Id>,
    visible: impl Iterator<Item = Id>,
) -> (usize, usize) {
    let mut seen = [0; 6];
    let mut count = 0;
    let mut held = 0;
    for (id, in_hand) in hand
        .map(|id| (id, true))
        .chain(visible.map(|id| (id, false)))
    {
        if card(id).skill != Skill::Archive || seen[..count].contains(&id) {
            continue;
        }
        seen[count] = id;
        count += 1;
        held += usize::from(in_hand);
        if count == seen.len() {
            break;
        }
    }
    (held, count)
}

// Hand slots start after the seven field slots. Removing a spell or Ritual
// host must not shift bits that refer to the field or earlier hand cards.
fn without_hand_slot(mask: u64, index: usize) -> u64 {
    let lower = (1u64 << (SLOTS + index)) - 1;
    (mask & lower) | ((mask >> 1) & !lower)
}

impl Intent {
    // Probe a copy: a graveyard index may move, but the public declaration must not.
    fn target_valid(&self, game: &Game) -> bool {
        let mut act = self.act;
        game.refresh_target(self.actor, &mut act, self.piece, self.target)
    }
}

impl Game {
    pub(super) fn commit(&mut self, mut act: Action) {
        let s = self.actor();
        let i = act.from as usize;
        let j = act.to as usize;
        let p = &mut self.p[s];
        match act.verb {
            Verb::End => {
                if p.hand.len() > 6 {
                    self.phase = Phase::Discard;
                    self.note("phase", s, "Chọn lá bỏ xuống mộ để còn 6 lá trên tay")
                } else {
                    self.advance()
                }
            }
            Verb::Discard => {
                let pc = p.hand.remove(i);
                p.grave.push(pc);
                self.put(
                    "discard",
                    s,
                    -1,
                    Some(pc),
                    0,
                    format!("Bỏ • {}", pc.card().name),
                );
                if self.p[s].hand.len() <= 6 {
                    self.advance()
                }
            }
            Verb::Battle => {
                self.phase = Phase::Battle;
                self.note("phase", s, "Giao tranh")
            }
            Verb::Encore => {
                self.phase = Phase::Encore;
                self.note("phase", s, "Chính 2")
            }
            Verb::StopPendulum => {
                self.pendulum_open = false;
                self.note("phase", s, "Đóng lượt gọi Pendulum")
            }
            Verb::Turn | Verb::Flip => {
                let u = p.field[i].as_mut().unwrap();
                u.turned = true;
                u.guard = act.guard;
                u.hidden = false;
                let pc = u.piece;
                if act.verb == Verb::Flip {
                    self.put(
                        "flip",
                        s,
                        act.from,
                        Some(pc),
                        0,
                        format!("Lật • {}", pc.card().name),
                    );
                    self.on_entry(s, i, pc);
                    self.pair(s, pc);
                } else {
                    self.put(
                        "turncard",
                        s,
                        act.from,
                        Some(pc),
                        0,
                        if act.guard {
                            "Chuyển sang thủ"
                        } else {
                            "Chuyển sang công"
                        },
                    );
                }
            }
            Verb::Detach => {
                let pc = p.overlay[i].remove(j);
                p.grave.push(pc);
                let u = p.field[i].as_mut().unwrap();
                u.boost += 500;
                u.used = true;
                self.put(
                    "detach",
                    s,
                    act.from,
                    Some(pc),
                    500,
                    "Tháo 1 nguyên liệu • +500 công",
                );
            }
            Verb::Set | Verb::Scale => {
                let pc = p.hand.remove(i);
                let face = act.verb == Verb::Scale;
                p.traps[j] = Some(Trap {
                    piece: pc.moved(),
                    set_on: self.turn,
                    revealed: face,
                    face,
                    bound: -1,
                });
                if face {
                    self.put(
                        "scale",
                        s,
                        act.to,
                        Some(pc),
                        pc.card().scale,
                        format!("Thang {} • {}", pc.card().scale, pc.card().name),
                    )
                } else {
                    self.put("set", s, act.to, None, 0, "Úp 1 lá hỗ trợ")
                }
            }
            Verb::Trigger | Verb::Hand => {
                // Activating a targeted set card can itself remove the target.
                let was_valid = self.intent.as_ref().unwrap().target_valid(self);
                let p = &mut self.p[s];
                let hand = act.verb == Verb::Hand;
                let pc = if hand {
                    p.hand.remove(i)
                } else {
                    p.traps[i].take().unwrap().piece
                };
                let slot = if hand { -1 } else { act.from };
                if pc.card().kind == Kind::Spell {
                    p.claim(pc.id, 0);
                }
                self.pay_activation(s, pc.skill());
                self.put(
                    "trap",
                    s,
                    slot,
                    Some(pc),
                    0,
                    format!("Đáp trả • {}", pc.card().name),
                );
                let lost = was_valid && !self.intent.as_ref().unwrap().target_valid(self);
                let intent = self.intent.as_mut().unwrap();
                if lost {
                    intent.lost_by = intent.replies.len() + 2;
                }
                intent.replies.push(Reply {
                    side: s,
                    piece: pc,
                    slot,
                });
                self.continue_chain();
            }
            Verb::Pass => self.resolve_chain(true),
            _ => {
                let mut materials = Vec::new();
                let mut offerings = Vec::new();
                let mut boost = 0;
                let piece = match act.verb {
                    Verb::Attack => p.field[i].unwrap().piece,
                    Verb::Fuse => {
                        let pc = p.extra.remove(i);
                        (materials, boost, offerings) =
                            self.consume(s, act.material, pc.card().style == "xyz");
                        pc
                    }
                    Verb::Summon => {
                        let pc = p.hand.remove(i);
                        p.normal -= 1;
                        offerings = self.consume(s, act.material, false).2;
                        if act.guard && !self.over() {
                            let mut u = Unit::new(pc, true);
                            u.hidden = true;
                            self.p[s].field[j] = Some(u);
                            self.note_material_cost(s, &offerings);
                            self.put("setunit", s, act.to, None, 0, "Úp 1 quái ở thế thủ");
                            return;
                        }
                        pc
                    }
                    Verb::Special => {
                        if act.a >= 0 {
                            let cost = p.grave.remove(act.a as usize);
                            p.banished.push(cost);
                            self.note(
                                "cost",
                                s,
                                format!("Loại {} khỏi mộ để gọi đặc biệt.", cost.card().name),
                            );
                        }
                        let pc = self.p[s].hand.remove(i);
                        self.p[s].claim(pc.id, 1);
                        pc
                    }
                    Verb::Pendulum => {
                        self.pendulum_open = true;
                        p.pendulum = true;
                        if act.reserve {
                            p.high.remove(i)
                        } else {
                            p.hand.remove(i)
                        }
                    }
                    Verb::Ritual | Verb::Merge => {
                        let k = act.via as usize;
                        if act.reserve {
                            p.traps[k].take().unwrap().piece
                        } else {
                            act.material = without_hand_slot(act.material, k);
                            if act.verb == Verb::Ritual && i > k {
                                act.from -= 1
                            }
                            p.hand.remove(k)
                        }
                    }
                    Verb::Cast => p.hand.remove(i),
                    Verb::Open => p.traps[i].take().unwrap().piece,
                    _ => unreachable!(),
                };
                if piece.card().kind == Kind::Spell {
                    self.p[s].claim(piece.id, 0);
                    self.pay_activation(s, piece.skill());
                    if piece.skill() == Skill::Filter {
                        let k = if act.verb == Verb::Cast && j > i {
                            j - 1
                        } else {
                            j
                        };
                        let cost = self.p[s].hand.remove(k);
                        self.p[s].grave.push(cost);
                        self.put(
                            "discard",
                            s,
                            -1,
                            Some(cost),
                            0,
                            format!("Chi phí • bỏ {}", cost.card().name),
                        );
                    }
                }
                let target = self.selected_target(s, act, piece);
                self.intent = Some(Intent {
                    act,
                    piece,
                    target,
                    lost_by: 0,
                    actor: s,
                    replies: Vec::new(),
                    materials,
                    offerings,
                    boost,
                });
                self.continue_chain();
            }
        }
    }

    fn selected_target(&self, s: Seat, a: Action, pc: Piece) -> Option<Piece> {
        let k = a.to as usize;
        let p = &self.p[a.side];
        if a.verb == Verb::Attack && a.to >= 0 {
            return p.field[k].map(|u| u.piece);
        }
        if !matches!(a.verb, Verb::Open | Verb::Cast) {
            return None;
        }
        match pc.skill().aim() {
            Aim::Friend | Aim::Foe | Aim::WeakFoe | Aim::Change | Aim::AllyCost => {
                p.field[k].map(|u| u.piece)
            }
            Aim::Trap if a.to < 0 => None,
            Aim::Trap if k == MAIN => p.ground,
            Aim::Trap => p.traps[k].map(|t| t.piece),
            Aim::Small | Aim::Fallen | Aim::Support => self.p[s].grave.get(k).copied(),
            Aim::None | Aim::Discard => None,
        }
    }

    /// Reactions can remove a target or shift indices in its graveyard. Follow
    /// the selected physical copy. Costs are already paid and are not retested.
    fn refresh_target(&self, s: Seat, act: &mut Action, pc: Piece, target: Option<Piece>) -> bool {
        if act.verb == Verb::Attack {
            let Some(attacker) = self.p[s].field[act.from as usize] else {
                return false;
            };
            if attacker.piece != pc || attacker.hidden || attacker.guard {
                return false;
            }
            if attacker.attacks > 0 && attacker.skill() != Skill::Double {
                return false;
            }
        }
        let Some(target) = target else { return true };
        if matches!(pc.skill().aim(), Aim::Small | Aim::Fallen | Aim::Support) {
            let Some(k) = self.p[s].grave.iter().position(|q| *q == target) else {
                return false;
            };
            act.to = k as i32;
            return pc.skill().aim() != Aim::Small || self.vacant(s).is_some();
        }
        if self.selected_target(s, *act, pc) != Some(target) {
            return false;
        }
        let j = act.to as usize;
        match pc.skill().aim() {
            Aim::Friend | Aim::AllyCost | Aim::Change | Aim::Foe | Aim::WeakFoe => {
                let Some(u) = self.p[act.side].field[j] else {
                    return false;
                };
                !u.hidden
                    && (act.side == s || u.skill() != Skill::Ghost)
                    && (pc.skill().aim() != Aim::WeakFoe || self.stats(act.side, j).0 <= 2000)
            }
            _ => true,
        }
    }

    fn continue_chain(&mut self) {
        let i = self.intent.as_ref().unwrap();
        if self.over() || self.responses(i).is_empty() {
            self.resolve_chain(false)
        } else if i.replies.is_empty() {
            let text = match i.window() {
                Window::Attack => "Tuyên bố đánh",
                Window::Cast => "Dùng phép",
                _ => "Chuẩn bị gọi",
            };
            self.put(
                "offer",
                i.actor,
                i.public_source(),
                Some(i.piece),
                0,
                format!("{text} • {}", i.piece.card().name),
            );
        }
    }

    fn note_cancel(&mut self, s: Seat, piece: Piece, outcome: &str) {
        let reason = match outcome {
            "lost" => "Mất mục tiêu",
            "negated" => "Bị chặn",
            "ended" => "Chưa xử lý",
            _ => unreachable!("only unprocessed or stopped links emit cancel cues"),
        };
        self.put(
            "cancel",
            s,
            -1,
            Some(piece),
            0,
            format!("{reason} • {}", piece.card().name),
        );
    }

    fn resolve_chain(&mut self, passed: bool) {
        let mut intent = self.intent.take().unwrap();
        // A lone action with no response window never appeared as a public chain.
        // Snapshot before retargeting, including the final reply that closed it.
        if passed || !intent.replies.is_empty() {
            self.resolution
                .extend(intent.public_links().map(|link| ResolvedLink {
                    link,
                    outcome: "ended",
                    cause: 0,
                }));
        }
        let s = intent.actor;
        let i = intent.act.from as usize;
        let j = intent.act.to as usize;
        let mut cancelled = false;
        let mut lost_attack = false;
        let mut shrink = false;
        let replies = std::mem::take(&mut intent.replies);
        for (index, reply) in replies.into_iter().enumerate().rev() {
            let Reply {
                side: r,
                piece: trap,
                slot,
            } = reply;
            // The declaration is link 1. Repeated prints still occupy distinct links.
            let number = index + 2;
            let sk = trap.skill();
            // A failed mandatory draw ends the duel immediately. Cards already
            // committed to this chain still need a zone, but no more effects fire.
            if self.over() {
                self.p[r].grave.push(trap);
                continue;
            }
            if cancelled {
                let item = &mut self.resolution[number - 1];
                let outcome = "negated";
                item.outcome = outcome;
                item.cause = number + 1;
                self.p[r].grave.push(trap);
                self.note_cancel(r, trap, outcome);
                cancelled = false;
                continue;
            }
            self.resolution[number - 1].outcome = "applied";
            let was_valid = intent.target_valid(self);
            if trap.card().kind == Kind::Spell {
                let (side, target) = if sk.aim() == Aim::Friend {
                    (r, j)
                } else {
                    (s, i)
                };
                self.spell(r, trap, Action::new(Verb::Open, r).to(side, target));
                cancelled = self.p[s].field[i].is_none_or(|u| u.guard || u.hidden)
                    || (intent.act.to >= 0 && self.p[r].field[j].is_none());
                // A quick spell can invalidate the attack without negating it.
                lost_attack = cancelled;
            } else {
                cancelled = !matches!(sk, Skill::Clap | Skill::Surprise | Skill::Shrink);
                match sk {
                    Skill::Nope | Skill::Parry => self.draw(r),
                    Skill::Deny | Skill::Counter | Skill::Silence | Skill::Intercept => {}
                    Skill::Clap => {
                        self.heal(r, 700);
                        self.draw(r)
                    }
                    Skill::Surprise => {
                        self.damage(s, 600);
                        self.draw(r)
                    }
                    Skill::Shrink => shrink = true,
                    Skill::Reflect => self.damage(s, (self.stats(s, i).0 / 2).min(1200)),
                    Skill::Snare => self.freeze(s, i, self.turn + 2, true),
                    Skill::Kick => self.bounce(s, i),
                    Skill::Ambush => {
                        if self.stats(s, i).0 <= 2100 {
                            self.break_unit(s, i);
                        }
                    }
                    Skill::Rescue => self.revive_last(r, 1700),
                    Skill::Troll => {
                        self.phase = Phase::Encore;
                        self.note("phase", s, "Pha giao tranh kết thúc sớm")
                    }
                    _ => unreachable!("not a trap"),
                }
            }
            self.after_support(r, trap, slot, -1);
            if was_valid && !intent.target_valid(self) {
                intent.lost_by = number;
            }
        }
        let Intent {
            mut act,
            piece,
            target,
            lost_by,
            materials,
            offerings,
            boost,
            ..
        } = intent;
        let over = self.over();
        let fallen = self.p.iter().any(|p| p.lp <= 0);
        let invalid = !cancelled && !over && !self.refresh_target(s, &mut act, piece, target);
        let (outcome, cause) = if over {
            ("ended", 0)
        } else if lost_attack || invalid {
            ("lost", lost_by)
        } else if cancelled {
            ("negated", 2)
        } else if fallen {
            ("ended", 0)
        } else {
            ("applied", 0)
        };
        if let Some(root) = self.resolution.first_mut() {
            (root.outcome, root.cause) = (outcome, cause);
        }
        if cancelled || invalid || over || fallen {
            if act.verb != Verb::Attack {
                self.p[s].grave.push(piece);
                self.p[s].grave.extend(materials);
            }
            if self.over() {
                return;
            }
            if act.verb == Verb::Attack {
                if let Some(u) = self.p[s].field[i].as_mut().filter(|u| u.piece == piece) {
                    u.attacks += 1
                }
            } else if matches!(act.verb, Verb::Summon | Verb::Fuse) {
                self.note_material_cost(s, &offerings);
            }
            self.note_cancel(s, piece, outcome);
            return;
        }
        match act.verb {
            Verb::Attack => self.attack(s, i, act.to),
            Verb::Cast | Verb::Open => {
                let dest = if piece.skill().aim() == Aim::Discard {
                    HIDDEN
                } else {
                    act.to
                };
                self.put(
                    "spell",
                    s,
                    dest,
                    Some(piece),
                    0,
                    format!("Phép • {}", piece.card().name),
                );
                self.points_to(act.side, dest);
                self.spell(s, piece, act);
                self.after_support(
                    s,
                    piece,
                    if act.verb == Verb::Open { act.from } else { -1 },
                    act.to,
                );
            }
            Verb::Ritual | Verb::Merge => {
                let ritual = act.verb == Verb::Ritual;
                self.put(
                    "spell",
                    s,
                    -1,
                    Some(piece),
                    0,
                    format!("Phép • {}", piece.card().name),
                );
                let (pc, mask) = if ritual {
                    let pc = self.p[s].hand.remove(i);
                    (pc, without_hand_slot(act.material, i))
                } else {
                    (self.p[s].extra.remove(i), act.material)
                };
                let (_, added, paid) = self.consume(s, mask, false);
                let buff = if ritual { 0 } else { added };
                if self.over() {
                    self.p[s].grave.extend([pc, piece]);
                    return;
                }
                self.place(s, j, pc, act.guard);
                self.arrival(act.verb, paid);
                self.unit(s, j).atk += buff;
                self.after_support(s, piece, -1, -1);
                self.on_entry(s, j, pc);
            }
            Verb::Fuse | Verb::Summon | Verb::Special | Verb::Pendulum => {
                self.p[s].overlay[j] = materials;
                self.place(
                    s,
                    j,
                    piece,
                    (act.guard || shrink) && !piece.card().is_link(),
                );
                self.arrival(act.verb, offerings);
                self.unit(s, j).atk += boost;
                if shrink {
                    let u = self.unit(s, j);
                    u.muted = true;
                    u.atk -= 500;
                    self.note("down", s, "Mất hào quang • −500 công")
                } else {
                    self.on_entry(s, j, piece);
                    if act.verb == Verb::Summon {
                        self.pair(s, piece)
                    }
                }
            }
            _ => unreachable!(),
        }
    }

    fn pair(&mut self, s: Seat, pc: Piece) {
        if self.over() || pc.card().route != Route::Pair {
            return;
        }
        if let (Some(j), Some(k)) = (
            self.vacant(s),
            self.p[s].hand.iter().position(|q| {
                q.id != pc.id
                    && q.card().is_main_unit()
                    && q.card().level <= 4
                    && pc.card().related(q.card())
            }),
        ) {
            let partner = self.p[s].hand.remove(k);
            self.place(s, j, partner, true);
        }
    }

    fn after_support(&mut self, s: Seat, pc: Piece, slot: i32, bound: i32) {
        let c = pc.card();
        let ally = |other: &Card| c.related(other);
        let eligible = self.p[s]
            .units()
            .any(|(_, u)| !u.hidden && ally(u.piece.card()));
        if eligible && !self.over() {
            match c.route {
                Route::Crowd => {
                    for u in self.p[s]
                        .field
                        .iter_mut()
                        .flatten()
                        .filter(|u| !u.hidden && ally(u.piece.card()))
                    {
                        u.boost += 300
                    }
                }
                Route::Sip => self.heal(s, 500),
                Route::Sting => self.damage(1 - s, 300),
                Route::PassOn => {
                    if let Some(k) = self.p[s].grave.iter().rposition(|q| {
                        q.card().is_main_unit() && q.card().level <= 3 && ally(q.card())
                    }) {
                        self.reclaim(s, k)
                    }
                }
                Route::CrossDraw if !self.p[s].cross_draw => {
                    let guest = self.p[s].units().any(|(_, u)| {
                        !u.hidden && ally(u.piece.card()) && u.piece.card().family != c.family
                    });
                    if guest {
                        self.p[s].cross_draw = true;
                        self.draw(s)
                    }
                }
                _ => {}
            }
        }
        if c.style == "field" {
            if let Some(old) = self.p[s].ground.replace(pc) {
                self.p[s].grave.push(old)
            }
        } else if c.supply() {
            let k = if slot >= 0 {
                Some(slot as usize)
            } else {
                self.p[s].traps.iter().position(Option::is_none)
            };
            if let Some(k) = k {
                self.p[s].traps[k] = Some(Trap {
                    piece: pc,
                    set_on: self.turn,
                    revealed: true,
                    face: true,
                    bound: if c.style == "equip" { bound } else { -1 },
                })
            } else {
                self.p[s].grave.push(pc)
            }
        } else {
            self.p[s].grave.push(pc)
        }
    }

    fn bury_or_reserve(&mut self, s: Seat, pc: Piece) {
        if pc.card().scale > 0 {
            self.p[s].high.push(pc)
        } else {
            self.p[s].grave.push(pc)
        }
    }

    fn detach_unit(&mut self, s: Seat, j: usize) -> Option<Unit> {
        let u = self.p[s].field[j].take()?;
        let p = &mut self.p[s];
        p.grave.append(&mut p.overlay[j]);
        self.unbind(s, j);
        Some(u)
    }
    fn unbind(&mut self, s: Seat, j: usize) {
        let p = &mut self.p[s];
        for slot in &mut p.traps {
            if slot.is_some_and(|t| t.face && t.bound == j as i32) {
                p.grave.push(slot.take().unwrap().piece);
            }
        }
    }

    // Without a public arrival, show only the count of materials actually consumed.
    fn note_material_cost(&mut self, s: Seat, paid: &[Offering]) {
        let n = paid.len();
        if n > 0 {
            self.note("cost", s, format!("Đã dùng {n} nguyên liệu."));
        }
    }

    fn consume(&mut self, s: Seat, mask: u64, overlay: bool) -> (Vec<Piece>, i32, Vec<Offering>) {
        let mut spent = Vec::new();
        let mut materials = Vec::new();
        let mut boost = 0;
        let mut draws = 0;
        // Pay in descending hand order; a new draw cannot substitute a material.
        for k in (0..64).rev().filter(|i| mask & (1 << i) != 0) {
            if k >= SLOTS {
                let pc = self.p[s].hand.remove(k - SLOTS);
                spent.push(Offering {
                    id: pc.id as i32,
                    slot: HIDDEN,
                });
                self.p[s].grave.push(pc);
            } else {
                let u = self.detach_unit(s, k).unwrap();
                spent.push(Offering {
                    id: u.piece.id as i32,
                    slot: k as i32,
                });
                match u.route() {
                    Route::Memo if self.p[s].claim(u.piece.id, 2) => draws += 1,
                    Route::BoostHost => boost += 300,
                    _ => {}
                }
                if overlay {
                    materials.push(u.piece)
                } else {
                    self.bury_or_reserve(s, u.piece)
                }
            }
        }
        for _ in 0..draws {
            self.draw(s)
        }
        // Sorting hand cards by print ID avoids exposing the order of cards
        // that were private when the player declared a spell.
        spent.sort_unstable_by_key(|a| (a.slot < 0, a.slot, a.id));
        (materials, boost, spent)
    }

    fn advance(&mut self) {
        for p in &mut self.p {
            p.locked = false;
            p.spent.clear();
            p.cross_draw = false;
            for u in p.field.iter_mut().flatten() {
                u.boost = 0;
                u.muted = false;
                u.pierce = false;
            }
        }
        if self.turn >= MAX_TURNS {
            let a = self.p[0].lp;
            let b = self.p[1].lp;
            self.finish(
                if a > b {
                    0
                } else if a < b {
                    1
                } else {
                    -1
                },
                "Hết 60 lượt • So LP",
            );
            return;
        }
        self.active = 1 - self.active;
        let s = self.active;
        self.turn += 1;
        self.phase = Phase::Main;
        let p = &mut self.p[s];
        p.normal = 1;
        p.bonus = false;
        p.pendulum = false;
        for u in p.field.iter_mut().flatten() {
            u.attacks = 0;
            u.turned = false;
            u.used = false;
            if u.skill() == Skill::Focus {
                u.focus = (u.focus + 250).min(1000)
            }
        }
        self.draw_for_turn();
    }

    pub(super) fn draw_for_turn(&mut self) {
        let s = self.active;
        if self.turn == 1 {
            self.note("turn", s, "Lượt mở màn • Rút 1 lá, chưa được tấn công")
        } else {
            self.note("turn", s, format!("Lượt {} • Rút bài", self.turn))
        }
        self.draw(s);
        if !self.over() {
            self.note("standby", s, "Chờ • Xử lý đầu lượt");
            self.note("phase", s, "Chính 1")
        }
    }

    fn finish(&mut self, w: i32, why: &str) {
        if self.over() {
            return;
        }
        self.winner = w;
        self.reason = why.into();
        self.note("finish", w.max(0) as usize, why);
    }
    pub(super) fn check(&mut self) {
        if self.over() {
            return;
        }
        let fallen = [self.p[0].lp <= 0, self.p[1].lp <= 0];
        if fallen[0] || fallen[1] {
            self.finish(
                if fallen[0] && fallen[1] {
                    -1
                } else {
                    fallen[0] as i32
                },
                "LP về 0",
            );
            return;
        }
        if self.intent.is_some() {
            return;
        }
        for s in [self.active, 1 - self.active] {
            let p = &self.p[s];
            let (_, found) = seal_count(
                p.hand.iter().map(|pc| pc.id),
                p.units()
                    .filter(|(_, u)| !u.hidden)
                    .map(|(_, u)| u.piece.id),
            );
            if found == 6 {
                self.finish(s as i32, "Đủ 6 mảnh Phong Ấn");
                return;
            }
        }
    }

    fn damage(&mut self, s: Seat, n: i32) {
        self.lose_lp(s, n, |value| format!("−{value} LP"))
    }
    fn pay_activation(&mut self, s: Seat, skill: Skill) {
        self.lose_lp(s, skill.activation_cost(), |value| {
            format!("Trả {value} LP")
        })
    }
    fn lose_lp(&mut self, s: Seat, n: i32, label: impl FnOnce(i32) -> String) {
        let value = n.max(0).min(self.p[s].lp);
        if value == 0 {
            return;
        }
        self.p[s].lp -= value;
        self.put("damage", s, -1, None, value, label(value))
    }
    fn heal(&mut self, s: Seat, n: i32) {
        let value = n.clamp(0, LIFE - self.p[s].lp);
        if value == 0 || self.p[s].lp == 0 {
            return;
        }
        self.p[s].lp += value;
        self.put("heal", s, -1, None, value, format!("+{value} LP"))
    }
    fn draw(&mut self, s: Seat) {
        if self.over() || self.p.iter().any(|p| p.lp == 0) {
            return;
        }
        if let Some(piece) = self.p[s].deck.pop() {
            self.p[s].hand.push(piece);
            self.note("draw", s, "Rút một lá");
        } else {
            self.finish((1 - s) as i32, "Cạn bộ khi rút bài")
        }
    }
    fn seek(&mut self, s: Seat, test: impl Fn(&Card) -> bool) -> bool {
        let p = &mut self.p[s];
        if let Some(i) = p.deck.iter().rposition(|v| test(v.card())) {
            let c = p.deck.remove(i);
            p.hand.push(c);
            self.note("draw", s, "Tìm được một lá trong bộ");
            true
        } else {
            false
        }
    }
    fn reclaim(&mut self, s: Seat, i: usize) {
        let p = &mut self.p[s];
        let piece = p.grave.remove(i).moved();
        if piece.card().extra {
            p.extra.push(piece)
        } else {
            p.hand.push(piece)
        }
        self.put(
            "return",
            s,
            -1,
            Some(piece),
            0,
            format!("Lấy lại • {}", piece.card().name),
        );
    }
    fn place(&mut self, s: Seat, j: usize, piece: Piece, guard: bool) {
        debug_assert!(self.p[s].field[j].is_none());
        debug_assert!(j < MAIN || self.p[1 - s].field[j].is_none());
        self.p[s].field[j] = Some(Unit::new(piece, guard));
        let c = piece.card();
        self.put(
            if c.extra { "extra" } else { "summon" },
            s,
            j as i32,
            Some(piece),
            0,
            format!("Triệu hồi • {}", c.name),
        );
    }
    fn revive_last(&mut self, s: Seat, cap: i32) {
        let Some(slot) = self.vacant(s) else { return };
        if let Some(i) = self.p[s]
            .grave
            .iter()
            .rposition(|p| p.card().is_main_unit() && p.card().atk <= cap)
        {
            let piece = self.p[s].grave.remove(i);
            self.place(s, slot, piece, true);
        }
    }
    fn freeze(&mut self, s: Seat, i: usize, until: u32, stance: bool) {
        if let Some(u) = &mut self.p[s].field[i] {
            u.rooted = u.rooted.max(until);
            if stance && !u.piece.card().is_link() {
                u.guard = true
            }
        }
    }
    fn bounce(&mut self, s: Seat, i: usize) {
        let Some(u) = self.detach_unit(s, i) else {
            return;
        };
        if u.piece.card().extra {
            self.p[s].extra.push(u.piece)
        } else {
            self.p[s].hand.push(u.piece)
        }
        self.put(
            "return",
            s,
            i as i32,
            Some(u.piece),
            0,
            format!("Rời sân • {}", u.piece.card().name),
        );
    }
    /// Separate moving a defeated card from death effects. In an ATK tie, both
    /// participants leave together before either can pick a follow-up target.
    fn remove_defeated(&mut self, s: Seat, i: usize) -> Option<Unit> {
        let mut u = self.p[s].field[i]?;
        let c = u.piece.card();
        if u.shield {
            u.shield = false;
            self.p[s].field[i] = Some(u);
            self.put(
                "shield",
                s,
                i as i32,
                Some(u.piece),
                0,
                format!("Vỡ khiên • {}", c.name),
            );
            return None;
        }
        self.detach_unit(s, i);
        self.put(
            "break",
            s,
            i as i32,
            Some(u.piece),
            0,
            format!("Bị phá • {}", c.name),
        );
        if u.skill() == Skill::Repost && !u.piece.returned {
            u.piece.returned = true;
            if c.extra {
                self.p[s].extra.push(u.piece)
            } else {
                self.p[s].hand.push(u.piece)
            }
            self.note("return", s, "Đăng lại • Chỉ một lần trên mỗi bản");
        } else {
            self.bury_or_reserve(s, u.piece)
        }
        Some(u)
    }
    fn destroyed(&mut self, s: Seat, u: Unit) {
        if self.over() {
            return;
        }
        let c = u.piece.card();
        if u.route() == Route::Heritage && self.p[s].claim(u.piece.id, 3) {
            self.seek(s, |d| {
                d.is_main_unit() && d.level <= 4 && d.id != c.id && c.related(d)
            });
        }
        match u.skill() {
            Skill::Last => self.damage(1 - s, 700),
            Skill::Legacy => self.draw(s),
            Skill::Trade => {
                let target = self.p[1 - s]
                    .units()
                    .filter(|(_, other)| !other.hidden)
                    .map(|(j, _)| (j, self.stats(1 - s, j).0))
                    .filter(|(_, a)| *a <= 1800)
                    .max_by_key(|(_, a)| *a);
                if let Some((j, _)) = target {
                    self.break_unit(1 - s, j);
                }
            }
            _ => {}
        }
    }
    fn break_unit(&mut self, s: Seat, i: usize) -> bool {
        if self.over() {
            return false;
        }
        let Some(u) = self.remove_defeated(s, i) else {
            return false;
        };
        self.destroyed(s, u);
        true
    }
    fn pop(&mut self, s: Seat, i: usize) {
        if i == MAIN {
            if let Some(pc) = self.p[s].ground.take() {
                self.p[s].grave.push(pc);
                self.put("clean", s, MAIN as i32, Some(pc), 0, "Gỡ phép sân")
            }
            return;
        }
        if let Some(t) = self.p[s].traps[i].take() {
            self.bury_or_reserve(s, t.piece);
            self.put(
                "clean",
                s,
                i as i32,
                Some(t.piece),
                0,
                format!("Gỡ hỗ trợ • {}", t.piece.card().name),
            )
        }
    }
    fn reveal(&mut self, s: Seat) {
        for t in self.p[s].traps.iter_mut().flatten() {
            t.revealed = true
        }
        self.note("reveal", s, "Đã thấy các lá hỗ trợ đang úp");
    }

    fn on_entry(&mut self, s: Seat, i: usize, piece: Piece) {
        use Skill::*;
        let r = 1 - s;
        let c = piece.card();
        match c.skill {
            Draw => self.draw(s),
            Recruit => {
                self.seek(s, |x| {
                    x.is_main_unit() && x.level <= 4 && x.id != c.id && c.related(x)
                });
            }
            Scout => {
                self.seek(s, |x| x.kind != Kind::Monster);
            }
            Backup | Cache => {
                let monster = c.skill == Backup;
                if let Some(k) = self.p[s]
                    .grave
                    .iter()
                    .rposition(|v| (v.card().kind == Kind::Monster) == monster)
                {
                    self.reclaim(s, k);
                }
            }
            Signal => self.p[s].grant_normal(),
            Ward => self.unit(s, i).shield = true,
            Chill => {
                if let Some(j) = self.strongest(r) {
                    self.freeze(r, j, self.turn + 1, false)
                }
            }
            Burn => self.damage(r, 500),
            Heal => self.heal(s, 900),
            Highroll => {
                let n = self.rng.roll(6);
                self.note("roll", s, format!("Xúc xắc • {n}"));
                if n % 2 == 1 {
                    self.draw(s)
                } else {
                    self.unit(s, i).atk += 600
                }
            }
            Mute => self.p[r].locked = true,
            Reveal => {
                self.reveal(r);
                self.draw(s)
            }
            Pop => {
                if let Some(j) = self.p[r].traps.iter().position(Option::is_some) {
                    self.pop(r, j)
                } else {
                    self.damage(r, 300)
                }
            }
            Copy => {
                if let Some(j) = self.strongest(r) {
                    let difference = self.stats(r, j).0 - self.stats(s, i).0;
                    self.unit(s, i).atk += difference.max(0)
                }
            }
            Pivot => {
                let target = self.p[r]
                    .units()
                    .filter(|(_, u)| !u.hidden && !u.piece.card().is_link())
                    .max_by_key(|(j, _)| self.stats(r, *j).0);
                if let Some((j, _)) = target {
                    self.unit(r, j).guard ^= true
                }
            }
            Swarm => {
                if let (Some(k), Some(j)) = (
                    self.vacant(s),
                    self.p[s]
                        .deck
                        .iter()
                        .rposition(|v| v.card().is_main_unit() && v.card().atk <= 1200),
                ) {
                    let other = self.p[s].deck.remove(j);
                    self.place(s, k, other, true)
                }
            }
            Drain => {
                if let Some(j) = self.strongest(r) {
                    self.unit(r, j).atk -= 500
                }
            }
            Phoenix => self.revive_last(s, 1400),
            Swerve => {
                let target = self.p[r]
                    .units()
                    .filter(|(_, u)| !u.hidden)
                    .min_by_key(|(j, _)| self.stats(r, *j).0);
                if let Some((j, _)) = target {
                    self.bounce(r, j)
                }
            }
            Boast => {
                self.damage(s, 400);
                self.unit(s, i).atk += 800
            }
            Archive => {
                self.seek(s, |x| x.skill == Archive);
            }
            Plain | Rally | Squad | Viral | Guard | Ghost | Leech | Last | Legacy | Repost
            | Thorns | Double | Comeback | Triple | Focus | Pierce | Solo | Pact | Trade
            | Trend => {}
            _ => unreachable!("not a monster"),
        }
    }
    fn unit(&mut self, s: Seat, i: usize) -> &mut Unit {
        self.p[s].field[i].as_mut().expect("target validated")
    }

    fn spell(&mut self, s: Seat, piece: Piece, act: Action) {
        use Skill::*;
        let r = 1 - s;
        let t = act.side;
        let j = act.to as usize;
        let c = piece.card();
        match c.skill {
            Boost => self.unit(s, j).boost += 900,
            Charge => {
                let u = self.unit(s, j);
                u.atk += 450;
                u.def += 450
            }
            Team => {
                for u in self.p[s].field.iter_mut().flatten().filter(|u| !u.hidden) {
                    u.boost += 400
                }
            }
            Shell => self.unit(s, j).shield = true,
            HealUp => self.heal(s, 1400),
            Ping => self.damage(r, 700),
            Payback => self.damage(
                r,
                if self.p[s].lp < self.p[r].lp {
                    1000
                } else {
                    400
                },
            ),
            Filter => {
                self.draw(s);
                self.draw(s)
            }
            Eclipse => {
                let u = self.unit(r, j);
                u.guard = true;
                u.hidden = true;
                u.turned = true;
                self.unbind(r, j);
            }
            Exile => {
                let ex = self.detach_unit(r, j).unwrap();
                self.p[r].banished.push(ex.piece);
                self.put("exile", r, j as i32, Some(ex.piece), 0, "Loại khỏi ván");
            }
            Gather => {
                if !self.seek(s, |x| {
                    x.is_main_unit() && x.level <= 4 && (c.code == "TL-03" || c.related(x))
                }) {
                    self.draw(s)
                }
            }
            Collect => {
                if !self.seek(s, |x| x.kind != Kind::Monster) {
                    self.draw(s)
                }
            }
            Recover | Replay => self.reclaim(s, j),
            Raise => {
                let pc = self.p[s].grave.remove(j);
                self.place(s, self.vacant(s).unwrap(), pc, true);
            }
            Return => self.bounce(r, j),
            Erase => {
                self.break_unit(r, j);
            }
            Crash => {
                self.break_unit(s, j);
                if let Some(target) = self.strongest(r) {
                    self.break_unit(r, target);
                }
            }
            Block => {
                let u = self.unit(r, j);
                u.muted = true;
                u.boost -= 500;
            }
            Jam => self.freeze(r, j, self.turn + if r == self.active { 2 } else { 1 }, true),
            Swap => {
                let u = self.unit(t, j);
                u.flip ^= true;
                u.guard ^= true;
            }
            Clean if act.to < 0 => {
                debug_assert_eq!(c.code, "PN25");
            }
            Clean => {
                self.pop(r, j);
                self.draw(s)
            }
            Quiet => {
                self.p[r].locked = true;
                self.draw(s)
            }
            RevealAll => {
                self.reveal(r);
                self.draw(s)
            }
            Reload => {
                self.p[s].grant_normal();
                self.draw(s)
            }
            Gamble => {
                let high = self.rng.roll(2) == 2;
                self.note("roll", s, if high { "Mặt ngửa" } else { "Mặt sấp" });
                self.draw(s);
                if self.over() {
                    return;
                }
                if high {
                    self.draw(s)
                } else {
                    self.damage(s, 300)
                }
            }
            Revenge => {
                let u = self.unit(s, j);
                u.boost += 1200;
                u.pierce = true
            }
            Weak => {
                let u = self.unit(r, j);
                u.atk -= 700;
                u.def -= 700;
            }
            DrainLife => {
                self.damage(r, 450);
                self.heal(s, 450)
            }
            Wind => {
                self.bounce(s, j);
                self.draw(s)
            }
            Fresh => {
                let n = (self.p[s].hand.len() + 1).min(5);
                let mut moved = std::mem::take(&mut self.p[s].hand);
                moved.append(&mut self.p[s].deck);
                self.p[s].deck = moved;
                for _ in 0..n {
                    self.draw(s)
                }
            }
            Hype => {
                self.draw(s);
                if self.over() {
                    return;
                }
                for u in self.p[s].field.iter_mut().flatten() {
                    if !u.hidden && c.related(u.piece.card()) {
                        u.boost += 350
                    }
                }
            }
            _ => unreachable!("not a spell"),
        }
    }
    fn on_knockout(&mut self, s: Seat, i: usize) {
        if self.over() {
            return;
        }
        let Some(u) = self.p[s].field[i] else { return };
        if u.route() == Route::Salvage && self.p[s].claim(u.piece.id, 4) {
            if let Some(k) = self.p[s]
                .grave
                .iter()
                .rposition(|p| !p.card().is_monster() && p.card().related(u.piece.card()))
            {
                self.reclaim(s, k)
            }
        }
        if u.skill() == Skill::Viral {
            self.unit(s, i).atk += 500
        }
    }
    fn attack(&mut self, s: Seat, i: usize, to: i32) {
        let r = 1 - s;
        let u = self.p[s].field[i].unwrap();
        if !u.muted && u.piece.card().code == "PK16" && self.rng.roll(2) == 1 {
            let attacker = self.unit(s, i);
            attacker.attacks += 1;
            attacker.guard = true;
            self.note("roll", s, "Mặt sấp • Ngủ quên, đòn đánh ngừng");
            return;
        }
        let mut bonus = 0;
        if u.skill() == Skill::Triple {
            let heads = (0..3).filter(|_| self.rng.roll(2) == 2).count() as i32;
            bonus = heads * 250;
            self.note("roll", s, format!("{heads} mặt ngửa • +{bonus} công"));
        }
        let attack_cue = self.events.len();
        self.put("attack", s, i as i32, Some(u.piece), 0, "");
        self.points_to(r, to);
        let j = to as usize;
        if to >= 0 {
            if self.unit(r, j).hidden {
                let target = self.unit(r, j);
                target.hidden = false;
                let pc = target.piece;
                self.put(
                    "flip",
                    r,
                    j as i32,
                    Some(pc),
                    0,
                    format!("Lộ diện • {}", pc.card().name),
                );
            }
            if self.unit(r, j).skill() == Skill::Thorns {
                self.damage(s, 400)
            }
        }
        // LP- and formation-based modifiers see the latest state. Count the
        // attack only after applying the penalty for the second Double hit.
        let atk = self.stats(s, i).0 + bonus;
        self.unit(s, i).attacks += 1;
        self.events[attack_cue].n = atk;
        self.events[attack_cue].text = format!("{} • {atk} công", u.piece.card().name);
        if self.p[s].lp == 0 {
            return;
        }
        if to < 0 {
            self.damage(r, atk);
            if atk > 0 && u.skill() == Skill::Leech {
                self.heal(s, 600)
            }
            return;
        }
        let v = self.p[r].field[j].unwrap();
        let (a, d) = self.stats(r, j);
        let gap = atk - if v.guard { d } else { a };
        if gap > 0 {
            if !v.guard || u.pierces() {
                self.damage(r, gap);
                if u.skill() == Skill::Leech {
                    self.heal(s, 600)
                }
            }
            if self.break_unit(r, j) {
                self.on_knockout(s, i)
            }
        } else if gap < 0 {
            self.damage(s, -gap);
            if !v.guard && self.break_unit(s, i) {
                self.on_knockout(r, j)
            }
        } else if !v.guard && atk > 0 {
            let left = self.remove_defeated(s, i);
            let right = self.remove_defeated(r, j);
            if let Some(unit) = left {
                self.destroyed(s, unit)
            }
            if let Some(unit) = right {
                self.destroyed(r, unit)
            }
            if left.is_some() {
                self.on_knockout(r, j)
            }
            if right.is_some() {
                self.on_knockout(s, i)
            }
        } else {
            self.note("shield", r, "Hòa chỉ số • Không mất LP")
        }
    }
}
