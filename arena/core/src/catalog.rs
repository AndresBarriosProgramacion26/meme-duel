//! The public card IDs and deck limits remain compatible with the web catalog.
//! Rules are assigned by code, never by localized title or incidental JSON ordering.
use crate::{Aim, Kind, Route, Skill};
use serde::{Deserialize, Serialize};
use std::collections::{BTreeMap, HashMap};
use std::sync::OnceLock;

#[cfg(feature = "studio")]
#[path = "studio.rs"]
pub mod studio;

pub type Id = usize;
pub type Seat = usize;
pub const MAIN: usize = 5;
pub const SLOTS: usize = MAIN + 2;
pub const LIFE: i32 = 8000;
pub const RULESET: u32 = 2;
pub const MAX_TURNS: u32 = 60;

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct Original {
    pub id: String,
    pub code: String,
    // Kept addressable by ID so an earlier saved match is still deterministic.
    #[serde(default, skip_serializing_if = "std::ops::Not::not")]
    pub held: bool,
    pub name: String,
    pub family: String,
    pub kind: Kind,
    pub art: Option<String>,
    pub rarity: String,
    pub style: String,
    pub level: i32,
    pub atk: i32,
    pub def: i32,
    pub limit: usize,
    pub reference: String,
    pub tags: Vec<String>,
    pub element: String,
    pub tuner: bool,
    pub scale: i32,
    pub arrows: Vec<String>,
    pub materials: usize,
    pub ritual: String,
}

#[derive(Clone, Debug, Serialize)]
pub struct Card {
    pub original: Original,
    pub skill: Skill,
    pub family_name: String,
    pub labels: Vec<String>,
    pub kind: Kind,
    pub extra: bool,
    pub atk: i32,
    pub def: i32,
    pub aim: Aim,
    pub level: i32,
    pub style: String,
    pub route: Route,
    pub theme: String,
    pub role: &'static str,
    pub speed: i32,
    pub tuner: bool,
    pub scale: i32,
    pub recipe: String,
    pub title: &'static str,
    pub text: String,
}

impl std::ops::Deref for Card {
    type Target = Original;
    fn deref(&self) -> &Original {
        &self.original
    }
}

#[derive(Clone, Debug, PartialEq, Eq, Deserialize, Serialize)]
pub struct Deck {
    pub id: String,
    pub name: String,
    pub main: Vec<String>,
    pub extra: Vec<String>,
}
impl Deck {
    fn has_valid_size(&self) -> bool {
        self.main.len() == 40 && self.extra.len() <= 15
    }
}

#[derive(Deserialize)]
struct Web {
    version: u32,
    aliases: BTreeMap<String, String>,
    systems: BTreeMap<String, String>,
    cards: Vec<Original>,
    decks: Vec<Deck>,
}

#[derive(Debug, Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Plan {
    pub id: String,
    pub theme: String,
    pub plan: String,
    pub backup: String,
}
impl Plan {
    fn read_table(data: &str) -> Result<Vec<Self>, String> {
        let mut rows = data.lines();
        if rows.next() != Some("id\tmotif\tplan\tbackup") {
            return Err("Sai tiêu đề strategy.tsv".into());
        }
        rows.enumerate()
            .map(|(i, row)| {
                let values = row.split('\t').collect::<Vec<_>>();
                if values.len() != 4 || values.iter().any(|v| v.trim().is_empty()) {
                    return Err(format!("Thiếu hoặc thừa cột chiến thuật ở dòng {}.", i + 2));
                }
                Ok(Self {
                    id: values[0].into(),
                    theme: values[1].into(),
                    plan: values[2].into(),
                    backup: values[3].into(),
                })
            })
            .collect()
    }
}
/// Free duels and private rooms can use these variants. The original deck
/// order remains stable for practice slots, saves, examples and benchmarks.
#[derive(Debug, Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Curated {
    pub deck: Deck,
    pub plan: Plan,
    pub face: String,
}

