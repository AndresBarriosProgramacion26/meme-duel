// Logic gacha thuần (không DOM): pack, tỉ lệ, bảo hiểm, finish, ví, bộ sưu tập, chế tạo.
// Số liệu và lý do: docs/gacha/DESIGN.md. Không có thanh toán tiền thật: mọi tiền tệ chỉ nhận qua chơi.
import { RENAMED_IDS, PENDING_ART, HELD } from '../../cards/identity';
import { HIDDEN_SYSTEMS } from '../../cards/hidden';
import type { GachaCard, Rarity } from './catalog';

// ─────────── Hằng số (DESIGN.md mục 3–5) ───────────
export const PACK_SIZE = 8;
export const PACK_PRICE = 100; // Like
/** Tỉ lệ ô 1–7 và ô 8 (ô 8 bảo đảm R+). Giống Master Duel. */
export const SLOT_RATES: Record<'normal' | 'last', Record<Rarity, number>> = {
  normal: { N: 0.55, R: 0.35, SR: 0.075, UR: 0.025 },
  last: { N: 0, R: 0.9, SR: 0.075, UR: 0.025 },
};
/** Mỗi PITY_SR pack (đếm dồn, không cần mua 10 một lần) thì ô 8 bảo đảm SR+. */
export const PITY_SR = 10;
/** Quá PITY_UR pack liên tiếp không ra UR thì ô 8 của pack kế bảo đảm UR. */
export const PITY_UR = 20;

export type Finish = 'base' | 'glossy' | 'royal' | 'gold' | 'meme';
export const FINISHES: Finish[] = ['base', 'glossy', 'royal', 'gold', 'meme'];
export const FINISH_LABEL: Record<Finish, string> = {
  base: 'Thường', glossy: 'Bóng', royal: 'Hoàng Gia', gold: 'Vàng Kim', meme: 'Khung Meme',
};
/** Xác suất finish theo độ hiếm (phần còn lại là base). N/R chỉ có Bóng. */
export const FINISH_RATES: Record<Rarity, Partial<Record<Finish, number>>> = {
  N: { glossy: 0.04 },
  R: { glossy: 0.05 },
  SR: { glossy: 0.09, royal: 0.02, gold: 0.006 },
  UR: { glossy: 0.09, royal: 0.03, gold: 0.01, meme: 0.004 },
};

/** Bụi Meme: 1 loại cho mọi bậc (đơn giản hơn 4 loại CP của Master Duel). */
export const DUST_FROM: Record<Rarity, number> = { N: 5, R: 20, SR: 50, UR: 200 };
export const DUST_COST: Record<Rarity, number> = { N: 20, R: 60, SR: 200, UR: 800 };
export const FINISH_DUST_MUL: Record<Finish, number> = { base: 1, glossy: 1.5, royal: 3, gold: 5, meme: 8 };
export const MAX_COPIES = 3;

/** Nguồn Like cho nút giả lập của demo. Nguồn thật: src/economy/ (docs/economy/DESIGN.md); giữ số khớp với đó. */
export const EARN = { win: 20, loss: 10, firstWin: 50, mission: 30, duelCapPerDay: 150, missionsPerDay: 3, newPlayer: 1000 };

// ─────────── Pack ───────────
export interface PackDef { id: string; name: string; blurb: string; hue: number; filter: (c: GachaCard) => boolean }

// Dùng cùng điều kiện cho mặt gói, số lá hiển thị và kết quả mở.
const canDrop = (c: GachaCard) => !HELD.has(c.id) && !PENDING_ART.has(c.code);
const packOffer = (p: PackDef): PackDef => ({ ...p, filter: c => canDrop(c) && p.filter(c) });

