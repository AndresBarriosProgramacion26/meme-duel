// Cho màn Xây bộ: "phải sở hữu lá" (DESIGN.md mục 0, người dùng chốt). Đọc bộ sưu tập gacha trong localStorage.
import { HELD, RENAMED_IDS as RENAMED } from '../../cards/identity';

export const SAVE_KEY = 'meme-duel:gacha:v1';
export const MAX_COPIES = 3;

/** Đọc số bản đang có theo id (cộng mọi finish). Không có save / localStorage bị chặn → mọi lá 0 bản. */
export function ownedCopies(store: Pick<Storage, 'getItem'> | null = safeStorage()): (id: string) => number {
  let cards: Record<string, Record<string, number>> = {};
  try {
    const s = JSON.parse(store?.getItem(SAVE_KEY) ?? 'null');
    if (s && typeof s.cards === 'object' && s.cards) cards = s.cards;
  } catch { /* save hỏng: coi như chưa có lá nào */ }
  const sum = (x?: Record<string, number>) => Object.values(x ?? {}).reduce((a, b) => a + (Number.isFinite(b) ? b : 0), 0);
  // bản lưu cũ chưa mở lại gacha vẫn giữ id cũ: cộng vào id mới (giống RENAMED_IDS trong gacha.ts)
  const old = new Map(Object.entries(RENAMED).map(([from, to]) => [to, from]));
  return (id) => sum(cards[id]) + (old.has(id) ? sum(cards[old.get(id)!]) : 0);
}

/** Bản đã có của lá tạm rút vẫn được đếm trong bộ sưu tập. */
export const deckLimit = (owned: (id: string) => number, id: string) =>
  HELD.has(id) ? 0 : Math.min(MAX_COPIES, owned(id));

function safeStorage(): Storage | null {
  try { return localStorage; } catch { return null; }
}
