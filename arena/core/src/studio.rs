//! One ephemeral print per standalone Studio instance. The official catalog,
//! IDs and presets stay immutable. No setter is exported through the game ABI.
use super::{catalog, role, Card, Deck, Id, Kind, Skill};
use std::sync::OnceLock;

struct Trial {
    slot: Id,
    original: Id,
    card: Card,
}

static TRIAL: OnceLock<Trial> = OnceLock::new();
// Only this private clone of the home deck is projected. A mirror opponent
// uses the same official deck ID, but never gets a draft. No tape is exported.
const MARKER: &str = "\0Studio";

pub(crate) fn piece_id(deck: &Deck, id: Id) -> Id {
    if deck.name == MARKER {
        if let Some(t) = TRIAL.get().filter(|t| t.original == id) {
            return t.slot;
        }
    }
    id
}

pub(super) fn print(id: Id) -> Option<&'static Card> {
    TRIAL.get().filter(|t| t.slot == id).map(|t| &t.card)
}

/// Recompute the engine's public print after the editor validates its fields.
pub fn describe(card: &mut Card) {
    card.kind = card.skill.kind();
    card.aim = card.skill.aim();
    card.title = card.skill.label();
    card.speed = if card.style == "counter" {
        3
    } else if card.kind == Kind::Trap || card.style == "quickplay" {
        2
    } else {
        1
    };
    card.role = role(card.skill, card.route, card.level, card.extra);
    card.recipe = card.recipe_text();
    card.text = card.rules_text();
}

/// The slot is used for Piece and View only, never registered as a catalog ID.
/// Project before shuffling so the engine's ordinary opening-hand rule applies.
pub fn trial(deck: &Deck, card: Card) -> Result<(Deck, Id), &'static str> {
    let db = catalog();
    let original = db.code(&card.code).ok_or("Không có mã mẫu.")?;
    let base = &db.cards[original];
    if db.preset(&deck.id) != Some(deck)
        || base.id != card.id
        || base.extra != card.extra
        || base.skill == Skill::Archive
        || card.skill == Skill::Archive
        || !deck.main.iter().chain(&deck.extra).any(|s| s == &base.id)
    {
        return Err("Không thể thay lá này vào bộ đã chọn.");
    }
    let slot = db.cards.len();
    TRIAL
        .set(Trial {
            slot,
            original,
            card,
        })
        .map_err(|_| "Mỗi cấu hình thử cần một phiên Studio mới.")?;
    let mut clone = deck.clone();
    clone.name = MARKER.into();
    Ok((clone, slot))
}
