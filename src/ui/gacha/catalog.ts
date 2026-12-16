// Đọc kho bài thật từ các file Markdown trong docs/ (card-list-v1.md, cards/expansion-0x.md) và gán độ hiếm.
// Hàm thuần: nhận chuỗi Markdown, trả CardView. Trang demo nạp file bằng `?raw` của Vite; script
// design/gacha/gen-rarity.mjs dùng cùng file này (Node chạy thẳng .ts) để sinh bảng độ hiếm trong DESIGN.md.
// shortcut: đọc bảng Markdown thay cho dữ liệu CardDef của engine; khi src/cards có đủ 402 lá thì đổi sang đó.
// File này cố ý không import tương đối (chỉ `import type`) để Node chạy được không cần bundler.
import { catalogIdentity, CROSSOVER_TAGS, printedTitle } from '../../cards/identity';
import { isHidden } from '../../cards/hidden';
import type { CardView, LinkArrow } from '../card/types';

export type Rarity = 'N' | 'R' | 'SR' | 'UR';
export const RARITIES: Rarity[] = ['N', 'R', 'SR', 'UR'];

export interface GachaCard extends CardView {
  /** Mã theo registry: AH-01, AH-E1, BR-03, CP22… */
  code: string;
  /** File nguồn, dùng làm "đợt" cho pack theo đợt. */
  set: string;
  meme?: string;
  rarity: Rarity;
  /** Lý do chọn độ hiếm (hiện trong DESIGN.md và màn bộ sưu tập). */
  why: string;
  /** Điểm nổi bật đã tính (để chọn lá nâng lên UR cho hệ chưa có UR). */
  pts?: number;
}

/** Hệ → tag + thuộc tính + tộc, khớp `ARCH` trong docs/balance/build.mjs (thuộc tính đổi sang tên của labels.ts). */
const ARCH: Record<string, { attribute: string; race: string; code: string }> = {
  'ai-hoi': { attribute: 'light', race: 'Người Hóng', code: 'AH' },
  'lat-keo': { attribute: 'dark', race: 'Dân Quay Xe', code: 'LK' },
  'ca-khia': { attribute: 'fire', race: 'Anh Hùng Bàn Phím', code: 'CK' },
  toang: { attribute: 'water', race: 'Dân Văn Phòng', code: 'TG' },
  'hoi-ae': { attribute: 'earth', race: 'Anh Em Xã Hội', code: 'AE' },
  brainrot: { attribute: 'dark', race: 'Brainrot', code: 'BR' },
  meo: { attribute: 'light', race: 'Hoàng Thượng', code: 'MM' },
  'sinh-vien': { attribute: 'earth', race: 'Sinh Viên', code: 'SV' },
  'tong-tai': { attribute: 'fire', race: 'Tổng Tài', code: 'TT' },
  doraemon: { attribute: 'water', race: 'Bảo Bối', code: 'DO' },
  'trung-lap': { attribute: 'wind', race: 'Cư Dân Mạng', code: 'TL' },
  'phong-an': { attribute: 'divine', race: 'Cư Dân Mạng', code: 'X' },
};

/** Chữ tiếng Việt (tên hệ trong cột "Hệ" hoặc tiêu đề mục) → tag. Thứ tự quan trọng: khớp cụm dài trước. */
const HE: [RegExp, string][] = [
  [/ai hỏi/i, 'ai-hoi'],
  [/lật kèo/i, 'lat-keo'],
  [/cà khịa/i, 'ca-khia'],
  [/toang/i, 'toang'],
  [/hội (ae|anh em)/i, 'hoi-ae'],
  [/brainrot/i, 'brainrot'],
  [/mèo/i, 'meo'],
  [/sinh viên/i, 'sinh-vien'],
  [/tổng tài/i, 'tong-tai'],
  [/doraemon|túi thần kỳ/i, 'doraemon'],
  [/phong ấn/i, 'phong-an'],
  [/trung lập/i, 'trung-lap'],
];

const ATTR_VI: [RegExp, string][] = [
  [/ánh sáng/i, 'light'], [/bóng tối/i, 'dark'], [/lửa/i, 'fire'], [/nước/i, 'water'], [/đất/i, 'earth'], [/gió/i, 'wind'], [/thần/i, 'divine'],
];

