// Đọc mọi file bài markdown (docs/card-list-v1.md, docs/cards/expansion-*.md) → danh sách hệ + lá cho trang catalog.
// Các file viết tay nên định dạng lệch nhau: tiêu đề hệ "## 1. Hệ AI HỎI — …", "## Hệ F1 — tag `f1` (…)",
// "## 1. Mini-hệ TÚI THẦN KỲ (Doraemon) — tag `doraemon`"; bảng có thể thêm cột "Hệ" / "Nối" / "Meme gốc (…)".
// Bộ đọc cố chịu được các kiểu đó; dòng nào không đọc được thì ghi vào `problems` để báo, không bỏ im lặng.
import type { CardView, LinkArrow } from '../../src/ui/card';
import { printedCode } from '../../src/ui/gacha/catalog';
import { splitEffect } from './card-text';
import { catalogIdentity, printedTitle } from '../../src/cards/identity';
import { isHidden } from '../../src/cards/hidden';

export interface CatSystem {
  key: string;
  name: string;
  /** Kiểu triệu hồi / cơ chế chính, lấy trong ngoặc ở tiêu đề. */
  summon?: string;
  playstyle?: string;
  attribute?: string;
  race?: string;
  file: string;
}

export interface CatCard extends CardView {
  code: string;
  file: string;
  system: string;
  meme?: string;
}

export interface Problem { file: string; line: number; text: string; why: string }

export interface Catalog { systems: CatSystem[]; cards: CatCard[]; problems: Problem[]; overridden: number }

