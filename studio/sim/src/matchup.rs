//! Paired, reproducible trials. Both pilots use the engine's own decision
//! function and receive only the view for the player currently acting.
use crate::model::Issue;
use meme_duel_core::{card, decide_level, studio, Card, Cue, Deck, Game, Id, Replay, Verb, View};
use serde::Serialize;

pub const MAX_PAIRS: u8 = 16;
const MAX_BATCH_MOVES: usize = 32_000;

pub struct Config {
    pub home: &'static Deck,
    pub away: &'static Deck,
    pub seed: u64,
    pub pairs: u8,
    pub bot: u8,
}

#[derive(Serialize)]
pub struct Report {
    before: Summary,
    after: Summary,
    changed: u32,
}

#[derive(Serialize, Default)]
#[serde(rename_all = "camelCase")]
struct Summary {
    games: u32,
    wins: u32,
    losses: u32,
    draws: u32,
    errors: u32,
    turns: u32,
    mean_turns: f64,
    turn1_wins: u32,
    first_wins: u32,
    second_wins: u32,
    played_games: u32,
    plays: u32,
    sets: u32,
    examples: Vec<Example>,
}

#[derive(Serialize)]
struct Example {
    seed: String,
    first: usize,
    winner: i32,
    turns: u32,
    moves: usize,
    plays: u32,
    sets: u32,
    log: Vec<String>,
}

impl Summary {
    fn record(&mut self, g: &Example) {
        self.games += 1;
        match g.winner {
            0 => {
                self.wins += 1;
                self.turn1_wins += u32::from(g.turns == 1);
                self.first_wins += u32::from(g.first == 0);
                self.second_wins += u32::from(g.first == 1);
            }
            1 => self.losses += 1,
            -1 => self.draws += 1,
            _ => {
                self.errors += 1;
                return;
            }
        }
        self.played_games += u32::from(g.plays > 0);
        self.plays += g.plays;
        self.sets += g.sets;
        self.turns += g.turns;
        let average = f64::from(self.turns) / f64::from(self.games - self.errors);
        self.mean_turns = (average * 100.0).round() / 100.0;
    }
}

#[derive(Default)]
struct Tally {
    plays: u32,
    sets: u32,
    log: Vec<String>,
}

impl Tally {
    // Count declarations, including a later negation. Setting is separate
    // so a trap set now and activated next turn is never counted twice.
    fn note(&mut self, v: &View, index: usize, watch: Id) {
        if v.actor != 0 {
            return;
        }
        let a = v.actions[index];
        let enabled = v.via_id(a) == watch as i32;
        if !enabled && v.source(a) != watch as i32 {
            return;
        }
        let set = a.verb == Verb::Set || a.verb == Verb::Summon && a.guard;
        let verb = match a.verb {
            _ if set => "úp",
            Verb::Summon => "gọi thường",
            Verb::Special => "gọi đặc biệt",
            Verb::Fuse => "gọi từ bộ phụ",
            Verb::Ritual | Verb::Merge if enabled => "kích hoạt phép",
            Verb::Merge => "gọi bằng phép Dung hợp",
            Verb::Ritual => "gọi bằng Nghi lễ",
            Verb::Scale => "đặt thang",
            Verb::Pendulum => "gọi Pendulum",
            Verb::Cast | Verb::Open => "kích hoạt",
            Verb::Flip => "lật",
            Verb::Trigger | Verb::Hand => "đáp trả bằng",
            _ => return,
        };
        if set {
            self.sets += 1;
        } else {
            self.plays += 1;
        }
        if self.log.len() < 2 {
            self.log.push(format!(
                "Lượt {} • Bộ thử {verb} {}.",
                v.turn,
                card(watch).name
            ));
        }
    }
}

// The public cue carries a name but not the action that was stopped. The same
// monster may already have arrived and be attacking. Read the pending link
// before resolution, matching the seat too in case of a mirror match.
fn cancelled_action(view: &View, cue: &Cue) -> String {
    let Some(name) = cue.text.strip_prefix("Bị chặn • ") else {
        return cue.text.clone(); // Preserve a lost target or any other reason.
    };
    let link = view
        .chain
        .iter()
        .find(|link| link.side == cue.side && link.id == cue.id);
    let action = match link.map(|link| link.verb) {
        Some(Verb::Attack) => "Đòn đánh của",
        Some(Verb::Summon | Verb::Fuse | Verb::Special | Verb::Pendulum) => "Lần gọi",
        Some(Verb::Cast | Verb::Open | Verb::Merge | Verb::Ritual) => "Phép",
        Some(Verb::Trigger | Verb::Hand) => "Đáp trả bằng",
        _ => return cue.text.clone(),
    };
    format!("{action} {name} bị chặn.")
}

