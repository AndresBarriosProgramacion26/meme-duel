use super::*;

impl Game {
    /// The only place actions are generated. Bots, native clients and replays must use this list.
    pub fn actions(&self) -> Vec<Action> {
        if self.over() {
            return Vec::new();
        }
        if let Some(i) = self.intent.as_ref() {
            return self.responses(i);
        }
        let s = self.active;
        let p = &self.p[s];
        let mut out = Vec::new();
        let cmd = |v| Action::new(v, s);
        if self.phase == Phase::Discard {
            return (0..p.hand.len())
                .map(|h| cmd(Verb::Discard).from(h))
                .collect();
        }
        if self.pendulum_open {
            self.pendulum_actions(&mut out);
            out.push(cmd(Verb::StopPendulum));
            return out;
        }
        if self.phase == Phase::Battle {
            let q = &self.p[1 - s];
            let guard = q.units().any(|(_, u)| u.skill() == Skill::Guard);
            for (i, u) in p.units() {
                if u.guard
                    || u.rooted >= self.turn
                    || u.attacks >= if u.skill() == Skill::Double { 2 } else { 1 }
                {
                    continue;
                }
                let act = cmd(Verb::Attack).from(i);
                if q.units().next().is_none() {
                    out.push(Action { side: 1 - s, ..act });
                } else {
                    for (j, v) in q.units() {
                        if !guard || v.skill() == Skill::Guard {
                            out.push(act.to(1 - s, j))
                        }
                    }
                }
            }
            out.push(cmd(Verb::Encore));
        } else {
            for (i, u) in p.units() {
                if !u.turned && u.attacks == 0 && !u.piece.card().is_link() {
                    out.push(Action {
                        guard: !u.guard,
                        ..cmd(if u.hidden { Verb::Flip } else { Verb::Turn }).from(i)
                    })
                }
                if !u.hidden && !u.used && !u.muted && !p.overlay[i].is_empty() {
                    for k in 0..p.overlay[i].len() {
                        out.push(cmd(Verb::Detach).from(i).to(s, k))
                    }
                }
            }
            for (h, &piece) in p.hand.iter().enumerate() {
                let c = piece.card();
                if c.is_monster() {
                    self.normal_actions(h, c, &mut out);
                    if c.scale > 0 {
                        for i in [0, MAIN - 1] {
                            if p.traps[i].is_none() {
                                out.push(cmd(Verb::Scale).from(h).to(s, i))
                            }
                        }
                    }
                } else {
                    if c.kind == Kind::Spell
                        && (p.traps.iter().any(Option::is_none) || c.style == "field")
                    {
                        self.cast_list(piece, h, false, &mut out)
                    }
                    if c.style != "field" {
                        for (i, slot) in p.traps.iter().enumerate() {
                            if slot.is_none() {
                                out.push(cmd(Verb::Set).from(h).to(s, i))
                            }
                        }
                    }
                }
            }
            for (k, t) in p.traps.iter().enumerate() {
                let Some(t) = t else { continue };
                let pc = t.piece;
                if !t.face
                    && pc.card().kind == Kind::Spell
                    && !(t.set_on == self.turn && pc.card().style == "quickplay")
                {
                    self.cast_list(pc, k, true, &mut out);
                }
            }
            self.extra_actions(None, &mut out);
            self.pendulum_actions(&mut out);
            if self.phase == Phase::Main && self.turn > 1 {
                out.push(cmd(Verb::Battle))
            }
        }
        out.push(cmd(Verb::End));
        out
    }

