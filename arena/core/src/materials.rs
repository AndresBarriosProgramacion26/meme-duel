//! Material bit 0..6 is a field slot; bit 7+h is a hand card.
//! No repeated use of a single card, even when two copies have the same code.
use super::*;

pub fn slots(mask: u64) -> impl Iterator<Item = usize> {
    (0..64).filter(move |i| mask & (1u64 << i) != 0)
}
fn groups(pool: &[(usize, Piece)], min: usize, max: usize, mut emit: impl FnMut(u64)) {
    fn walk(
        pool: &[(usize, Piece)],
        mask: u64,
        n: usize,
        min: usize,
        max: usize,
        f: &mut impl FnMut(u64),
    ) {
        if n >= min {
            f(mask)
        }
        if n == max || n + pool.len() < min {
            return;
        }
        for (i, &(k, _)) in pool.iter().enumerate() {
            walk(&pool[i + 1..], mask | (1 << k), n + 1, min, max, f)
        }
    }
    walk(pool, 0, 0, min, max, &mut emit);
}

impl Game {
    pub(super) fn points(s: Seat, from: usize, to: usize, c: &Card) -> bool {
        let coord = |i: usize| {
            if i < MAIN {
                (if s == 0 { i as i32 } else { 4 - i as i32 }, 0)
            } else {
                let x = if i == 5 { 1 } else { 3 };
                (if s == 0 { x } else { 4 - x }, 1)
            }
        };
        let (a, b) = coord(from);
        let (x, y) = coord(to);
        let arrow = match (x - a, y - b) {
            (-1, 1) => "topLeft",
            (0, 1) => "top",
            (1, 1) => "topRight",
            (-1, 0) => "left",
            (1, 0) => "right",
            (-1, -1) => "bottomLeft",
            (0, -1) => "bottom",
            (1, -1) => "bottomRight",
            _ => return false,
        };
        c.arrows.iter().any(|a| a == arrow)
    }
    fn extra_slot(&self, s: Seat, j: usize, mask: u64, linked: bool) -> bool {
        let own = &self.p[s];
        let survives = |k: usize| mask & (1u64 << k) == 0 && own.field[k].is_some();
        if survives(j) {
            return false;
        }
        if j >= MAIN {
            return self.p[1 - s].field[j].is_none() && !(MAIN..SLOTS).any(survives);
        }
        !linked
            || own.units().any(|(i, u)| {
                survives(i) && u.piece.card().is_link() && Self::points(s, i, j, u.piece.card())
            })
    }
    pub(super) fn piece_at(&self, s: Seat, k: usize) -> Piece {
        if k < SLOTS {
            self.p[s].field[k].unwrap().piece
        } else {
            self.p[s].hand[k - SLOTS]
        }
    }
    pub(super) fn normal_actions(&self, h: usize, c: &Card, out: &mut Vec<Action>) {
        let s = self.active;
        let p = &self.p[s];
        if !c.is_main_unit() {
            return;
        }
        let base = Action::new(Verb::Summon, s).from(h);
        if p.normal > 0 {
            let n = c.tributes();
            let pool = p.units().map(|(i, u)| (i, u.piece)).collect::<Vec<_>>();
            groups(&pool, n, n, |material| {
                for (j, slot) in p.field[..MAIN].iter().enumerate() {
                    if slot.is_none() || material & (1 << j) != 0 {
                        let a = base.to(s, j);
                        for guard in [false, true] {
                            out.push(Action {
                                material,
                                guard,
                                ..a
                            })
                        }
                    }
                }
            });
        }
        if p.used(p.hand[h].id, 1) {
            return;
        }
        let mut add = |k: i32| {
            for (j, slot) in p.field[..MAIN].iter().enumerate() {
                if slot.is_none() {
                    for guard in [false, true] {
                        out.push(Action {
                            verb: Verb::Special,
                            a: k,
                            guard,
                            ..base.to(s, j)
                        })
                    }
                }
            }
        };
        match c.route {
            Route::Chase
                if p.units().next().is_none() && self.p[1 - s].units().next().is_some() =>
            {
                add(-1)
            }
            Route::Relay
                if p.units().any(|(_, u)| {
                    !u.hidden && c.id != u.piece.card().id && c.related(u.piece.card())
                }) =>
            {
                add(-1)
            }
            Route::Returnee => {
                for (i, pc) in p.grave.iter().enumerate() {
                    if pc.card().is_monster() && c.related(pc.card()) {
                        add(i as i32)
                    }
                }
            }
            _ => {}
        }
    }

    fn fits_extra(&self, c: &Card, mask: u64) -> bool {
        let s = self.active;
        let members = || slots(mask).map(|k| self.piece_at(s, k).card());
        match c.style.as_str() {
            "xyz" => members().all(|p| p.has_level() && p.level == c.level),
            "synchro" => {
                members().filter(|p| p.tuner).count() == 1
                    && members().all(Card::has_level)
                    && members().map(|p| p.level).sum::<i32>() == c.level
            }
            "fusion" => members().any(|p| c.related(p)),
            "link" => {
                let mut sum = 1u32;
                for m in members() {
                    sum = (sum << 1) | if m.is_link() { sum << m.level } else { 0 }
                }
                (sum & (1 << c.level) != 0) && (c.level > 1 || members().any(|m| m.related(c)))
            }
            _ => false,
        }
    }

