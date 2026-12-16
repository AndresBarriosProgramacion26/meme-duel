import { HELD } from '../cards/identity';
import type { CardDef } from '../cards/schema';
import { nextRandom, shuffle } from '../engine/rng';
import { emptyGame, newCard } from '../engine/setup';
import type { CardInst, DeckList, GameState, PlayerId, Zone } from '../engine/types';
import type { PlayerView } from '../engine/view';
import { isExtraDeckMonster } from '../engine/zones';

export type Catalogue = Readonly<Record<string, CardDef>>;
export const seats = [0, 1] as const;
export const other = (p: PlayerId): PlayerId => p === 0 ? 1 : 0;

const unknownMonster: CardDef = {
  id: '@bot-monster', name: 'Quái chưa lộ', kind: 'monster', monsterType: 'normal',
  level: 4, atk: 1450, def: 1600, tags: [], effects: [],
};
const unknownSpell: CardDef = { id: '@bot-spell', name: 'Phép/Bẫy chưa lộ', kind: 'spell', tags: [], effects: [] };
const unknownField: CardDef = { ...unknownSpell, id: '@bot-field', subtype: 'field' };
const unknownExtra: CardDef = { ...unknownMonster, id: '@bot-extra', monsterType: 'fusion' };
const template = emptyGame({}, 0);
const blank = template.cards[newCard(template, unknownMonster.id, 0, 'deck', false)];

type Guess = (owner: PlayerId, zone: Zone) => CardDef;

const fallback: Guess = (_owner, zone) => zone === 'stz' ? unknownSpell
  : zone === 'field' ? unknownField : zone === 'extra' ? unknownExtra : zone === 'deck' ? unknownSpell : unknownMonster;

function visibleDef(view: PlayerView, db: Catalogue, uid: number): CardDef | undefined {
  const card = view.cards[uid];
  if (card && !('hidden' in card)) return card.tokenDef ?? db[card.defId];
  const choice = view.choiceCards?.[uid];
  return choice === undefined ? undefined : db[choice];
}

interface Candidates { any: CardDef[]; byTag: Map<string, CardDef[]> }
interface Pool { main: Candidates; monsters: Candidates; backrow: Candidates; field: Candidates }
const pools = new WeakMap<Catalogue, Pool>();

function candidates(defs: CardDef[]): Candidates {
  const byTag = new Map<string, CardDef[]>();
  for (const def of defs) for (const tag of def.tags) {
    if (!byTag.has(tag)) byTag.set(tag, []);
    byTag.get(tag)!.push(def);
  }
  return { any: defs, byTag };
}

function sampleCandidates(view: PlayerView, db: Catalogue, random: () => number): Guess {
  let pool = pools.get(db);
  if (!pool) {
    // Kho vẫn chứa mã cũ để đọc lịch sử. Bot chỉ đoán lá được phép vào ván mới.
    const defs = Object.keys(db).filter(id => !HELD.has(id)).sort().map(id => db[id]);
    pool = {
      main: candidates(defs.filter(d => !isExtraDeckMonster(d))),
      monsters: candidates(defs.filter(d => d.kind === 'monster' && !isExtraDeckMonster(d))),
      backrow: candidates(defs.filter(d => d.kind !== 'monster')),
      field: candidates(defs.filter(d => d.subtype === 'field')),
    };
    pools.set(db, pool);
  }
  const counts = seats.map(() => new Map<string, number>());
  const tags = seats.map(() => new Map<string, number>());
  for (const card of Object.values(view.cards)) {
    if ('hidden' in card || card.token) continue;
    const count = counts[card.owner];
    count.set(card.defId, (count.get(card.defId) ?? 0) + 1);
    const seen = tags[card.owner];
    for (const tag of db[card.defId]?.tags ?? []) if (tag !== 'trung-lap') seen.set(tag, (seen.get(tag) ?? 0) + 1);
  }
  const themes = tags.map(seen => [...seen].sort((a, b) => b[1] - a[1]).slice(0, 3).map(([tag]) => tag));
  return (p, zone) => {
    // Extra Deck và các lá còn sâu trong bộ không tham gia mẫu suy đoán của đối thủ.
    // Đặc biệt, không bịa công thức Dung hợp trong bộ có hàng chục lá giả.
    if (zone === 'extra' || zone === 'deck') return fallback(p, zone);
    const kind = zone === 'mmz' || zone === 'emz' ? 'monsters' : zone === 'stz' ? 'backrow' : zone === 'field' ? 'field' : 'main';
    const group = pool[kind];
    const theme = themes[p].find(tag => group.byTag.has(tag));
    const count = counts[p];
    for (let tries = 0; tries < 6 && group.any.length; tries++) {
      const cards = theme && random() < 0.75 ? group.byTag.get(theme)! : group.any;
      const d = cards[Math.floor(random() * cards.length)];
      const n = count.get(d.id) ?? 0;
      if (n >= (d.limit ?? 3)) continue;
      count.set(d.id, n + 1);
      return d;
    }
    return fallback(p, zone);
  };
}

