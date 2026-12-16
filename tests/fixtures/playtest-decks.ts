/// <reference types="vite/client" />
import { parseCatalog, type CatCard } from '../../design/data/catalog-md';
import { HELD } from '../../src/cards/identity';
import type { CardDef } from '../../src/cards/schema';
import { validateCard } from '../../src/cards/validate';
import { nextRandom, shuffle } from '../../src/engine/rng';
import type { DeckList, PlayerId } from '../../src/engine/types';
import { isExtraDeckMonster } from '../../src/engine/zones';
import { CARD_DB, DECKS } from '../../src/game/decks';

const docs = import.meta.glob<string>(['../../docs/card-list-v1.md', '../../docs/cards/expansion-*.md'], {
  query: '?raw', import: 'default', eager: true,
});
const catalog = parseCatalog(Object.entries(docs)
  .map(([path, md]) => ({
    file: path.slice(6),
    // Bảng Wrapped dùng cột Mã và tiêu đề mục không có tên hệ.
    md: path.endsWith('/expansion-33.md')
      ? md.replace(/^\| Mã \|/m, '| # |').replace(/^## Danh sách bài\r?$/m, '## Hệ Wrapped — tag `wrapped`')
      : md,
  }))
  .sort((a, b) => a.file.localeCompare(b.file, 'en', { numeric: true })));

/** Chỉ giữ thông tin dùng được trong engine. Hiệu ứng ở dạng văn bản cần CardDef riêng. */
function catalogMonster(c: CatCard): CardDef {
  return {
    id: c.id, name: c.name, kind: 'monster', monsterType: c.monsterType, tags: [c.system],
    level: c.level, atk: c.atk, def: c.def, tuner: c.tuner, pendulum: c.pendulum, pendulumScale: c.pendulumScale,
    attribute: c.attribute, race: c.race, effects: [],
  };
}

const statCards = catalog.cards
  .filter(c => c.monsterType === 'normal' || c.monsterType === 'effect')
  .map(catalogMonster)
  .filter(c => validateCard(c).ok);
const extraLinks = ['thang-ngot', 'kagamine-rin'].map(id => {
  const c = statCards.find(c => c.id === id);
  if (!c) throw new Error(`Thiếu lá liên kết Wrapped ${id}`);
  return c;
});
const live = Object.values(CARD_DB).filter(c => !HELD.has(c.id));
const neutral = [...live, ...statCards.filter(c => !Object.hasOwn(CARD_DB, c.id))]
  .filter(c => c.tags.includes('trung-lap') && !isExtraDeckMonster(c));
const copies = (cards: CardDef[]) => cards.flatMap(c => Array<string>(c.limit ?? 3).fill(c.id));
const db = { ...Object.fromEntries(statCards.map(c => [c.id, c])), ...CARD_DB };

interface Profile {
  tag: string;
  main: CardDef[];
  extra: CardDef[];
  engineEffects: boolean;
}

const tags = new Set([...catalog.systems.map(s => s.key), ...live.flatMap(c => c.tags)]);
export const playtestProfiles: Profile[] = [...tags].sort().map(tag => {
  const real = live.filter(c => c.tags.includes(tag));
  const cards = tag === 'wrapped' ? [...real, ...extraLinks.filter(c => !real.some(r => r.id === c.id))] : real.length ? real
    : statCards.filter(c => c.tags.includes(tag) && !Object.hasOwn(CARD_DB, c.id));
  const main = cards.filter(c => !isExtraDeckMonster(c));
  if (!main.length) throw new Error(`Không có quái Main Deck dùng thử cho hệ ${tag}`);
  return { tag, main, extra: cards.filter(isExtraDeckMonster), engineEffects: real.length > 0 };
});

// Tăng tần suất các bộ có hiệu ứng và Extra Deck. Những hệ chỉ có chữ vẫn có bộ thử riêng.
const pool = [...playtestProfiles, ...Array.from({ length: 5 }, () => playtestProfiles.filter(p => p.engineEffects)).flat()];

function buildDeck(profile: Profile, seed: number): DeckList {
  const main = shuffle(copies(profile.main), seed)[0];
  const ids = new Set(main);
  const filler = shuffle(copies(neutral.filter(c => !ids.has(c.id))), seed ^ 0x21951)[0];
  const extra = shuffle(profile.extra, seed ^ 0x751a)[0].slice(0, 15);
  // Giữ ít nhất một bản mỗi quái Extra trong giới hạn 15 lá.
  const extraIds = extra.map(c => c.id);
  const extraCopies = copies(extra).filter((id, i, list) => list.indexOf(id) !== i);
  return { main: [...main, ...filler].slice(0, 40), extra: [...extraIds, ...extraCopies].slice(0, 15) };
}

export function playtestSetup(seed: number): {
  tags: [string, string]; decks: [DeckList, DeckList]; db: Record<string, CardDef>; firstPlayer: PlayerId; actionRng: number;
} {
  let rng = seed ^ 0x5a971e;
  const pick = (n: number) => {
    const [r, next] = nextRandom(rng);
    rng = next;
    return Math.floor(r * n);
  };
  const side = () => {
    if (pick(5) === 0) {
      const sample = DECKS[pick(DECKS.length)];
      return { tag: sample.tag, list: sample.list };
    }
    const profile = pool[pick(pool.length)];
    return { tag: profile.tag, list: buildDeck(profile, rng) };
  };
  const a = side(), b = side();
  const ids = new Set([...a.list.main, ...a.list.extra, ...b.list.main, ...b.list.extra]);
  const firstPlayer = pick(2) as PlayerId;
  return { tags: [a.tag, b.tag], decks: [a.list, b.list], db: Object.fromEntries([...ids].map(id => [id, db[id]])), firstPlayer, actionRng: rng };
}
