//! One isolated card experiment. No disks, scripts, replay API or transport.
mod matchup;
mod model;
mod options;
mod preview;
#[cfg(target_arch = "wasm32")]
mod wasm;

use matchup::{Config, Report, MAX_PAIRS};
use meme_duel_core::{catalog, Skill, RULESET};
use model::{Draft, Issue, Preview};
use serde::{Deserialize, Serialize};

pub const MAX_INPUT: usize = 4096;
pub const MAX_OUTPUT: usize = 65536;
const INTERNAL: &str =
    r#"{"ok":false,"issues":[{"field":"request","message":"Không thể xuất kết quả thử."}]}"#;

fn four() -> i64 {
    4
}
fn one() -> i64 {
    1
}

#[derive(Deserialize)]
#[serde(tag = "op", rename_all = "lowercase", deny_unknown_fields)]
enum Request {
    #[serde(alias = "validate")]
    Preview {
        code: String,
        #[serde(default)]
        draft: Draft,
    },
    Simulate {
        code: String,
        #[serde(default)]
        draft: Draft,
        home: String,
        away: String,
        seed: String,
        #[serde(default = "four")]
        pairs: i64,
        #[serde(default = "one")]
        bot: i64,
    },
}

#[derive(Serialize)]
struct Answer {
    ok: bool,
    ruleset: u32,
    #[serde(flatten)]
    preview: Preview,
    #[serde(flatten)]
    report: Option<Report>,
}

struct Session {
    home: String,
    away: String,
    seed: String,
    pairs: i64,
    bot: i64,
}

impl Session {
    fn check(&self, p: &mut Preview) -> Option<Config> {
        let home = catalog().preset(&self.home);
        let away = catalog().preset(&self.away);
        if let Some(deck) = home {
            if !p.decks.iter().any(|used| used.id == deck.id) {
                p.issues.push(Issue::new(
                    "home",
                    "Bộ thử không chứa mã mẫu. Chọn một bộ trong danh sách.",
                ));
            } else if p.candidate.skill == Skill::Merge && !options::fusion_target(deck) {
                p.issues.push(Issue::new(
                    "home",
                    "Bộ thử không có quái Dung hợp cho phép này.",
                ));
            }
        } else {
            p.issues
                .push(Issue::new("home", "Cần một bộ mẫu có thật để thử."));
        }
        if away.is_none() {
            p.issues
                .push(Issue::new("away", "Hãy chọn một bộ mẫu cho đối thủ."));
        }
        if !(1..=i64::from(MAX_PAIRS)).contains(&self.pairs) {
            p.issues.push(Issue::new(
                "pairs",
                format!("Chỉ thử từ 1 đến {MAX_PAIRS} cặp."),
            ));
        }
        if !(0..=3).contains(&self.bot) {
            p.issues.push(Issue::new("bot", "Mức máy phải từ 0 đến 3."));
        }
        if self.seed.len() != 16 || !self.seed.bytes().all(|b| b.is_ascii_hexdigit()) {
            p.issues.push(Issue::new(
                "seed",
                "Seed cần đúng 16 chữ số hệ 16, gồm 0–9 và a–f.",
            ));
        }
        if !p.issues.is_empty() {
            return None;
        }
        Some(Config {
            home: home?,
            away: away?,
            seed: u64::from_str_radix(&self.seed, 16).ok()?,
            pairs: self.pairs as u8,
            bot: self.bot as u8,
        })
    }
}

fn run(bytes: &[u8]) -> Result<Answer, Issue> {
    if bytes.is_empty() || bytes.len() > MAX_INPUT {
        return Err(Issue::new(
            "request",
            "Yêu cầu cần từ 1 đến 4.096 byte UTF-8.",
        ));
    }
    let parsed: Request = serde_json::from_slice(bytes)
        .map_err(|_| Issue::new("request", "Kiểm tra lệnh, tên trường và kiểu dữ liệu JSON."))?;
    let (code, draft, session) = match parsed {
        Request::Preview { code, draft } => (code, draft, None),
        Request::Simulate {
            code,
            draft,
            home,
            away,
            seed,
            pairs,
            bot,
        } => (
            code,
            draft,
            Some(Session {
                home,
                away,
                seed,
                pairs,
                bot,
            }),
        ),
    };
    let id = catalog()
        .code(&code)
        .ok_or_else(|| Issue::new("code", "Mã mẫu không có trong kho bài."))?;
    let mut preview = preview::preview(id, draft, session.is_some())?;
    let mut report = None;
    if let Some(config) = session.and_then(|s| s.check(&mut preview)) {
        match matchup::compare(config, id, preview.candidate.clone()) {
            Ok(stats) => {
                if stats.failed() {
                    preview.issues.push(Issue::new(
                        "simulation",
                        "Có ván không hoàn thành. Không dùng loạt này để so sức mạnh.",
                    ));
                }
                if let Some(note) = stats.exposure() {
                    preview.warnings.push(note);
                }
                report = Some(stats);
            }
            Err(e) => preview.issues.push(e),
        }
    }
    Ok(Answer {
        ok: preview.issues.is_empty(),
        ruleset: RULESET,
        preview,
        report,
    })
}

/// For a simulation, instantiate once and discard after reading the output.
/// Preview-only validation never installs a trial or changes an engine card.
pub fn request(bytes: &[u8]) -> String {
    let result = match run(bytes) {
        Ok(answer) => serde_json::to_string(&answer),
        Err(issue) => serde_json::to_string(&serde_json::json!({"ok":false,"issues":[issue]})),
    };
    match result {
        Ok(out) if out.len() <= MAX_OUTPUT => out,
        _ => INTERNAL.into(),
    }
}