const clean = (s: string) =>
  s.replace(/\*\*|__|`/g, '').replace(/\*([^*]*)\*/g, '$1').replace(/\s*\[(S|P|KĐ|OLDER)[^\]]*\]/g, '').replace(/\s+/g, ' ').trim();

export const slug = (s: string) =>
  s.normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/gi, 'd').toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');

/** Tên hệ viết khác tag: slug(tên) → tag. */
const ALIAS: Record<string, string> = {
  'hoi-anh-em': 'hoi-ae', 'hoi-ae': 'hoi-ae', 'meo-meme': 'meo', meo: 'meo', 'tui-than-ky-doraemon': 'doraemon',
  'tui-than-ky': 'doraemon', 'trieu-dinh-meo': 'meo', 'trung-lap': 'trung-lap', 'chicken-gang': 'ckg',
  'bo-toc-mixi': 'mixi', 'ngot-keo-con': 'ngot', 'phong-an': 'phong-an', 'bi-phong-an': 'phong-an',
};

/** Tên riêng có kiểu viết hoa riêng. */
const DISPLAY: Record<string, string> = { jojo: 'JoJo', vtuber: 'VTuber' };

const ATTR: [RegExp, string][] = [
  [/ánh sáng/i, 'light'], [/bóng tối/i, 'dark'], [/lửa/i, 'fire'], [/nước/i, 'water'], [/đất/i, 'earth'], [/gió/i, 'wind'], [/thần/i, 'divine'],
];
const attrOf = (s: string) => ATTR.find(([re]) => re.test(s))?.[1];

/** "AI HỎI" → "Ai Hỏi"; giữ chữ hoa cho từ có số ("500BRO", "F1") và tên hệ chỉ là một từ viết tắt ("CKG", "ACN"). */
const titleCase = (s: string) => {
  const words = s.trim().split(/\s+/u);
  if (words.length === 1 && /^[A-Z0-9]{2,4}$/.test(s.trim())) return s.trim();
  return words
    .map((w) => (/\d/.test(w) ? w : w.toLowerCase().replace(/(^|[(“"'-])(\p{L})/u, (_, x: string, y: string) => x + y.toUpperCase())))
    .join(' ');
};

const ARROW: Record<string, LinkArrow> = { '↖': 'tl', '↑': 't', '↗': 'tr', '←': 'l', '→': 'r', '↙': 'bl', '↓': 'b', '↘': 'br' };

/** Cột Loại + Chỉ số → phần loại/chỉ số của CardView. null nếu không nhận ra. */
export function typeAndStats(loai: string, stats: string): Partial<CardView> | null {
  const l = loai.replace(/\*\*|`/g, '').trim();
  const s = clean(stats);
  const num = (re: RegExp, src = l) => { const m = re.exec(src); return m ? Number(m[1]) : undefined; };
  const st = /(\?|\d+)\s*\/\s*(\?|\d+)/.exec(s);
  const atk = st ? (st[1] === '?' ? 0 : Number(st[1])) : undefined;
  const def = st ? (st[2] === '?' ? 0 : Number(st[2])) : undefined;
  if (/^Phép/i.test(l)) {
    const sub = /Nhanh/i.test(l) ? 'quickplay' : /Duy trì/i.test(l) ? 'continuous' : /Sân/i.test(l) ? 'field'
      : /Trang bị/i.test(l) ? 'equip' : /Nghi lễ/i.test(l) ? 'ritual' : /Dung hợp/i.test(l) ? 'fusion' : 'normal';
    return { kind: 'spell', subtype: sub };
  }
  if (/^Bẫy/i.test(l)) return { kind: 'trap', subtype: /Phản/i.test(l) ? 'counter' : /Duy trì/i.test(l) ? 'continuous' : 'normal' };
  if (/Link-?\s*(\d)/i.test(l)) {
    const arrows = [...s].map((ch) => ARROW[ch]).filter(Boolean) as LinkArrow[];
    return { kind: 'monster', monsterType: 'link', linkRating: num(/Link-?\s*(\d)/i), atk: num(/^(\d+)/, s), linkArrows: arrows };
  }
  if (/Xyz/i.test(l) || /^R\d/.test(s)) return { kind: 'monster', monsterType: 'xyz', rank: num(/R(\d+)/, l) ?? num(/R(\d+)/, s), atk, def };
  const ex = /Fusion|Dung hợp/i.test(l) ? 'fusion' : /Synchro|Đồng bộ/i.test(l) ? 'synchro' : /Nghi lễ|Ritual/i.test(l) ? 'ritual' : null;
  const level = num(/L(\d+)/, s) ?? num(/L(\d+)/);
  if (ex) return { kind: 'monster', monsterType: ex, level, atk, def };
  if (/^(Q|QT|Tuner|P\[)/.test(l) || /Tuner|P\[S/.test(l)) {
    if (level === undefined) return null;
    const pend = /P\[S(\d+)/.exec(l);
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

/** "## 1. Hệ AI HỎI — Khoá (Link)" / "## Hệ F1 — tag `f1` (Synchro…)" / "## 1. Mini-hệ X (Doraemon) — tag `doraemon`". */
function systemHeading(line: string): { name: string; tag?: string; summon?: string } | null {
  const m = /^##\s+(?:\d+\.\s+)?(?:Mini-)?(?:hệ|bộ)\s+(.+)$/iu.exec(line);
  if (!m) return null;
  const rest = m[1]!;
  const name = clean(rest.split(/\s+—\s+|:\s/)[0]!);
  const tag = /`([a-z0-9-]+)`/.exec(rest)?.[1];
  const paren = [...rest.matchAll(/\(([^()]+)\)/g)].map((x) => x[1]!);
  // ngoặc cuối là cơ chế, trừ khi nó nằm ngay trong tên ("TÚI THẦN KỲ (Doraemon)")
  // bỏ ngoặc đếm số lá ("(5 lá)")
  const summon = paren.filter((p) => !name.includes(`(${p})`) && !/^\d+ lá$/u.test(p.trim())).pop();
  return { name, tag, summon: summon ? clean(summon) : undefined };
}

export function parseCatalog(files: { file: string; md: string }[]): Catalog {
  const systems = new Map<string, CatSystem>();
  const byName = new Map<string, CatCard>();
  // Một số tên trùng slug. Ưu tiên ID đã đăng ký rồi mới phân biệt những tên khác nhau.
  const assigned = new Map<string, string>();
  const usedIds = new Set<string>();
  function cardId(name: string, code: string) {
    const base = catalogIdentity(name, code, slug(name) || 'la-' + slug(code));
    const key = base + ':' + name.trim().toLowerCase();
    const previous = assigned.get(key);
    if (previous) return previous;
    let id = base;
    for (let n = 2; usedIds.has(id); n++) id = base + '-' + n;
    assigned.set(key, id);
    usedIds.add(id);
    return id;
  }
  const problems: Problem[] = [];
  let overridden = 0;

  const neutral = (file: string) => {
    if (!systems.has('trung-lap')) systems.set('trung-lap', { key: 'trung-lap', name: 'Trung lập / lá lẻ', summon: 'mọi hệ', playstyle: 'Lá ghép được với mọi hệ, lá liên kết chéo và lá lẻ.', attribute: 'wind', race: 'Cư Dân Mạng', file });
    return 'trung-lap';
  };
  /** Chữ ở cột "Hệ"/"Nối" ("Ai Hỏi", "Mèo Meme × Toang"…) → khoá hệ đã biết, hoặc null. */
  const systemFromText = (s: string): string | null => {
    const t = slug(clean(s));
    if (!t) return null;
    for (const [k, sys] of systems) if (t === k || t.startsWith(k) || t.startsWith(slug(sys.name))) return k;
    for (const [a, k] of Object.entries(ALIAS)) if (t.startsWith(a) && systems.has(k)) return k;
    return null;
  };

  for (const { file, md } of files) {
    const lines = md.split(/\r?\n/);
    let heading = '';
    let section: string | null = null; // khoá hệ của mục hiện tại; null = mục không phải hệ
    let cols: string[] | null = null;
    let before = 0;
    const count = () => [...byName.values()].filter((c) => c.file === file).length;
    before = count();
    lines.forEach((line, i) => {
      if (line.startsWith('## ')) {
        cols = null;
        heading = line;
        const h = systemHeading(line);
        if (!h) {
          section = /trung lập|liên kết/i.test(line) ? neutral(file) : null;
          return;
        }
        const key = h.tag ?? ALIAS[slug(h.name)] ?? slug(h.name);
        section = key;
        if (!systems.has(key)) systems.set(key, { key, name: DISPLAY[key] ?? titleCase(h.name), summon: h.summon, file });
        return;
      }
      const sys = section ? systems.get(section) : undefined;
      if (sys) {
        const pl = /^\*\*(?:Lối chơi|Cơ chế):\*\*\s*(.*)$/u.exec(line);
        if (pl && !sys.playstyle) sys.playstyle = clean(pl[1]!) || clean((lines[i + 1] ?? '').replace(/^[-*]\s*/, ''));
        if (/^\*\*Thuộc tính:\*\*/u.test(line)) {
          sys.attribute ??= attrOf(line.split('·')[0]!);
          sys.race ??= clean((/\*\*Tộc:\*\*\s*([^(·]+)/u.exec(line)?.[1] ?? '').trim()) || undefined;
        }
      }
      if (!line.startsWith('|')) { cols = null; return; }
      const cells = line.split('|').slice(1, -1).map((c) => c.trim());
      if (/^:?-+:?$/.test(cells[0] ?? '')) return;
      if (cells[0] === '#') {
        const norm = cells.map((c) => clean(c).replace(/\s*\(.*\)$/, ''));
        cols = norm.includes('Tên') && norm.includes('Loại') && norm.includes('Chỉ số') ? norm : null;
        return;
      }
      if (!cols) return;
      const get = (k: string) => { const j = cols!.indexOf(k); return j < 0 ? '' : cells[j] ?? ''; };
      const name = clean(get('Tên'));
      const t = typeAndStats(get('Loại'), get('Chỉ số'));
      if (!t || !name) {
        problems.push({ file, line: i + 1, text: line.slice(0, 140), why: !name ? 'thiếu tên' : `không nhận ra Loại "${clean(get('Loại'))}" / Chỉ số "${clean(get('Chỉ số'))}"` });
        return;
      }
      const system = systemFromText(get('Hệ') || get('Nối')) ?? section ?? neutral(file);
      const s = systems.get(system);
      const id = cardId(name, clean(cells[0]!));
      const card: CatCard = {
        id,
        code: printedCode(clean(cells[0]!), heading),
        file,
        system,
        name: printedTitle(id, name),
        tags: system === 'trung-lap' ? [] : [system],
        ...t,
        ...(t.kind === 'monster' ? { attribute: s?.attribute ?? 'wind', race: s?.race ?? 'Cư Dân Mạng' } : {}),
        meme: clean(get('Meme gốc')) || undefined,
        ...splitEffect(get('Hiệu ứng')),
      } as CatCard;
      // cùng tên ở file sau = bản sửa (đổi tên, chỉnh chỉ số) → giữ bản sau. So theo tên đầy đủ, không theo slug:
      // "Thì?" và "Thì? :)" cùng slug "thi" nhưng là hai lá khác nhau.
      if (byName.has(card.id)) overridden++;
      byName.set(card.id, card);
    });
    if (count() === before && !problems.some((p) => p.file === file))
      problems.push({ file, line: 0, text: '', why: 'không tìm thấy bảng lá nào (cần cột Tên | Loại | Chỉ số)' });
  }
  // hệ không còn lá nào (vd. mục "Hệ X: thêm 7 lá" gộp vào hệ cũ) thì bỏ
  const cards = [...byName.values()].filter((c) => !isHidden(c));
  const used = new Set(cards.map((c) => c.system));
  return { systems: [...systems.values()].filter((s) => used.has(s.key)), cards, problems, overridden };
}