fn game(
    config: &Config,
    home: &Deck,
    watch: Id,
    seed: u64,
    first: usize,
    budget: &mut usize,
) -> Result<Example, Issue> {
    let mut game = Game::start([home.clone(), config.away.clone()], seed, first)
        .map_err(|_| Issue::new("home", "Bộ thử không vượt qua kiểm tra trước khi chia bài."))?;
    let mut stats = Tally::default();
    while !game.over() && game.revision() < Replay::MAX_MOVES {
        *budget = budget
            .checked_sub(1)
            .ok_or_else(|| Issue::new("pairs", "Loạt thử quá dài. Hãy giảm số cặp rồi thử lại."))?;
        let v = game.view(game.actor());
        let Some(index) = decide_level(&v, config.bot) else {
            break;
        };
        let Some(&act) = v.actions.get(index) else {
            break;
        };
        if game.play(act).is_err() {
            break;
        }
        stats.note(&v, index, watch);
        if stats.log.len() < 2 {
            if let Some(e) = game
                .events()
                .iter()
                .find(|e| e.side == 0 && e.id == watch as i32 && e.kind == "cancel")
            {
                stats
                    .log
                    .push(format!("Lượt {} • {}", v.turn, cancelled_action(&v, e)));
            }
        }
    }
    let verdict = match game.winner() {
        0 => "Bộ thử thắng",
        1 => "Đối thủ thắng",
        -1 => "Hai bộ hòa",
        _ => "Ván thử bị gián đoạn",
    };
    let reason = game
        .events()
        .iter()
        .find(|e| e.kind == "finish")
        .map(|e| e.text.as_str())
        .unwrap_or("Chưa có kết quả");
    stats
        .log
        .push(format!("Lượt {} • {verdict} ({reason}).", game.turn()));
    Ok(Example {
        seed: format!("{seed:016x}"),
        first,
        winner: game.winner(),
        turns: game.turn(),
        moves: game.revision(),
        plays: stats.plays,
        sets: stats.sets,
        log: stats.log,
    })
}

impl Report {
    pub fn failed(&self) -> bool {
        self.before.errors + self.after.errors != 0
    }
    pub fn exposure(&self) -> Option<String> {
        let n = self.after.played_games;
        let games = self.after.games;
        if n == 0 {
            Some("Máy chưa trực tiếp dùng lá thử. Hãy đổi bộ đối thủ hoặc seed để quan sát hiệu ứng.".into())
        } else if n * 4 < games {
            Some(format!("Máy chỉ trực tiếp dùng lá thử trong {n}/{games} ván. Cần thêm mẫu trước khi đánh giá."))
        } else {
            None
        }
    }
}

pub fn compare(config: Config, base: Id, candidate: Card) -> Result<Report, Issue> {
    let (trial, proxy) =
        studio::trial(config.home, candidate).map_err(|msg| Issue::new("code", msg))?;
    let mut before = Summary::default();
    let mut after = Summary::default();
    let mut changed = 0;
    let mut budget = MAX_BATCH_MOVES;
    for first in 0..=1 {
        let mut sample = None;
        let mut score = -1;
        for pair in 0..config.pairs {
            let seed = config.seed.wrapping_add(u64::from(pair));
            let a = game(&config, config.home, base, seed, first, &mut budget)?;
            let b = game(&config, &trial, proxy, seed, first, &mut budget)?;
            before.record(&a);
            after.record(&b);
            let different = a.winner >= -1 && b.winner >= -1 && a.winner != b.winner;
            changed += u32::from(different);
            // Keep corresponding trials on both sides. Prefer one where the
            // card was actually played, then the earliest matching seed.
            let rank =
                4 * i32::from(b.plays > 0) + 2 * i32::from(a.plays > 0) + i32::from(different);
            if rank > score {
                score = rank;
                sample = Some((a, b));
            }
        }
        if let Some((a, b)) = sample {
            before.examples.push(a);
            after.examples.push(b);
        }
    }
    Ok(Report {
        before,
        after,
        changed,
    })
}
