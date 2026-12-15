//! Derive the allowed effects and branches from the prints the real engine
//! already plays for this kind + subtype. Never infer behavior from prose.
use crate::model::{Fields, Issue, Options};
use meme_duel_core::{card, catalog, Card, Deck, Kind, Route, Skill};
use std::collections::BTreeSet;

pub fn lock(c: &Card) -> &'static str {
    if c.skill == Skill::Archive {
        return "Sáu mảnh Phong Ấn có điều kiện thắng chung. Hãy chọn mã khác.";
    }
    if c.style == "ritual" {
        return "Cặp phép và quái Nghi lễ dùng công thức riêng. Studio chỉ cho xem.";
    }
    match c.code.as_str() {
        "PK4" | "PK18" | "PK22" | "PK14" => {
            "Mã này là nguyên liệu hoặc đối sách riêng của Tiến Hoá. Hãy chọn mã khác."
        }
        "PN25" | "Q6" => "Hai mã PN25 và Q6 tham chiếu trực tiếp đến nhau. Studio chỉ cho xem.",
        "TL-03" => "TL-03 có điều kiện tìm bài riêng theo mã. Hãy chọn phép thường khác.",
        _ => "",
    }
}

pub fn copies(d: &Deck, c: &Card) -> usize {
    let pile = if c.extra { &d.extra } else { &d.main };
    pile.iter().filter(|s| **s == c.id).count()
}

pub fn fusion_target(d: &Deck) -> bool {
    d.extra
        .iter()
        .any(|s| catalog().id(s).is_some_and(|i| card(i).style == "fusion"))
}

fn themes(c: &Card, decks: &[&Deck]) -> Vec<String> {
    let mut seen = BTreeSet::new();
    for print in &catalog().cards {
        seen.insert(print.theme.as_str());
    }
    // A Link 1 or fusion needs at least one related material. Keep the
    // established recipe and reject edits that leave a deck with none.
    if c.style == "fusion" || (c.is_link() && c.level == 1) {
        let mut trial = c.clone();
        seen.retain(|theme| {
            trial.theme = (*theme).into();
            *theme == c.theme
                || decks.iter().all(|d| {
                    d.main.iter().chain(&d.extra).any(|key| {
                        catalog().id(key).is_some_and(|id| {
                            let other = card(id);
                            other.id != c.id && other.is_monster() && trial.related(other)
                        })
                    })
                })
        });
    }
    seen.into_iter().map(str::to_owned).collect()
}

pub fn options(
    base: &Card,
    f: &mut Fields,
    locked: bool,
    decks: &[&Deck],
    issues: &mut Vec<Issue>,
) -> Options {
    if locked {
        return Options {
            kinds: vec![base.kind],
            styles: vec![base.style.clone()],
            themes: vec![base.theme.clone()],
            skills: vec![base.skill.into()],
            routes: vec![base.route.into()],
            level: [base.level; 2],
            atk: [base.atk; 2],
            def: [base.def; 2],
            scale: [base.scale; 2],
            tuner: false,
        };
    }
    let kinds = if base.extra {
        vec![Kind::Monster]
    } else {
        vec![Kind::Monster, Kind::Spell, Kind::Trap]
    };
    if !kinds.contains(&f.kind) {
        issues.push(Issue::new("kind", "Ô bộ phụ chỉ dành cho quái."));
        f.kind = base.kind;
    }
    let styles = if base.extra {
        vec![base.style.clone()]
    } else {
        let styles: &[&str] = match f.kind {
            Kind::Monster => &["effect", "normal"],
            Kind::Spell => &["normal", "quickplay", "equip", "continuous", "field"],
            Kind::Trap => &["normal", "counter", "continuous"],
        };
        styles.iter().map(|s| s.to_string()).collect()
    };
    if !styles.contains(&f.style) {
        issues.push(Issue::new(
            "style",
            if base.extra {
                "Lá bộ phụ phải giữ phương thức triệu hồi và nguyên liệu của mẫu."
            } else {
                "Phân loại này không phù hợp với ô và loại lá đã chọn."
            },
        ));
        f.style = if styles.contains(&base.style) {
            base.style.clone()
        } else {
            styles[0].clone()
        };
    }

    let mut skills = Vec::new();
    let mut routes = Vec::new();
    let merge = decks.iter().any(|d| fusion_target(d));
    for c in &catalog().cards {
        if c.kind != f.kind || c.style != f.style || !lock(c).is_empty() {
            continue;
        }
        if !skills.contains(&c.skill) && (c.skill != Skill::Merge || merge) {
            skills.push(c.skill)
        }
        if !routes.contains(&c.route) {
            routes.push(c.route)
        }
    }
    skills.sort_by_key(|s| s.label());
    routes.sort_by_key(|r| *r != Route::Base);
    let unit = f.kind == Kind::Monster;
    let flexible = unit && !base.extra;
    Options {
        kinds,
        styles,
        themes: themes(base, decks),
        skills: skills.into_iter().map(Into::into).collect(),
        routes: routes.into_iter().map(Into::into).collect(),
        level: if base.extra {
            [base.level; 2]
        } else if unit {
            [1, 8]
        } else {
            [0; 2]
        },
        atk: if unit { [0, 4000] } else { [0; 2] },
        def: if unit && !base.is_link() {
            [0, 4000]
        } else {
            [0; 2]
        },
        scale: if flexible { [0, 8] } else { [0; 2] },
        tuner: flexible,
    }
}
