import { HELD } from '../cards/identity';
import type { CardDef } from '../cards/schema';
import { shuffle } from './rng';
import type { DeckList, GameState, PlayerId, PlayerState, Zone } from './types';
import { drawCards, isExtraDeckMonster } from './zones';

export { EXTRA_TYPES } from './zones';

export class DeckError extends Error { name = 'DeckError'; }

const emptyPlayer = (): PlayerState => ({
  lp: 8000, deck: [], hand: [], mmz: [null, null, null, null, null], stz: [null, null, null, null, null], field: null,
  gy: [], banished: [], extra: [], normalSummonUsed: false, activationsThisTurn: 0, specialSummonsThisTurn: 0, usedOnce: [],
  pendulumSummonsThisTurn: 0,
});

/** State trống ở Draw Phase lượt 1; createGame và helper scenario của test đều dựng từ đây. */
export function emptyGame(db: Record<string, CardDef>, seed: number): GameState {
  return {
    seed, rng: seed, db, turn: 1, turnPlayer: 0, phase: 'draw', battleStep: null, damageStep: null,
    players: [emptyPlayer(), emptyPlayer()], emz: [null, null], cards: {}, nextUid: 1, chain: [], priority: null,
    passes: 0, pendingTriggers: [], prompt: null, attack: null, winner: null, drewFromEmpty: [false, false],
    log: [], eventsThisStep: [], pendingSummon: null,
  };
}

/** Tạo instance lá và cấp uid; người gọi tự đặt uid vào mảng vùng tương ứng. */
export function newCard(s: GameState, defId: string, owner: PlayerId, zone: Zone, faceUp: boolean): number {
  const uid = s.nextUid++;
  s.cards[uid] = {
    uid, defId, owner, controller: owner, zone, faceUp, position: 'atk', setTurn: null, summonedTurn: null,
    positionChangedTurn: null, counters: 0, mods: [], equippedTo: null, token: false, negatedUntilTurn: null,
    attacksThisTurn: 0, battleIndestructibleUsedTurn: null, moveSeq: 0, controlUntil: null, properlySummoned: false,
    overlay: [], pendulumSummonedTurn: null, summonMaterials: [],
  };
  return uid;
}

/** Chỉ áp dụng khi mở ván mới. Các định nghĩa cũ vẫn cần để đọc lại lịch sử. */
export function heldInDeck(deck: DeckList): string | undefined {
  return deck.main.find(id => HELD.has(id)) ?? deck.extra.find(id => HELD.has(id));
}

function checkDeck(d: DeckList, db: Record<string, CardDef>, p: PlayerId): void {
  const who = `Người chơi ${p + 1}`;
  if (d.main.length < 40 || d.main.length > 60) throw new DeckError(`${who}: Main Deck phải có 40–60 lá (đang có ${d.main.length}).`);
  if (d.extra.length > 15) throw new DeckError(`${who}: Extra Deck tối đa 15 lá (đang có ${d.extra.length}).`);
  const held = heldInDeck(d);
  if (held) throw new DeckError(`${who} cần đổi lá “${db[held]?.name ?? held}” đang tạm rút.`);
  const isExtra = (id: string) => !!db[id] && isExtraDeckMonster(db[id]);
  for (const id of d.main) if (isExtra(id)) throw new DeckError(`${who}: "${db[id].name}" là lá Extra Deck, không được nằm trong Main Deck.`);
  for (const id of d.extra) if (db[id] && !isExtra(id)) throw new DeckError(`${who}: "${db[id].name}" không phải lá Extra Deck.`);
  const count = new Map<string, number>();
  for (const id of [...d.main, ...d.extra]) {
    if (!db[id]) throw new DeckError(`${who}: không có lá "${id}".`);
    count.set(id, (count.get(id) ?? 0) + 1);
  }
  for (const [id, n] of count) {
    const max = db[id].limit ?? 3;
    if (n > max) throw new DeckError(`${who}: "${db[id].name}" chỉ được ${max} bản (đang có ${n}).`);
  }
}

export function createGame(input: { decks: [DeckList, DeckList]; seed: number; db: Record<string, CardDef>; firstPlayer?: PlayerId }): GameState {
  const { decks, seed, db } = input;
  decks.forEach((d, p) => checkDeck(d, db, p as PlayerId));
  const s = emptyGame(db, seed);
  s.turnPlayer = input.firstPlayer ?? 0;
  for (const p of [0, 1] as const) {
    // Trộn defId trước rồi mới cấp uid, để uid không lộ thứ tự danh sách bộ bài.
    const [main, rng] = shuffle(decks[p].main, s.rng);
    s.rng = rng;
    s.players[p].deck = main.map(id => newCard(s, id, p, 'deck', false));
    s.players[p].extra = decks[p].extra.map(id => newCard(s, id, p, 'extra', false));
  }
  for (const p of [0, 1] as const) drawCards(s, p, 5);
  s.log.push(`Bắt đầu ván. Người chơi ${s.turnPlayer + 1} đi trước.`, 'Pha Rút bài.');
  return s;
}