function ownUnknown(view: PlayerView, p: PlayerId, deck: DeckList, rng: number) {
  const revealed = new Map<string, number>();
  for (const card of Object.values(view.cards)) {
    if ('hidden' in card || card.owner !== p || card.token) continue;
    revealed.set(card.defId, (revealed.get(card.defId) ?? 0) + 1);
  }
  for (const id of Object.values(view.choiceCards ?? {})) revealed.set(id, (revealed.get(id) ?? 0) + 1);
  const remaining = (ids: string[]) => ids.filter(id => {
    const seen = revealed.get(id) ?? 0;
    if (seen) revealed.set(id, seen - 1);
    return seen === 0;
  });
  const [main, next] = shuffle(remaining(deck.main), rng);
  const [extra] = shuffle(remaining(deck.extra), next);
  return { main, extra };
}

/** Tay đối thủ chỉ được đoán từ các lá đã lộ. Bộ của mình chỉ dùng danh sách gốc, rồi tráo lại. */
export function model(view: PlayerView, p: PlayerId, catalogue: Catalogue, sampleSeed?: number, deck?: DeckList): GameState {
  const { choiceCards: _choices, cards: _cards, ...visible } = view;
  let rng = sampleSeed ?? 0;
  const random = () => {
    const [value, next] = nextRandom(rng);
    rng = next;
    return value;
  };
  const guess = sampleSeed === undefined ? fallback : sampleCandidates(view, catalogue, random);
  const own = deck && ownUnknown(view, p, deck, rng ^ 0x119de1f3);
  const state: GameState = { ...visible, cards: {}, db: {}, log: [], rng: 0, seed: 0 };
  const put = (uid: number | null, owner: PlayerId, zone: Zone) => {
    if (uid === null || state.cards[uid]) return;
    const shown = view.cards[uid];
    const known = visibleDef(view, catalogue, uid);
    const id = owner === p && own && !known ? (zone === 'deck' ? own.main.pop() : zone === 'extra' ? own.extra.pop() : undefined) : undefined;
    const def = known ?? (id ? catalogue[id] : undefined) ?? guess(owner, zone);
    if (!shown || 'hidden' in shown) {
      const monster = zone === 'mmz' || zone === 'emz';
      state.cards[uid] = {
        ...blank, uid, owner, controller: owner, zone, defId: def.id, faceUp: zone === 'hand' || zone === 'gy' || zone === 'overlay',
        position: monster ? 'def' : 'atk', setTurn: monster || zone === 'stz' ? view.turn - 1 : null,
      };
    } else state.cards[uid] = shown;
    if (!state.cards[uid].token) state.db[def.id] = def;
  };
  for (const owner of seats) {
    const side = view.players[owner];
    for (const zone of ['mmz', 'stz', 'hand', 'extra', 'gy', 'banished', 'deck'] as const)
      for (const uid of side[zone]) put(uid, owner, zone);
    put(side.field, owner, 'field');
  }
  for (const uid of view.emz) put(uid, other(p), 'emz');
  for (const c of Object.values(state.cards)) for (const uid of c.overlay) put(uid, c.owner, 'overlay');
  for (const uid of Object.keys(view.cards).map(Number)) put(uid, other(p), 'overlay');

  // Cả hai bộ đều được tráo trong mỗi thế giả, kể cả khi uid của lá từng lộ đã biết.
  state.players = view.players.map(side => {
    const [deck, next] = shuffle(side.deck, rng);
    rng = next;
    return { ...side, deck };
  }) as GameState['players'];
  state.rng = rng;
  return state;
}

export function isHandTrap(def: CardDef): boolean {
  return def.kind === 'monster' && def.effects.some(effect => effect.type === 'quick' && (
    Array.isArray(effect.from) ? effect.from.includes('hand') : effect.from === 'hand'
  ));
}
