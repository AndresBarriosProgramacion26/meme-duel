use crate::model::{Draft, Fields, Issue, Options, Preview, Print, Usage};
use crate::options::{copies, fusion_target, lock, options};
use meme_duel_core::{card, catalog, studio, Card, Deck, Id, Route, Skill};

fn clean_name(name: &str) -> bool {
    !name.is_empty()
        && name.trim() == name
        && name.chars().count() <= 80
        && !name.chars().any(|ch| {
            ch.is_control() || matches!(ch, '<' | '>' | '\u{200b}' | '\u{2028}'..='\u{202e}' | '\u{2066}'..='\u{2069}' | '\u{feff}')
        })
}

fn comparable(name: &str) -> String {
    name.split_whitespace()
        .collect::<Vec<_>>()
        .join(" ")
        .to_lowercase()
}

fn check_number(
    value: &mut i32,
    field: &'static str,
    [lo, hi]: [i32; 2],
    base: i32,
    issues: &mut Vec<Issue>,
) {
    if !(lo..=hi).contains(value) {
        let message = if lo == hi {
            format!("Trường này phải giữ ở {lo} theo phân loại và công thức hiện tại.")
        } else {
            format!("Cần số nguyên từ {lo} đến {hi}.")
        };
        issues.push(Issue::new(field, message));
        *value = base.clamp(lo, hi);
    }
}

fn candidate(
    base: &Card,
    mut f: Fields,
    choices: &Options,
    issues: &mut Vec<Issue>,
) -> Result<Card, Issue> {
    if f.name != base.name {
        if !clean_name(&f.name) {
            issues.push(Issue::new(
                "name",
                "Tên cần 1–80 ký tự trên một dòng, không dùng thẻ hoặc khoảng trắng ở hai đầu.",
            ));
            f.name = base.name.clone();
        } else {
            let key = comparable(&f.name);
            if let Some(other) = catalog()
                .cards
                .iter()
                .find(|c| c.id != base.id && comparable(&c.name) == key)
            {
                issues.push(Issue::new(
                    "name",
                    format!("Tên này đã dùng cho mã {}. Hãy chọn tên khác.", other.code),
                ));
                f.name = base.name.clone();
            }
        }
    }
    check_number(&mut f.level, "level", choices.level, base.level, issues);
    check_number(&mut f.atk, "atk", choices.atk, base.atk, issues);
    check_number(&mut f.def, "def", choices.def, base.def, issues);
    check_number(&mut f.scale, "scale", choices.scale, base.scale, issues);
    if f.tuner && !choices.tuner {
        issues.push(Issue::new(
            "tuner",
            "Chỉ quái thường hoặc quái hiệu ứng trong bộ chính mới được thêm vai trò Tuner.",
        ));
        f.tuner = false;
    }
    if !choices.themes.contains(&f.theme) {
        issues.push(Issue::new(
            "theme",
            "Hãy chọn chủ đề trong danh sách, có đủ nguyên liệu phù hợp.",
        ));
        f.theme = base.theme.clone();
    }
    let mut c = base.clone();
    c.original.name = f.name;
    c.style = f.style;
    c.theme = f.theme;
    c.level = f.level;
    c.atk = f.atk;
    c.def = f.def;
    c.tuner = f.tuner;
    c.scale = f.scale;
    let skill = Skill::parse(&f.skill);
    c.skill = match choices.skills.iter().find(|s| Some(s.id) == skill) {
        Some(s) => s.id,
        None => {
            issues.push(Issue::new(
                "skill",
                if skill == Some(Skill::Archive) {
                    "Không thể thêm mảnh Phong Ấn."
                } else {
                    "Hiệu ứng không dùng được với phân loại này. Hãy chọn từ danh sách."
                },
            ));
            choices
                .skills
                .iter()
                .find(|s| s.id == base.skill)
                .or_else(|| choices.skills.first())
                .ok_or_else(|| Issue::new("skill", "Chưa hỗ trợ phân loại này."))?
                .id
        }
    };
    let route = Route::parse(&f.route);
    c.route = match choices.routes.iter().find(|r| Some(r.id) == route) {
        Some(r) => r.id,
        None => {
            issues.push(Issue::new(
                "route",
                "Nhánh phối hợp không phù hợp với phân loại này.",
            ));
            choices
                .routes
                .iter()
                .find(|r| r.id == base.route)
                .or_else(|| choices.routes.first())
                .ok_or_else(|| Issue::new("route", "Chưa hỗ trợ nhánh này."))?
                .id
        }
    };
    studio::describe(&mut c);
    Ok(c)
}