#[derive(Debug, Serialize)]
pub struct Catalog {
    pub version: u32,
    pub cards: Vec<Card>,
    pub decks: Vec<Deck>,
    pub plans: Vec<Plan>,
    pub curated: Vec<Curated>,
    #[serde(skip)]
    aliases: BTreeMap<String, String>,
    #[serde(skip)]
    ids: HashMap<String, Id>,
    #[serde(skip)]
    codes: HashMap<String, Id>,
}

impl Catalog {
    pub fn read(web: &str, rules: &str) -> Result<Self, String> {
        let mut web: Web = serde_json::from_str(web).map_err(|e| e.to_string())?;
        if web.version != 1 {
            return Err("Phiên bản dữ liệu không tương thích.".into());
        }
        #[derive(Deserialize)]
        struct Revised {
            decks: Vec<Deck>,
        }
        let revised: Revised = serde_json::from_str(include_str!("../../data/presets.json"))
            .map_err(|e| e.to_string())?;
        if web
            .decks
            .iter()
            .map(|d| &d.id)
            .ne(revised.decks.iter().map(|d| &d.id))
        {
            return Err("Các bộ mẫu không trùng mã hoặc thứ tự.".into());
        }
        web.decks = revised.decks;
        let mut table = HashMap::new();
        let mut lines = rules.lines();
        if lines.next() != Some("code\tskill\troute\tstyle\ttheme\tlevel\tid\tname\tatk\tdef") {
            return Err("Sai tiêu đề rules.tsv".into());
        }
        for line in lines {
            let row: Vec<_> = line.split('\t').collect();
            if row.len() != 10 {
                return Err(format!("Sai dòng {line}"));
            }
            let skill = Skill::parse(row[1]).ok_or_else(|| format!("Hiệu ứng lạ ở {}", row[0]))?;
            let route = Route::parse(row[2]).ok_or_else(|| format!("Nhánh lạ ở {}", row[0]))?;
            let level: i32 = row[5]
                .parse()
                .map_err(|_| format!("Cấp sai ở {}", row[0]))?;
            let atk: i32 = row[8]
                .parse()
                .map_err(|_| format!("Công sai ở {}", row[0]))?;
            let def: i32 = row[9]
                .parse()
                .map_err(|_| format!("Thủ sai ở {}", row[0]))?;
            if table
                .insert(
                    row[0],
                    (
                        skill, route, row[3], row[4], level, row[6], row[7], atk, def,
                    ),
                )
                .is_some()
            {
                return Err(format!("Trùng luật {}", row[0]));
            }
        }
        let group_labels: HashMap<String, String> =
            serde_json::from_str(include_str!("../../data/tags.json"))
                .map_err(|e| e.to_string())?;
        let mut cards = Vec::new();
        let mut ids = HashMap::new();
        let mut codes = HashMap::new();
        for c in web.cards {
            let idx = cards.len();
            let Some((skill, route, style, theme, level, id, name, atk, def)) =
                table.remove(c.code.as_str())
            else {
                return Err(format!("Thiếu luật {}", c.code));
            };
            if c.id != id
                || name != c.name
                || c.id.is_empty()
                || ids.insert(c.id.clone(), idx).is_some()
                || codes.insert(c.code.clone(), idx).is_some()
            {
                return Err(format!("Mã lá, ID hoặc tên không khớp ở {}", c.code));
            }
            let family_name = web
                .systems
                .get(&c.family)
                .ok_or_else(|| format!("Hệ lạ {}", c.family))?
                .clone();
            let extra = matches!(c.style.as_str(), "fusion" | "link" | "synchro" | "xyz");
            let kind = skill.kind();
            if extra && kind != Kind::Monster {
                return Err(format!("Bộ phụ chỉ chứa quái, xem {}", c.code));
            }
            let valid = match kind {
                Kind::Monster => {
                    matches!(
                        style,
                        "normal" | "effect" | "ritual" | "fusion" | "link" | "synchro" | "xyz"
                    ) && level > 0
                }
                Kind::Spell => {
                    matches!(
                        style,
                        "normal" | "continuous" | "field" | "quickplay" | "equip" | "ritual"
                    ) && level == 0
                }
                Kind::Trap => matches!(style, "normal" | "continuous" | "counter") && level == 0,
            };
            if !valid
                || extra != matches!(style, "link" | "fusion" | "synchro" | "xyz")
                || (style == "equip" && skill.aim() != Aim::Friend)
            {
                return Err(format!("Loại sai ở {}", c.code));
            }
            let monster = kind == Kind::Monster;
            if atk < 0 || def < 0 || (!monster && (atk != 0 || def != 0)) {
                return Err(format!("Chỉ số không hợp lệ ở {}", c.code));
            }
            let speed = if style == "counter" {
                3
            } else if kind == Kind::Trap || style == "quickplay" {
                2
            } else {
                1
            };
            let tuner = monster && c.tuner;
            let scale = if monster { c.scale } else { 0 };
            let role = role(skill, route, level, extra);
            let labels = c
                .tags
                .iter()
                .map(|tag| {
                    web.systems
                        .get(tag)
                        .or_else(|| group_labels.get(tag))
                        .cloned()
                        .ok_or_else(|| format!("Thiếu nhãn {tag} ở {}", c.code))
                })
                .collect::<Result<Vec<_>, _>>()?;
            let mut next = Card {
                original: c,
                labels,
                aim: skill.aim(),
                skill,
                route,
                family_name,
                kind,
                extra,
                atk,
                def,
                level,
                scale,
                tuner,
                style: style.into(),
                theme: theme.into(),
                speed,
                role,
                title: skill.label(),
                text: String::new(),
                recipe: String::new(),
            };
            next.recipe = next.recipe_text();
            next.text = next.rules_text();
            cards.push(next);
        }
        if !table.is_empty() {
            return Err("Có luật dành cho lá chưa mở.".into());
        }
        let plans = Plan::read_table(include_str!("../../data/strategy.tsv"))?;
        if plans.len() != web.decks.len() {
            return Err("Số chiến thuật không khớp số bộ mẫu.".into());
        }
        let cat = Self {
            version: RULESET,
            cards,
            plans,
            curated: serde_json::from_str(include_str!("../../data/curated.json"))
                .map_err(|e| e.to_string())?,
            decks: web.decks,
            ids,
            codes,
            aliases: web.aliases,
        };
        for deck in &cat.decks {
            if cat.plans.iter().filter(|p| p.id == deck.id).count() != 1 {
                return Err(format!("Thiếu chiến thuật {}", deck.id));
            }
        }
        let mut ids = std::collections::HashSet::new();
        for deck in cat.playable_decks() {
            if !ids.insert(&deck.id) {
                return Err(format!("Trùng mã bộ bài {}.", deck.id));
            }
            cat.validate(deck)?;
        }
        for Curated { deck, plan, face } in &cat.curated {
            let original = deck.id.strip_prefix("verified-");
            if !cat
                .decks
                .iter()
                .any(|d| Some(d.id.as_str()) == original && d.name == deck.name)
                || deck.id != plan.id
                || [&plan.theme, &plan.plan, &plan.backup]
                    .iter()
                    .any(|v| v.trim().is_empty())
                || !deck.main.iter().chain(&deck.extra).any(|id| id == face)
            {
                return Err(format!("Sai bộ chọn lọc {}.", deck.id));
            }
        }
        Ok(cat)
    }
    pub fn id(&self, id: &str) -> Option<Id> {
        if id.is_empty() {
            return None;
        }
        self.ids
            .get(id)
            .or_else(|| self.aliases.get(id).and_then(|key| self.ids.get(key)))
            .copied()
    }
    /// Old web exports gave the all-katakana title JJ14 an empty slug.
    /// Only an imported, versioned replay may recover that exceptional key.
    /// Store canonical IDs so a later save is readable without the aliases.
    pub(super) fn prepare_deck(&self, deck: &mut Deck, saved: bool) -> Result<(), String> {
        if deck.has_valid_size() {
            for key in deck.main.iter_mut().chain(&mut deck.extra) {
                if (saved || !key.is_empty()) && !self.ids.contains_key(key) {
                    if let Some(current) = self.aliases.get(key) {
                        key.clone_from(current)
                    }
                }
            }
        }
        self.validate_for(deck, saved)
    }
    pub fn code(&self, code: &str) -> Option<Id> {
        self.codes.get(code).copied()
    }
    pub fn playable_decks(&self) -> impl Iterator<Item = &Deck> {
        self.decks
            .iter()
            .chain(self.curated.iter().map(|v| &v.deck))
    }
    pub fn preset(&self, id: &str) -> Option<&Deck> {
        self.playable_decks().find(|d| d.id == id)
    }
    pub fn validate(&self, deck: &Deck) -> Result<(), String> {
        self.validate_for(deck, false)
    }
    fn validate_for(&self, deck: &Deck, saved: bool) -> Result<(), String> {
        if !deck.has_valid_size() {
            return Err("Cần đúng 40 lá chính và tối đa 15 lá phụ.".into());
        }
        let mut count = HashMap::new();
        let mut monsters = 0;
        for (extra, keys) in [(false, &deck.main), (true, &deck.extra)] {
            for key in keys {
                if key.trim().is_empty() {
                    return Err("Mã lá bài không được để trống.".into());
                }
                let i = self.id(key).ok_or_else(|| format!("Không có lá {key}."))?;
                let c = &self.cards[i];
                if c.held && !saved {
                    return Err(format!(
                        "{} đang chờ xác nhận meme. Hãy đổi lá này.",
                        c.code
                    ));
                }
                if c.extra != extra {
                    return Err(format!("{} đặt sai bộ.", c.name));
                }
                if !extra && c.kind == Kind::Monster {
                    monsters += 1
                }
                let n = count.entry(i).or_insert(0);
                *n += 1;
                if *n > c.limit {
                    return Err(format!("{} chỉ dùng tối đa {} bản.", c.name, c.limit));
                }
            }
        }
        if monsters == 0 {
            return Err("Bộ chính cần ít nhất một quái.".into());
        }
        Ok(())
    }
}
pub fn catalog() -> &'static Catalog {
    static CAT: OnceLock<Catalog> = OnceLock::new();
    CAT.get_or_init(|| {
        Catalog::read(
            include_str!("../../data/source.json"),
            include_str!("../../data/rules.tsv"),
        )
        .expect("Kiểm tra lại dữ liệu Arena")
    })
}
pub fn card(i: Id) -> &'static Card {
    #[cfg(feature = "studio")]
    if let Some(print) = studio::print(i) {
        return print;
    }
    &catalog().cards[i]
}