const SETS: [string, string, string, number][] = [
  ['v1', 'Gói Gốc', '165 lá đầu tiên: 5 hệ Việt, meme quốc tế, Bị Phong Ấn', 42],
  ['exp-01', 'Bốn Hệ Mới', 'Brainrot, Mèo Meme, Sinh Viên, Tổng Tài', 280],
  ['exp-02', 'Lá Chế Pinterest', '31 ý tưởng từ lá Yu-Gi-Oh chế', 330],
  ['exp-03', 'Mở Khoá', 'Brainrot gốc, nhân vật, người thật, concert', 0],
  ['exp-04', 'Túi Thần Kỳ', 'Doraemon và các vũ trụ khác', 200],
];
const ARCHS: [string, string, number][] = [
  ['ai-hoi', 'Ai Hỏi', 48], ['lat-keo', 'Lật Kèo', 270], ['ca-khia', 'Cà Khịa', 10], ['toang', 'Toang', 210],
  ['hoi-ae', 'Hội Anh Em', 30], ['brainrot', 'Brainrot', 300], ['meo', 'Mèo Meme', 170], ['sinh-vien', 'Sinh Viên', 230], ['tong-tai', 'Tổng Tài', 355],
];
export const PACKS: PackDef[] = [
  ...SETS.map(([set, name, blurb, hue]) => ({ id: `set:${set}`, name, blurb, hue, filter: (c: GachaCard) => c.set === set })),
  ...ARCHS.filter(([tag]) => !HIDDEN_SYSTEMS.has(tag)).map(([tag, name, hue]) => ({ id: `he:${tag}`, name: `Hệ ${name}`, blurb: `Chỉ lá mang tag ${name}`, hue, filter: (c: GachaCard) => c.tags.includes(tag) })),
].map(packOffer);

/** Pack cho toàn kho: 1 gói Tổng Hợp + 1 gói cho mỗi hệ đủ lớn (≥ 12 lá), hệ đông lá đứng trước. `PACKS` ở trên giữ cho mã cũ (economy). */
export function packsFor(catalog: GachaCard[], names: Map<string, string>): PackDef[] {
  // Một hệ đủ 12 lá vẫn có gói riêng khi vài lá chơi được đang chờ ảnh.
  const count = new Map<string, number>();
  for (const c of catalog) {
    const tag = c.tags[0];
    if (tag && !HELD.has(c.id)) count.set(tag, (count.get(tag) ?? 0) + 1);
  }
  const hue = (t: string) => [...t].reduce((h, ch) => (h * 31 + ch.charCodeAt(0)) % 360, 7);
  const he = [...count].filter(([t, n]) => n >= 12 && t !== 'phong-an').sort((a, b) => b[1] - a[1]);
  return [
    { id: 'all', name: 'Gói Tổng Hợp', blurb: `Gồm ${catalog.filter(canDrop).length} lá thuộc mọi hệ`, hue: 42, filter: () => true },
    ...he.map(([t]) => {
      const name = names.get(t) ?? t;
      return { id: `he:${t}`, name: `Hệ ${name}`, blurb: `Chỉ lá hệ ${name}`, hue: hue(t), filter: (c: GachaCard) => c.tags.includes(t) };
    }),
  ].map(packOffer);
}

export interface Pull { card: GachaCard; finish: Finish; isNew: boolean }

type Rng = () => number;

function pickRarity(rates: Record<Rarity, number>, rng: Rng): Rarity {
  let x = rng();
  for (const r of ['UR', 'SR', 'R', 'N'] as Rarity[]) { if ((x -= rates[r]) < 0) return r; }
  return 'N';
}

/** Bậc hiếm nhất mà pool có, không cao hơn `want` (pack Túi Thần Kỳ chưa có UR thì rơi xuống SR). */
function poolOf(pool: GachaCard[], want: Rarity): GachaCard[] {
  const order: Rarity[] = ['UR', 'SR', 'R', 'N'];
  for (const r of order.slice(order.indexOf(want))) { const xs = pool.filter((c) => c.rarity === r); if (xs.length) return xs; }
  return pool;
}

export function rollFinish(r: Rarity, rng: Rng): Finish {
  let x = rng();
  for (const f of ['meme', 'gold', 'royal', 'glossy'] as Finish[]) { const p = FINISH_RATES[r][f] ?? 0; if ((x -= p) < 0) return f; }
  return 'base';
}

// ─────────── Trạng thái người chơi (lưu localStorage) ───────────
export interface SaveData {
  v: 1;
  likes: number;
  dust: number;
  /** "id" → số bản theo finish. */
  cards: Record<string, Partial<Record<Finish, number>>>;
  pity: { sinceSR: number; sinceUR: number };
  day: { date: string; duelLikes: number; missions: number; firstWin: boolean };
  /** Lịch sử ngắn để kiểm chứng tỉ lệ khi chơi thử. */
  opened: number;
  /** Tag hệ đã nhận bộ khởi đầu (mỗi người 1 lần). */
  starter?: string;
}