    fn cast_list(&self, piece: Piece, h: usize, set: bool, out: &mut Vec<Action>) {
        if self.p[self.active].used(piece.id, 0) {
            return;
        }
        let base = Action::new(if set { Verb::Open } else { Verb::Cast }, self.active).from(h);
        match piece.skill() {
            Skill::Rite => self.ritual_actions(h, set, piece, out),
            Skill::Merge => self.extra_actions(Some((h, set)), out),
            Skill::Clean
                if piece.card().code == "PN25"
                    && self.p[1 - self.active].traps.iter().all(Option::is_none)
                    && self.p[1 - self.active].ground.is_none() =>
            {
                // A blank back row still permits the persistent Rickroll ward.
                // With no card to destroy this activation draws nothing.
                out.push(base);
            }
            sk => self.spell_targets(base, sk, out),
        }
    }
    fn spell_targets(&self, cast: Action, sk: Skill, out: &mut Vec<Action>) {
        let s = self.active;
        let p = &self.p[s];
        let q = &self.p[1 - s];
        if p.lp <= sk.activation_cost()
            || (sk == Skill::HealUp && p.lp >= LIFE)
            || (sk == Skill::Team && p.units().all(|(_, u)| u.hidden))
            || (sk == Skill::Crash && q.units().all(|(_, u)| u.hidden))
        {
            return;
        }
        let aim = sk.aim();
        match aim {
            Aim::None => out.push(cast),
            Aim::Friend | Aim::AllyCost | Aim::Change | Aim::Foe | Aim::WeakFoe => {
                if matches!(aim, Aim::Friend | Aim::AllyCost | Aim::Change) {
                    for (i, u) in p.units() {
                        if !u.hidden && !(sk == Skill::Swap && u.piece.card().is_link()) {
                            out.push(cast.to(s, i))
                        }
                    }
                }
                if matches!(aim, Aim::Foe | Aim::WeakFoe | Aim::Change) {
                    for (i, u) in q.units() {
                        if u.hidden
                            || u.skill() == Skill::Ghost
                            || (matches!(sk, Skill::Eclipse | Skill::Swap | Skill::Jam)
                                && u.piece.card().is_link())
                            || (aim == Aim::WeakFoe && self.stats(1 - s, i).0 > 2000)
                        {
                            continue;
                        }
                        out.push(cast.to(1 - s, i))
                    }
                }
            }
            Aim::Trap => {
                for (i, t) in q.traps.iter().enumerate() {
                    if t.is_some() {
                        out.push(cast.to(1 - s, i))
                    }
                    if i == 0 && q.ground.is_some() {
                        out.push(cast.to(1 - s, MAIN))
                    }
                }
            }
            Aim::Discard => {
                for i in 0..p.hand.len() {
                    if cast.verb == Verb::Open || i != cast.from as usize {
                        out.push(cast.to(s, i))
                    }
                }
            }
            Aim::Small | Aim::Fallen | Aim::Support => {
                for (i, c) in p.grave.iter().enumerate() {
                    let d = c.card();
                    let ok = match aim {
                        Aim::Small => d.is_main_unit() && d.atk <= 1700 && self.vacant(s).is_some(),
                        Aim::Fallen => d.kind == Kind::Monster,
                        _ => d.kind != Kind::Monster,
                    };
                    if ok {
                        out.push(cast.to(s, i))
                    }
                }
            }
        }
    }

    pub(super) fn responses(&self, intent: &Intent) -> Vec<Action> {
        let s = 1 - intent.current().0;
        let p = &self.p[s];
        let mut out = Vec::new();
        let window = intent.window();
        let speed = intent.current().1.card().speed;
        let valid = |piece: Piece| {
            let c = piece.card();
            let sk = c.skill;
            if speed > c.speed || (p.locked && c.kind == Kind::Trap) {
                return false;
            }
            if c.reacts_to_attack() {
                if window != Window::Attack || p.used(piece.id, 0) {
                    return false;
                }
                let u = self.p[1 - s].field[intent.act.from as usize].unwrap();
                return match c.skill.aim() {
                    Aim::Friend => {
                        intent.act.to >= 0
                            && p.field[intent.act.to as usize].is_some_and(|v| !v.hidden)
                    }
                    Aim::Foe => {
                        u.skill() != Skill::Ghost
                            && (!u.piece.card().is_link()
                                || !matches!(sk, Skill::Jam | Skill::Eclipse))
                    }
                    _ => false,
                };
            }
            if c.kind != Kind::Trap || p.lp <= sk.activation_cost() {
                return false;
            }
            if c.code == "Q6"
                && self.p[intent.actor]
                    .traps
                    .iter()
                    .flatten()
                    .any(|t| t.face && t.piece.card().code == "PN25")
            {
                return false;
            }
            if c.code == "PK14" && intent.act.verb == Verb::Ritual && window == Window::Cast {
                // Cancel the enabling spell. The pending host and its ingredients stay put.
                return true;
            }
            if sk == Skill::Intercept
                && !matches!(intent.act.verb, Verb::Special | Verb::Fuse | Verb::Pendulum)
            {
                return false;
            }
            match sk.window() {
                Window::Any => window != Window::Reply || sk == Skill::Silence,
                Window::Card => matches!(window, Window::Cast | Window::Entry),
                Window::Reply => matches!(window, Window::Cast | Window::Reply),
                Window::Cast => intent.current().1.card().kind == Kind::Spell,
                w => w == window,
            }
        };
        for (i, t) in p.traps.iter().enumerate() {
            let Some(t) = t else { continue };
            if !t.face && t.set_on != self.turn && valid(t.piece) {
                out.push(Action::new(Verb::Trigger, s).from(i))
            }
        }
        if s != self.active && p.units().next().is_none() {
            for (i, pc) in p.hand.iter().enumerate() {
                if pc.card().route == Route::Hand && valid(*pc) {
                    out.push(Action::new(Verb::Hand, s).from(i))
                }
            }
        }
        if !out.is_empty() {
            out.push(Action::new(Verb::Pass, s))
        }
        out
    }
}