fn role(skill: Skill, route: Route, level: i32, extra: bool) -> &'static str {
    use Skill::*;
    if skill == Archive {
        return "Thắng đặc biệt";
    }
    if extra || skill == Rite || skill == Merge || level >= 7 {
        return "Chủ lực";
    }
    if route == Route::Pair
        || matches!(
            skill,
            Scout
                | Recruit
                | Swarm
                | Signal
                | Collect
                | Gather
                | Filter
                | Reload
                | Draw
                | RevealAll
        )
    {
        return "Mở đường";
    }
    if matches!(
        route,
        Route::Chase | Route::Relay | Route::Returnee | Route::BoostHost | Route::Memo
    ) {
        return "Nối chuỗi";
    }
    if skill.kind() == Kind::Trap
        || matches!(
            skill,
            Pop | Drain
                | Pivot
                | Swerve
                | Mute
                | Chill
                | Clean
                | Block
                | Jam
                | Erase
                | Return
                | Swap
                | Eclipse
                | Exile
                | Crash
                | Weak
                | Quiet
        )
    {
        return "Can thiệp";
    }
    if matches!(
        skill,
        Heal | HealUp
            | Ward
            | Shell
            | Guard
            | Ghost
            | Wind
            | Thorns
            | Repost
            | Legacy
            | Backup
            | Replay
            | Recover
            | Raise
            | Cache
            | Phoenix
    ) {
        return "Bảo toàn";
    }
    if matches!(
        skill,
        Team | Boost | Charge | Rally | Hype | Pact | Squad | Fresh | Plain | Highroll | Gamble
    ) {
        return "Hỗ trợ";
    }
    "Dứt điểm"
}
impl Card {
    pub fn related(&self, other: &Card) -> bool {
        self.theme == other.theme
            || self.family == other.family && self.family != "trung-lap"
            || self
                .tags
                .iter()
                .any(|tag| tag != "trung-lap" && other.tags.contains(tag))
    }
    pub fn is_monster(&self) -> bool {
        self.kind == Kind::Monster
    }
    pub fn is_main_unit(&self) -> bool {
        self.is_monster() && !self.extra && self.style != "ritual"
    }
    pub fn tributes(&self) -> usize {
        match self.level {
            1..=4 => 0,
            5..=6 => 1,
            _ => 2,
        }
    }
    pub fn is_link(&self) -> bool {
        self.style == "link"
    }
    pub fn has_level(&self) -> bool {
        self.is_monster() && !matches!(self.style.as_str(), "link" | "xyz")
    }
    pub fn reacts_to_attack(&self) -> bool {
        self.style == "quickplay" && self.kind == Kind::Spell
    }
    pub fn supply(&self) -> bool {
        self.kind != Kind::Monster
            && matches!(self.style.as_str(), "field" | "continuous" | "equip")
    }
    pub fn fusion_count(&self) -> usize {
        match self.code.as_str() {
            "BR-E4" => 4,
            "CK-E4" | "CK-E2" | "VC-E3" | "BR-E3" => 3,
            _ => 2,
        }
    }
    pub fn recipe_text(&self) -> String {
        let mut recipe = match self.style.as_str() {
            "link" => {
                let amount = match (self.level, self.materials) {
                    (1, _) => "1 quái ngửa cùng chủ đề".into(),
                    (3, 2) => "3 quái ngửa hoặc Link 2 ngửa và 1 quái ngửa".into(),
                    (level, min) if level as usize == min => format!("{min} quái ngửa"),
                    (level, min) => format!("Từ {min} quái ngửa, tổng đúng {level}. Link tính 1 hoặc đúng mức"),
                };
                format!("Link {} • {amount}. Ô chung hoặc ô Link của bạn chỉ. Đồng đội được chỉ tới +300 công.", self.level)
            }
            "xyz" => format!(
                "Xyz • Chồng {} quái ngửa cấp {}. Pha chính của bạn, tháo 1 nguyên liệu để +500 công đến hết lượt. 1 lần/lượt.",
                self.materials, self.level,
            ),
            "synchro" => format!(
                "Đồng bộ • Quái ngửa có cấp, gồm đúng 1 Tuner và ít nhất 1 quái khác. Tổng cấp đúng {}.",
                self.level,
            ),
            "fusion" => format!(
                concat!("Dung hợp • {} quái ngửa trên sân, ít nhất 1 cùng chủ đề với lá này. ",
                        "Phép Dung hợp cho dùng cả quái trên tay."),
                self.fusion_count(),
            ),
            "ritual" if self.kind == Kind::Monster => match self.code.as_str() {
                "PK5" => "Tiến Hoá (PK13) gọi từ tay. Hiến tế 1 Magikarp từ tay hoặc sân.".into(),
                "PK16" => "Tiến Hoá (PK13) gọi từ tay. Hiến tế 1 Eevee hoặc Ditto từ tay hoặc sân theo luật Meme Duel.".into(),
                _ => format!(
                    "Lễ cúng deadline • Từ {} cấp ở tay/sân, không hiến tế thừa quái.",
                    self.level,
                ),
            },
            _ if self.is_monster() && self.tributes() > 0 => {
                format!("Gọi thường hoặc úp • Hiến tế {} quái.", self.tributes())
            }
            _ => String::new(),
        };
        if self.scale > 0 {
            if !recipe.is_empty() {
                recipe.push(' ')
            }
            recipe.push_str(&format!("Đặt làm thang {} ở một đầu hàng sau.", self.scale));
            if !self.extra && self.tributes() == 0 {
                recipe.push_str(" Chỉ gọi cấp giữa hai thang.");
            }
        }
        recipe
    }
    fn rules_text(&self) -> String {
        let mut parts = vec![];
        let body = match self.code.as_str() {
            "PK14" => "Chặn phép Nghi lễ hoặc chặn 1 lần gọi đặc biệt trực tiếp của địch. Đưa lá bị chặn xuống mộ.",
            "PN25" => "Nếu địch có lá hàng sau hoặc phép sân, phá 1 lá đó rồi rút 1. Khi lá này ngửa, địch không được dùng Rickroll (Q6).",
            "TG-13" => "Gọi quái Nghi lễ Toang từ tay. Hiến tế quái có cấp từ tay hoặc sân, tổng từ cấp quái được gọi trở lên. Không hiến tế thừa quái.",
            "PK13" => "Gọi từ tay Gyarados (PK5) hoặc Charizard (PK16). Hiến tế từ tay hoặc sân 1 Magikarp cho Gyarados, hoặc 1 Eevee hay Ditto cho Charizard.",
            "TL-03" => "Lấy lên tay quái cấp 4 trở xuống đầu tiên trong bộ chính. Nếu không có, rút 1 lá.",
            "PK16" => "Khi là quái ngửa duy nhất của bạn, lá này +500 công. Mỗi lần đánh, tung xu. Nếu sấp, ngừng đòn đánh và chuyển sang thủ.",
            _ => self.skill.text(),
        };
        parts.push(body);
        // Swarm and Pair can both fire on one card. Print their common rule once.
        let pair = self.route == Route::Pair;
        let swarm = self.skill == Skill::Swarm;
        if pair && swarm {
            parts.push("Gọi thường hay tự lật, còn ô thì gọi từ tay quái đầu tiên cùng chủ đề khác mã cấp 1–4.")
        } else if pair {
            parts.push(self.route.text())
        }
        if pair || swarm {
            parts.push("Quái kèm vào thủ, bỏ hiệu ứng vào sân.");
        }
        if self.reacts_to_attack() {
            parts.push(if self.aim == Aim::Friend {
                "Úp qua lượt, dùng khi nó bị đánh."
            } else {
                "Úp qua lượt, dùng khi nó đánh."
            });
        }
        if self.kind == Kind::Spell {
            parts.push("Mỗi mã 1 lần/lượt.")
        }
        if self.route == Route::Cross && self.is_link() {
            parts.push("Có đồng đội ngửa khác hệ cùng chủ đề, lá này +500 công.")
        } else if self.route != Route::Base && !pair {
            parts.push(self.route.text())
        }
        if self.style == "field" {
            parts.push("Khi còn trên sân, quái ngửa cùng chủ đề của bạn +300 công.")
        }
        if self.style == "continuous" {
            parts.push("Khi lá này còn ngửa, quái ngửa cùng chủ đề của bạn +250 thủ.")
        }
        if self.style == "equip" {
            parts.push("Trang bị cho quái đó, nó +350 công khi còn trang bị.")
        }
        parts.join(" ")
    }
}

#[cfg(test)]
mod tests {
    use super::Plan;

    #[test]
    fn malformed_strategy_rows_report_an_error_without_indexing_missing_columns() {
        let header = "id\tmotif\tplan\tbackup";
        for row in [
            "",
            "id\tmotif",
            "id\tmotif\tplan\t ",
            "id\tmotif\tplan\tbackup\textra",
        ] {
            let sample = format!("{header}\n{row}\n");
            assert!(Plan::read_table(&sample).is_err(), "{row:?}");
        }
        assert!(Plan::read_table("id\tplan\tbackup").is_err());
        let valid = format!("{header}\r\nmeo\tMèo\tGọi quái\tDùng bẫy\r\n");
        assert_eq!(Plan::read_table(&valid).unwrap()[0].theme, "Mèo");
    }
}