// ─────────── Bộ khởi đầu (DESIGN.md mục 4a) ───────────
export const STARTER_MAIN = 40;
export const STARTER_EXTRA_SR = 2;
const RANK_OF: Record<Rarity, number> = { N: 0, R: 1, SR: 2, UR: 3 };
const STARTER_COPIES: Record<Rarity, number> = { N: 3, R: 2, SR: 1, UR: 0 };
const isExtra = (c: GachaCard) => ['fusion', 'synchro', 'xyz', 'link'].includes(c.monsterType ?? '');

/** Bộ 40 lá Main + Extra không UR của 1 hệ: N ×3, R ×2, SR ×1, lấy bậc thấp trước tới khi đủ 40. Không có UR để gacha vẫn còn ý nghĩa. */
export function starterDeck(catalog: GachaCard[], tag: string): Map<string, number> {
  const pool = catalog.filter((c) => canDrop(c) && c.tags.includes(tag) && c.rarity !== 'UR');
  const order: Rarity[] = ['N', 'R', 'SR'];
  const deck = new Map<string, number>();
  let main = 0;
  for (const r of order) for (const c of pool.filter((x) => x.rarity === r && !isExtra(x))) {
    if (main >= STARTER_MAIN) break;
    const n = Math.min(STARTER_COPIES[r], STARTER_MAIN - main);
    deck.set(c.id, n);
    main += n;
  }
  // Extra: mọi lá N/R, tối đa STARTER_EXTRA_SR lá SR (hệ nhỏ có nhiều SR Extra, tặng hết thì đủ bộ ngay ngày 0 — mô phỏng của economy)
  let sr = 0;
  for (const c of pool.filter(isExtra).sort((a, b) => RANK_OF[a.rarity] - RANK_OF[b.rarity])) {
    if (c.rarity === 'SR' && sr++ >= STARTER_EXTRA_SR) continue;
    deck.set(c.id, 1);
  }
  return deck;
}

/** Chỉ tính lượt nhận khi bộ khởi đầu có lá để trao. */
export function claimStarter(s: SaveData, catalog: GachaCard[], tag: string): boolean {
  if (s.starter) return false;
  const deck = starterDeck(catalog, tag);
  if (!deck.size) return false;
  for (const [id, n] of deck) add(s, id, 'base', n);
  s.starter = tag;
  return true;
}

export const today = () => new Date().toISOString().slice(0, 10);
export const fresh = (): SaveData => ({
  v: 1, likes: EARN.newPlayer, dust: 0, cards: {}, pity: { sinceSR: 0, sinceUR: 0 },
  day: { date: today(), duelLikes: 0, missions: 0, firstWin: false }, opened: 0,
});

export const copies = (s: SaveData, id: string) => Object.values(s.cards[id] ?? {}).reduce((a, b) => a + (b ?? 0), 0);

/** Mở 1 pack: trừ Like, cập nhật pity và bộ sưu tập. Trả null nếu không đủ Like. */
export function openPack(s: SaveData, pack: PackDef, catalog: GachaCard[], rng: Rng = Math.random): Pull[] | null {
  if (s.likes < PACK_PRICE) return null;
  // Có thể nhận PackDef riêng do người gọi truyền vào.
  const pool = catalog.filter(c => canDrop(c) && pack.filter(c));
  if (!pool.length) return null;
  s.likes -= PACK_PRICE;
  s.opened++;
  s.pity.sinceSR++;
  s.pity.sinceUR++;
  const pulls: Pull[] = [];
  for (let i = 0; i < PACK_SIZE; i++) {
    const last = i === PACK_SIZE - 1;
    let r = pickRarity(SLOT_RATES[last ? 'last' : 'normal'], rng);
    if (last && s.pity.sinceUR >= PITY_UR) r = 'UR';
    else if (last && s.pity.sinceSR >= PITY_SR && (r === 'R' || r === 'N')) r = 'SR';
    const xs = poolOf(pool, r);
    const card = xs[Math.floor(rng() * xs.length)]!;
    const finish = rollFinish(card.rarity, rng);
    pulls.push({ card, finish, isNew: copies(s, card.id) === 0 && !pulls.some((p) => p.card.id === card.id) });
  }
  if (pulls.some((p) => p.card.rarity === 'UR')) s.pity.sinceUR = 0;
  if (pulls.some((p) => p.card.rarity === 'SR' || p.card.rarity === 'UR')) s.pity.sinceSR = 0;
  for (const p of pulls) add(s, p.card.id, p.finish);
  return pulls;
}

function add(s: SaveData, id: string, f: Finish, n = 1) {
  const e = (s.cards[id] ??= {});
  e[f] = (e[f] ?? 0) + n;
  if (!e[f]) delete e[f];
  if (!Object.keys(e).length) delete s.cards[id];
}