fn cautions(base: &Card, changed: &Card, decks: &[&Deck]) -> Vec<String> {
    let mut out = Vec::new();
    if changed.extra {
        out.push("Bộ phụ giữ nguyên cấp, cách gọi, số nguyên liệu và mũi tên của mẫu.".into());
    }
    if changed.text.chars().count() > 200 || changed.recipe.chars().count() > 200 {
        out.push(
            "Phần mô tả hoặc công thức dài hơn 200 ký tự. Cần rút gọn trước khi đưa vào kho chính."
                .into(),
        );
    }
    if changed.is_main_unit() && changed.tributes() == 0 && changed.atk > 2200 {
        out.push("Công trên 2.200 ở cấp 1–4. Nên thử thêm khi bộ này đi sau.".into());
    }
    if changed.theme != base.theme {
        out.push("Đổi chủ đề vẫn giữ hệ và nhãn của mẫu. Các lá cùng hệ hoặc chung nhãn vẫn có thể phối hợp.".into());
    }
    for deck in decks {
        let main = deck.main.iter().filter_map(|s| catalog().id(s).map(card));
        let extra = deck.extra.iter().filter_map(|s| catalog().id(s).map(card));
        if base.tuner
            && !changed.tuner
            && !main.clone().any(|c| c.id != base.id && c.tuner)
            && extra.clone().any(|c| c.style == "synchro")
        {
            out.push(format!(
                "{} sẽ mất Tuner cuối cùng để gọi Đồng bộ.",
                deck.name
            ));
        }
        if base.has_level() && (!changed.has_level() || changed.level != base.level) {
            let count = |include: bool| {
                main.clone()
                    .filter(|c| {
                        c.has_level() && c.level == base.level && (include || c.id != base.id)
                    })
                    .count()
            };
            if extra.clone().any(|c| {
                c.style == "xyz"
                    && c.level == base.level
                    && c.materials > count(false)
                    && c.materials <= count(true)
            }) {
                out.push(format!(
                    "{} sẽ thiếu nguyên liệu cấp {} trong bộ chính để gọi Xyz trực tiếp.",
                    deck.name, base.level
                ));
            }
        }
    }
    out
}

pub fn preview(id: Id, draft: Draft, simulate: bool) -> Result<Preview, Issue> {
    let base = card(id);
    let decks: Vec<_> = catalog()
        .decks
        .iter()
        .filter(|d| copies(d, base) > 0)
        .collect();
    let mut issues = Vec::new();
    let original = Fields::from_card(base);
    let mut f = draft.apply(&original, &mut issues);
    let locked = lock(base);
    let opts = options(base, &mut f, !locked.is_empty(), &decks, &mut issues);
    let candidate = if locked.is_empty() {
        candidate(base, f, &opts, &mut issues)?
    } else {
        if f != original || simulate {
            issues.push(Issue::new("code", locked));
        }
        base.clone()
    };
    Ok(Preview {
        code: base.code.clone(),
        base: Print::from_card(base),
        card: Print::from_card(&candidate),
        suggested: Fields::from_card(&candidate),
        locked,
        options: opts,
        decks: decks
            .iter()
            .map(|d| Usage {
                id: d.id.clone(),
                copies: copies(d, base),
                // Keep all affected presets visible, even when the selected
                // effect can only be tested in a subset of them.
                blocked: (candidate.skill == Skill::Merge && !fusion_target(d))
                    .then_some("Bộ thử không có quái Dung hợp cho phép này."),
            })
            .collect(),
        issues,
        warnings: cautions(base, &candidate, &decks),
        candidate,
    })
}