const clean = (s: string) =>
  s.replace(/\*\*|__|`/g, '').replace(/\*([^*]*)\*/g, '$1').replace(/\s*\[(S|P|KĐ|OLDER)[^\]]*\]/g, '').trim();

const slug = (s: string) =>
  s.normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/gi, 'd').toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');

const tagsIn = (s: string) => {
  const out: string[] = [];
  for (const [re, t] of HE) if (re.test(s) && !out.includes(t)) out.push(t);
  for (const m of s.matchAll(/`([a-z-]+)`/g)) if (ARCH[m[1]!] && !out.includes(m[1]!)) out.push(m[1]!);
  return out;
};

const ARROW: Record<string, LinkArrow> = { '↖': 'tl', '↑': 't', '↗': 'tr', '←': 'l', '→': 'r', '↙': 'bl', '↓': 'b', '↘': 'br' };

/** Dựng phần loại + chỉ số. Trả null nếu dòng không phải lá (bảng khác lọt vào). */
function typeAndStats(loai: string, stats: string): Partial<CardView> | null {
  const l = loai.replace(/\*\*|`/g, '').trim(); // không dùng clean(): nó xoá "[S8]" của Pendulum như ký hiệu nguồn
  const s = clean(stats);
  const num = (re: RegExp, src = l) => { const m = re.exec(src); return m ? Number(m[1]) : undefined; };
  const st = /(\?|\d+)\s*\/\s*(\?|\d+)/.exec(s);
  const atk = st ? (st[1] === '?' ? 0 : Number(st[1])) : undefined;
  const def = st ? (st[2] === '?' ? 0 : Number(st[2])) : undefined;
  if (/^Phép/.test(l)) {
    const sub = /Nhanh/.test(l) ? 'quickplay' : /Duy trì/.test(l) ? 'continuous' : /Sân/.test(l) ? 'field'
      : /Trang bị/.test(l) ? 'equip' : /Nghi lễ/.test(l) ? 'ritual' : 'normal';
    return { kind: 'spell', subtype: sub };
  }
  if (/^Bẫy/.test(l)) return { kind: 'trap', subtype: /Phản/.test(l) ? 'counter' : /Duy trì/.test(l) ? 'continuous' : 'normal' };
  if (/Link-(\d)/.test(l)) {
    const arrows = [...s].map((ch) => ARROW[ch]).filter(Boolean) as LinkArrow[];
    return { kind: 'monster', monsterType: 'link', linkRating: num(/Link-(\d)/), atk: num(/^(\d+)/, s), linkArrows: arrows };
  }
  if (/Xyz/.test(l) || /^R\d/.test(s)) return { kind: 'monster', monsterType: 'xyz', rank: num(/R(\d+)/, l) ?? num(/R(\d+)/, s), atk, def };
  const ex = /Fusion|Dung hợp/.test(l) ? 'fusion' : /Synchro|Đồng bộ/.test(l) ? 'synchro' : /Nghi lễ/.test(l) ? 'ritual' : null;
  const level = num(/L(\d+)/, s) ?? num(/L(\d+)/);
  if (ex) return { kind: 'monster', monsterType: ex, level, atk, def };
  if (/^(Q|QT|Tuner|P\[)/.test(l) || /Tuner|P\[S/.test(l)) {
    if (level === undefined) return null;
    const pend = /P\[S(\d+)\]/.exec(l);
    return {
      kind: 'monster',
      monsterType: /^QT\b/.test(l) ? 'normal' : 'effect',
      tuner: /Tuner/.test(l) || undefined,
      pendulum: pend ? true : undefined,
      pendulumScale: pend ? Number(pend[1]) : undefined,
      level, atk, def,
    };
  }
  return null;
}

type Raw = Omit<GachaCard, 'rarity' | 'why'>;

/** Mã hàng trong bộ gốc dùng số thứ tự theo hệ. Giữ mã có sẵn của các bản mở rộng. */
export function printedCode(code: string, section: string): string {
  if (!/^[ER]?\d+$/.test(code)) return code;
  const prefix = (ARCH[tagsIn(section)[0] ?? ''] ?? ARCH['trung-lap']!).code;
  return prefix + '-' + code.padStart(2, '0');
}

/** Đọc 1 file Markdown. `set` = tên đợt (vd. "v1", "exp-01"). */
export function parseCardMarkdown(md: string, set: string): Raw[] {
  const out: Raw[] = [];
  let section = '';
  let secTag = '';
  let secAttr: { attribute: string; race: string } | null = null;
  let cols: string[] | null = null;
  for (const line of md.split(/\r?\n/)) {
    if (line.startsWith('## ') || line.startsWith('### ')) {
      if (line.startsWith('## ')) {
        section = line;
        // hệ mới (đợt 05+) ghi tag trong tiêu đề: "## 1. Hệ BỘ TỘC MIXI — tag `mixi` (…)" hoặc "## Mèo Meme (`meo`)"
        secTag = /`([a-z0-9-]+)`/.exec(line)?.[1] ?? '';
        secAttr = null;
      }
      cols = null;
      continue;
    }
    const at = /^\*\*Thuộc tính:\*\*\s*([^·(]+).*?\*\*Tộc:\*\*\s*([^(·]+)/u.exec(line);
    if (at) { const a = ATTR_VI.find(([re]) => re.test(at[1]!))?.[1]; if (a) secAttr = { attribute: a, race: clean(at[2]!) }; }
    if (!line.startsWith('|')) { cols = null; continue; }
    const cells = line.split('|').slice(1, -1).map((c) => c.trim());
    if (/^-+$/.test(cells[0] ?? '')) continue;
    if (cells[0] === '#') { cols = cells.includes('Loại') && cells.includes('Chỉ số') ? cells : null; continue; }
    if (!cols) continue;
    const get = (k: string) => { const i = cols!.indexOf(k); return i < 0 ? '' : cells[i] ?? ''; };
    const t = typeAndStats(get('Loại'), get('Chỉ số'));
    if (!t) continue;
    const name = clean(get('Tên'));
    const tags = CROSSOVER_TAGS.get(clean(cells[0]!))?.slice() ?? tagsIn(get('Hệ') + ' ' + get('Nối') + ' ' + get('Loại'));
    if (!tags.length || tags[0] === 'trung-lap') {
      const fromSection = secTag || tagsIn(section)[0];
      if (fromSection && !tags.includes(fromSection)) tags.unshift(fromSection);
    }
    if (!tags.length) tags.push('trung-lap');
    const main = tags.find((x) => x !== 'trung-lap') ?? tags[0]!;
    const a = ARCH[main] ?? secAttr ?? ARCH['trung-lap']!;
    const code = printedCode(clean(cells[0]!), section);
    const eff = clean(get('Hiệu ứng'));
    const card: Raw = {
      id: slug(name),
      code,
      set,
      name,
      tags: tags.filter((x) => x !== 'trung-lap'),
      ...t,
      ...(t.kind === 'monster' ? { attribute: a.attribute, race: a.race } : {}),
      // bỏ link nguồn trong cột meme ("…: https://www.pinterest…", "· ảnh: https://…") để ô ảnh tạm chỉ hiện tên meme
      meme: clean(get('Meme gốc')).replace(/\s*(?:[·:,]\s*)?(?:ảnh:\s*)?<?https?:\/\/\S+/g, '').trim() || undefined,
    } as Raw;
    const split = card.pendulum ? /^(.*?)\s*\*\*Quái:\*\*\s*(.*)$/.exec(get('Hiệu ứng')) : null;
    if (split) {
      card.pendulumText = clean(split[1]!.replace(/^\*\*Pendulum\*\*\s*/, ''));
      card.text = clean(split[2]!).replace(/^./, (ch) => ch.toUpperCase());
    } else if (card.monsterType === 'normal') card.flavor = eff.replace(/^\(Không hiệu ứng\.\)\s*/, '').replace(/^"|"$/g, '');
    else card.text = eff;
    out.push(card);
  }
  return out;
}

// ─────────────────────────── Độ hiếm ───────────────────────────
// Tiêu chí (DESIGN.md mục 2). Tính điểm "nổi bật", rồi chia ngưỡng; bảng OVERRIDE chỉnh tay cho meme siêu nổi.

const EXTRA = new Set(['fusion', 'synchro', 'xyz', 'link']);

/** Meme nổi tiếng toàn cầu / toàn mạng VN → nâng 1 bậc. So bằng slug tên chứa cụm này. */
const ICONIC = [
  'gigachad', 'cheems', 'swole-doge', 'doge', 'stonks', 'rickroll', 'this-is-fine', 'uno-reverse', 'tralalero', 'tung-tung',
  'skill-issue', 'ai-hoi', 'quay-xe', 'thi', 'toang-roi', 'sau-bay', '6-7', 'nyan', 'over-9000', 'chill-guy', 'doraemon',
  'tuyet-doi-dien-anh', 'mat-cuoi', 'hide-the-pain', 'ong-cu', 'bombardiro', 'sahur', 'among-us', 'naruto',
  // Mèo Meme + Tổng Tài: bổ sung 2026-12-01 (người dùng duyệt). Lần đầu bỏ sót nên hai hệ quá ít SR/UR,
  // mô phỏng của phiên economy cho thấy chỉ ~10 pack là đủ bộ. Slug đầy đủ để không khớp nhầm lá cùng tiền tố.
  'meo-ha', 'meo-xoay-u-i-a', 'meo-chuoi-khoc', 'meo-troc-bingus', 'meo-cau-co', 'meo-cau-vong-banh-quy', 'meo-xoay-vo-cuc',
  'nu-nhan-co-da-thu-hut-su-chu-y-cua-toi', 'troi-lanh-roi-cho-nha-ho-vuong-pha-san-di', 'me-chong-cam-nam-ty-roi-xa-con-trai-toi', 'bugatti-mau-gi',
];

/** Chỉnh tay khi công thức chưa nói hết (lá biểu tượng của game, lá thắng đặc biệt). */
const OVERRIDE: Record<string, { r: Rarity; why: string }> = {
  'X1': { r: 'UR', why: 'đầu Bị Phong Ấn, điều kiện thắng đặc biệt' },
  'X2': { r: 'SR', why: 'mảnh Bị Phong Ấn: hiếm vừa để gom đủ bộ là một hành trình' },
  'X3': { r: 'SR', why: 'mảnh Bị Phong Ấn' },
  'X4': { r: 'SR', why: 'mảnh Bị Phong Ấn' },
  'X5': { r: 'SR', why: 'mảnh Bị Phong Ấn' },
  'MM-E1': { r: 'UR', why: 'boss mang tên hệ Mèo Meme ("Hoàng Thượng"), Extra Deck, điểm cân bằng "mạnh"' },
};

export interface ScoreInfo { verdict: string }

/** Đọc bảng điểm trong docs/balance/scores-*.md → tên lá → đánh giá ("mạnh", "ổn", "yếu"…). */
export function parseScores(md: string): Map<string, ScoreInfo> {
  const m = new Map<string, ScoreInfo>();
  let cols: string[] | null = null;
  for (const line of md.split(/\r?\n/)) {
    if (!line.startsWith('|')) { cols = null; continue; }
    const cells = line.split('|').slice(1, -1).map((c) => c.trim());
    if (cells[0] === 'Mã') { cols = cells; continue; }
    if (!cols || /^-+$/.test(cells[0] ?? '')) continue;
    const name = clean((cells[cols.indexOf('Lá')] ?? '').replace(/\*\(trước:[^)]*\)\*/, ''));
    const v = cells[cols.indexOf('Đánh giá')] ?? '';
    if (name) m.set(slug(name), { verdict: clean(v) });
  }
  return m;
}

const SEARCH = /từ bộ lên tay|thêm 1 .{0,40}từ bộ|bốc 2|bốc 1 lá.*bốc|triệu hồi đặc biệt .{0,30}từ bộ/i;
const NEGATE = /vô hiệu/i;
const WIN = /thắng ván/i;

/** Gán độ hiếm + lý do. `scores` có thể rỗng. */
export function rate(c: Raw, scores: Map<string, ScoreInfo>): GachaCard {
  const ov = OVERRIDE[c.code];
  if (ov) return { ...c, rarity: ov.r, why: ov.why };
  const why: string[] = [];
  let p = 0;
  const text = c.text ?? '';
  const isEx = EXTRA.has(c.monsterType ?? '');
  if (isEx) {
    const big = (c.level ?? c.rank ?? 0) >= 8 || (c.linkRating ?? 0) >= 4 || (c.atk ?? 0) >= 3000;
    p += big ? 4 : 2;
    why.push(big ? 'boss Extra Deck' : 'Extra Deck');
  } else if (c.kind === 'monster') {
    if (c.monsterType === 'ritual') { p += 3; why.push('quái Nghi lễ chủ lực'); }
    else if ((c.level ?? 0) >= 7) { p += 2; why.push('quái lớn ≥7 sao'); }
    else if ((c.level ?? 0) >= 5) { p += 1; why.push('5–6 sao'); }
    if (c.monsterType === 'normal') { p -= 1; why.push('quái thường'); }
    if (c.pendulum) { p += 1; why.push('Pendulum'); }
  } else {
    if (c.subtype === 'field') { p += 2; why.push('Phép Sân của hệ'); }
    else if (c.subtype === 'counter') { p += 1; why.push('Bẫy Phản'); }
    else if (c.subtype === 'continuous' || c.subtype === 'quickplay' || c.subtype === 'ritual') { p += 1; why.push('lá nền dài hạn / tốc độ nhanh'); }
  }
  if (SEARCH.test(text)) { p += 1; why.push('tìm bài / lợi bài'); }
  if (NEGATE.test(text) && !isEx) { p += 1; why.push('vô hiệu'); }
  if (WIN.test(text)) { p += 3; why.push('điều kiện thắng'); }
  const sc = scores.get(c.id);
  if (sc && /mạnh/.test(sc.verdict)) { p += 1; why.push('điểm cân bằng "mạnh"'); }
  const s = c.id;
  if (ICONIC.some((k) => ('-' + s + '-').includes('-' + k + '-'))) { p += 2; why.push('meme rất nổi'); }
  const rarity: Rarity = p >= 4 ? 'UR' : p >= 2 ? 'SR' : p >= 1 ? 'R' : 'N';
  return { ...c, rarity, why: why.join(', ') || 'lá phổ thông', pts: p };
}

/** Tag hệ → tên hiển thị, lấy từ tiêu đề mục ("## 1. Hệ BỘ TỘC MIXI — tag `mixi` (…)" → "Bộ Tộc Mixi"). Hệ cũ dùng tên trong ARCH. */
export function systemNames(mds: string[]): Map<string, string> {
  const out = new Map<string, string>(Object.entries(OLD_NAMES));
  for (const md of mds) for (const line of md.split(/\r?\n/)) {
    const m = /^##\s+(?:\d+\.\s+)?(?:Mini-)?Hệ\s+(.+?)\s+—.*?tag\s+`([a-z0-9-]+)`/iu.exec(line);
    if (!m || out.has(m[2]!)) continue;
    const raw = clean(m[1]!).split(' — ')[0]!;
    // "BỘ TỘC MIXI" → "Bộ Tộc Mixi"; giữ nguyên từ có số hoặc viết tắt ngắn (CKG, F1, 500BRO)
    const name = raw.split(/\s+/).map((w) => (/\d/.test(w) || /^[A-Z]{2,3}$/.test(w) ? w : w.toLowerCase().replace(/^\p{L}/u, (c) => c.toUpperCase()))).join(' ');
    out.set(m[2]!, name);
  }
  return out;
}
const OLD_NAMES: Record<string, string> = {
  jojo: 'JoJo', vtuber: 'VTuber', 'one-piece': 'One Piece',
  'ai-hoi': 'Ai Hỏi', 'lat-keo': 'Lật Kèo', 'ca-khia': 'Cà Khịa', toang: 'Toang', 'hoi-ae': 'Hội Anh Em', brainrot: 'Brainrot',
  meo: 'Mèo Meme', 'sinh-vien': 'Sinh Viên', 'tong-tai': 'Tổng Tài', doraemon: 'Túi Thần Kỳ', 'phong-an': 'Bị Phong Ấn',
};

/** Gộp mọi file: trùng id thì giữ bản sau (expansion sửa tên đè lên). */
export function buildCatalog(files: { set: string; md: string }[], scoresMd: string[] = []): GachaCard[] {
  const scores = new Map<string, ScoreInfo>();
  for (const md of scoresMd) for (const [k, v] of parseScores(md)) scores.set(k, v);
  const byId = new Map<string, GachaCard>();
  for (const f of files) for (const raw of parseCardMarkdown(f.md, f.set)) {
    // tên không có chữ Latin thì slug rỗng: dùng mã lá (giống catalog-md.ts)
    let id = catalogIdentity(raw.name, raw.code, raw.id || `la-${slug(raw.code)}`);
    for (let n = 2; byId.has(id) && byId.get(id)!.code !== raw.code; n++) id = `${raw.id}-${n}`;
    const card = rate({ ...raw, id }, scores);
    card.name = printedTitle(id, card.name);
    byId.set(id, card);
  }
  const cards = [...byId.values()].filter((c) => !isHidden(c));
  // Mỗi hệ có ít nhất 1 UR, để pack hệ và bảo hiểm UR luôn có lá UR thật: nâng lá điểm cao nhất (hoà thì lá Extra, ATK cao).
  const tags = new Set(cards.map((c) => c.tags[0]).filter((t): t is string => !!t && t !== 'phong-an'));
  for (const t of tags) {
    const pool = cards.filter((c) => c.tags[0] === t);
    if (pool.length < 12 || pool.some((c) => c.rarity === 'UR')) continue;
    const top = pool.reduce((a, b) => ((b.pts ?? 0) * 10000 + (EXTRA.has(b.monsterType ?? '') ? 5000 : 0) + (b.atk ?? 0) > (a.pts ?? 0) * 10000 + (EXTRA.has(a.monsterType ?? '') ? 5000 : 0) + (a.atk ?? 0) ? b : a));
    top.rarity = 'UR';
    top.why += ', lá chủ lực của hệ (mỗi hệ ít nhất 1 UR)';
  }
  return cards;
}