/** Phá 1 bản (finish chỉ định). */
export function dismantle(s: SaveData, c: GachaCard, f: Finish): boolean {
  if (HELD.has(c.id) || !s.cards[c.id]?.[f]) return false;
  add(s, c.id, f, -1);
  s.dust += Math.round(DUST_FROM[c.rarity] * FINISH_DUST_MUL[f]);
  return true;
}

/** Tạo 1 bản (finish do may rủi như mở pack). */
export function craft(s: SaveData, c: GachaCard, rng: Rng = Math.random): Finish | null {
  if (HELD.has(c.id) || s.dust < DUST_COST[c.rarity] || copies(s, c.id) >= MAX_COPIES) return null;
  s.dust -= DUST_COST[c.rarity];
  const f = rollFinish(c.rarity, rng);
  add(s, c.id, f);
  return f;
}

/** Phá mọi bản dư quá 3, phá bản thường trước, giữ bản có finish. Trả số bụi nhận. */
export function dismantleExtras(s: SaveData, catalog: GachaCard[]): number {
  const before = s.dust;
  for (const c of catalog) {
    if (HELD.has(c.id)) continue;
    for (const f of FINISHES) {
      while (copies(s, c.id) > MAX_COPIES && s.cards[c.id]?.[f]) dismantle(s, c, f);
    }
  }
  return s.dust - before;
}

function rollDay(s: SaveData) {
  if (s.day.date !== today()) s.day = { date: today(), duelLikes: 0, missions: 0, firstWin: false };
}

/** Ghi kết quả trận (thắng/thua). Đầu hàng không gọi hàm này. Trả số Like nhận. */
export function earnDuel(s: SaveData, won: boolean): number {
  rollDay(s);
  let got = Math.min(won ? EARN.win : EARN.loss, EARN.duelCapPerDay - s.day.duelLikes);
  s.day.duelLikes += got;
  if (won && !s.day.firstWin) { s.day.firstWin = true; got += EARN.firstWin; }
  s.likes += got;
  return got;
}

export function earnMission(s: SaveData): number {
  rollDay(s);
  if (s.day.missions >= EARN.missionsPerDay) return 0;
  s.day.missions++;
  s.likes += EARN.mission;
  return EARN.mission;
}

// ─────────── Lưu / xuất / nhập ───────────
export const STORAGE_KEY = 'meme-duel:gacha:v1';

export function load(storage: Pick<Storage, 'getItem'> | null): SaveData {
  try {
    const raw = storage?.getItem(STORAGE_KEY);
    return raw ? parseSave(raw) : fresh();
  } catch {
    return fresh();
  }
}

export function save(storage: Pick<Storage, 'setItem'> | null, s: SaveData): void {
  try { storage?.setItem(STORAGE_KEY, JSON.stringify(s)); } catch { /* chế độ riêng tư: chỉ mất lưu, không mất phiên */ }
}

/** Kiểm tra dữ liệu nhập từ ngoài (file người dùng dán vào). Ném lỗi tiếng Việt nếu sai dạng. */
export function parseSave(text: string): SaveData {
  const d = JSON.parse(text) as SaveData;
  const num = (x: unknown) => typeof x === 'number' && Number.isFinite(x) && x >= 0;
  if (d?.v !== 1 || !num(d.likes) || !num(d.dust) || typeof d.cards !== 'object' || d.cards === null) throw new Error('File không phải bản lưu bộ sưu tập Meme Duel.');
  for (const [id, e] of Object.entries(d.cards)) {
    if (typeof id !== 'string' || typeof e !== 'object' || e === null) throw new Error('Bản lưu hỏng ở lá ' + id);
    for (const [f, n] of Object.entries(e)) if (!FINISHES.includes(f as Finish) || !num(n)) throw new Error('Bản lưu hỏng ở lá ' + id);
  }
  for (const [from, to] of Object.entries(RENAMED_IDS)) {
    const old = d.cards[from];
    if (!old) continue;
    const cur = (d.cards[to] ??= {});
    for (const [f, n] of Object.entries(old)) cur[f as Finish] = (cur[f as Finish] ?? 0) + (n ?? 0);
    delete d.cards[from];
  }
  return { ...fresh(), ...d, pity: { ...fresh().pity, ...d.pity }, day: { ...fresh().day, ...d.day } };
}

export { RENAMED_IDS } from '../../cards/identity';
