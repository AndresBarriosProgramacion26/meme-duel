import { HELD } from '../../src/cards/identity';
import type { CardDef } from '../../src/cards/schema';
import type { DeckList } from '../../src/engine/types';
import { isExtraDeckMonster } from '../../src/engine/zones';
import { CARD_DB, DECKS, type SampleDeck } from '../../src/game/decks';

const ids = (deck: DeckList) => [...deck.main, ...deck.extra];
const order = (a: CardDef, b: CardDef) => a.id < b.id ? -1 : a.id > b.id ? 1 : 0;

/** Dùng nguyên bộ mẫu và thêm biến thể thí nghiệm cho những lá bị cắt khi xây bộ. */
export function coverCatalogue(samples: readonly SampleDeck[], db: Readonly<Record<string, CardDef>>): SampleDeck[] {
  const included = new Set(samples.flatMap(deck => ids(deck.list)));
  const missing = new Map<SampleDeck, CardDef[]>();
  for (const card of Object.values(db).sort(order)) {
    if (HELD.has(card.id) || included.has(card.id)) continue;
    const base = samples.find(deck => card.tags.includes(deck.tag))
      ?? samples.reduce((least, deck) => (missing.get(deck)?.length ?? 0) < (missing.get(least)?.length ?? 0) ? deck : least);
    const group = missing.get(base) ?? [];
    group.push(card);
    missing.set(base, group);
  }

  const variants: SampleDeck[] = [];
  for (const [base, cards] of missing) {
    const main = cards.filter(card => !isExtraDeckMonster(card));
    const extra = cards.filter(isExtraDeckMonster);
    for (let i = 0; i * 6 < Math.max(main.length, extra.length); i++) {
      const newMain = main.slice(i * 6, (i + 1) * 6);
      const newExtra = extra.slice(i * 6, (i + 1) * 6);
      const required = [...new Set(newMain.flatMap(card => [card.id, ...(card.ritualSpell && db[card.ritualSpell] ? [card.ritualSpell] : [])]))];
      const extraIds = newExtra.map(card => card.id);
      variants.push({ ...base, id: `${base.id}/phu-${i + 1}`, list: {
        main: [...required, ...base.list.main.filter(id => !required.includes(id))].slice(0, 40),
        extra: [...extraIds, ...base.list.extra].slice(0, 15),
      } });
    }
  }
  return [...samples, ...variants];
}

export const samples = DECKS;
export const decks = coverCatalogue(samples, CARD_DB);
const playable = Object.keys(CARD_DB).filter(id => !HELD.has(id));
export const coverage = {
  cards: playable.length,
  held: Object.keys(CARD_DB).filter(id => HELD.has(id)).sort(),
  sampleDecks: samples.map(deck => deck.id),
  variants: decks.slice(samples.length).map(deck => deck.id),
  missing: playable.filter(id => !decks.some(deck => deck.list.main.includes(id) || deck.list.extra.includes(id))).sort(),
};