    pub(super) fn extra_actions(&self, via: Option<(usize, bool)>, out: &mut Vec<Action>) {
        let s = self.active;
        let p = &self.p[s];
        let mut pool = p
            .units()
            .filter(|(_, u)| !u.hidden)
            .map(|(i, u)| (i, u.piece))
            .collect::<Vec<_>>();
        if via.is_some() {
            pool.extend(
                p.hand
                    .iter()
                    .copied()
                    .enumerate()
                    .filter(|(_, pc)| pc.card().is_monster())
                    .map(|(h, pc)| (SLOTS + h, pc)),
            );
        }
        if pool.is_empty() {
            return;
        }
        let mut offered = Vec::new();
        for (k, pc) in p.extra.iter().enumerate() {
            if offered.contains(&pc.id) {
                continue;
            }
            offered.push(pc.id);
            let c = pc.card();
            if via.is_some() && c.style != "fusion" {
                continue;
            }
            let mut base = Action::new(Verb::Fuse, s).from(k);
            if let Some((pos, set)) = via {
                base.verb = Verb::Merge;
                base.via = pos as i32;
                base.reserve = set
            }
            let (min, max) = match c.style.as_str() {
                "fusion" => (c.fusion_count(), c.fusion_count()),
                "xyz" => (c.materials, c.materials),
                "synchro" => (2, SLOTS),
                "link" => (c.materials, c.level as usize),
                _ => continue,
            };
            groups(&pool, min, max, |material| {
                if !self.fits_extra(c, material) {
                    return;
                }
                for j in 0..SLOTS {
                    if self.extra_slot(s, j, material, c.is_link()) {
                        let a = Action {
                            material,
                            ..base.to(s, j)
                        };
                        out.push(a);
                        if !c.is_link() {
                            out.push(Action { guard: true, ..a })
                        }
                    }
                }
            })
        }
    }

    pub(super) fn ritual_actions(&self, via: usize, set: bool, pc: Piece, out: &mut Vec<Action>) {
        let s = self.active;
        let p = &self.p[s];
        for (h, host) in p.hand.iter().enumerate() {
            let c = host.card();
            if !c.is_monster() || c.ritual != pc.card().id {
                continue;
            }
            let by_name = pc.card().code == "PK13";
            let allowed = |other: &Card| {
                if !other.has_level() {
                    return false;
                }
                if !by_name {
                    return true;
                }
                match c.code.as_str() {
                    "PK5" => other.code == "PK4",
                    "PK16" => matches!(other.code.as_str(), "PK22" | "PK18"),
                    _ => false,
                }
            };
            let mut pool: Vec<_> = p
                .units()
                .filter(|(_, u)| allowed(u.piece.card()))
                .map(|(i, u)| (i, u.piece))
                .collect();
            pool.extend(
                p.hand
                    .iter()
                    .copied()
                    .enumerate()
                    .filter(|(i, p)| *i != h && allowed(p.card()))
                    .map(|(i, p)| (i + SLOTS, p)),
            );
            let target = if by_name { 1 } else { c.level };
            let base = Action::new(Verb::Ritual, s).from(h);
            let mut emit = |material: u64| {
                for (j, slot) in p.field[..MAIN].iter().enumerate() {
                    if slot.is_some() && material & (1 << j) == 0 {
                        continue;
                    }
                    for guard in [false, true] {
                        out.push(Action {
                            material,
                            guard,
                            via: via as i32,
                            reserve: set,
                            ..base.to(s, j)
                        })
                    }
                }
            };
            // Stop once the level is reached. Exclude redundant tributes in any order.
            fn visit(
                pool: &[(usize, Piece)],
                level: i32,
                smallest: i32,
                mask: u64,
                emit: &mut impl FnMut(u64),
            ) {
                if level <= 0 {
                    if level + smallest > 0 {
                        emit(mask)
                    }
                    return;
                }
                for (index, (slot, m)) in pool.iter().enumerate() {
                    let n = m.card().level;
                    visit(
                        &pool[index + 1..],
                        level - n,
                        smallest.min(n),
                        mask | (1 << slot),
                        emit,
                    )
                }
            }
            visit(&pool, target, i32::MAX, 0, &mut emit);
        }
    }

    pub(super) fn pendulum_actions(&self, out: &mut Vec<Action>) {
        let s = self.active;
        let p = &self.p[s];
        if p.pendulum && !self.pendulum_open {
            return;
        }
        let scale = |i: usize| {
            p.traps[i]
                .filter(|t| t.face)
                .map_or(0, |t| t.piece.card().scale)
        };
        let (a, b) = (scale(0), scale(MAIN - 1));
        if a == 0 || b == 0 {
            return;
        }
        for (reserve, list) in [(false, &p.hand), (true, &p.high)] {
            for (h, pc) in list.iter().enumerate() {
                let c = pc.card();
                if !c.is_main_unit() || c.level <= a.min(b) || c.level >= a.max(b) {
                    continue;
                }
                for (j, slot) in p.field.iter().enumerate() {
                    let free = if reserve {
                        self.extra_slot(s, j, 0, true)
                    } else {
                        j < MAIN && slot.is_none()
                    };
                    if free {
                        let base = Action::new(Verb::Pendulum, s).from(h).to(s, j);
                        for guard in [false, true] {
                            out.push(Action {
                                reserve,
                                guard,
                                ..base
                            })
                        }
                    }
                }
            }
        }
    }
}
