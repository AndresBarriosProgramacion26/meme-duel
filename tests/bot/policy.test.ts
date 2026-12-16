import type { CardDef } from '../../src/cards/schema';
import { applyAction } from '../../src/engine/apply';
import { legalActions } from '../../src/engine/legal';
import type { GameState, PlayerId } from '../../src/engine/types';
import { viewFor } from '../../src/engine/view';
import { BOT_LEVELS } from '../../src/bot/levels';
import { model } from '../../src/bot/model';
import { chooseBotAction } from '../../src/bot/policy';
import { scenario, uid } from '../helpers/scenario';

const decision = (s: GameState, player: PlayerId = 0) => ({ player, view: viewFor(s, player), actions: legalActions(s, player) });
const deterministic = { milliseconds: null };

test('đổi bài ẩn và thứ tự bộ mà không đổi góc nhìn thì cả năm cấp chọn cùng nước', () => {
  const s = scenario({ turn: 3, phase: 'battle', p0: { mmz: [{ id: 'thi' }, { id: 'vo-tri' }], deck: ['thi', 'vo-tri', 'luong-ve'] },
    p1: { hand: ['bao-thu', 'vo-tri'], mmz: [{ id: 'thi', faceDown: true }], stz: [{ id: 'et-o-et', set: true, setTurn: 2 }],
      deck: ['thi', 'bao-thu', 'toang-roi'] } });
  s.battleStep = 'battle';
  const changed = structuredClone(s);
  changed.seed = 804;
  changed.rng = 963;
  for (const p of [0, 1] as const) changed.players[p].deck.reverse();
  changed.cards[uid(changed, 0, 'deck')].defId = 'block';
  changed.cards[uid(changed, 1, 'hand')].defId = 'mat-cuoi';
  changed.cards[uid(changed, 1, 'mmz')].defId = 'vo-tri';
  changed.cards[uid(changed, 1, 'stz')].defId = 'block';
  const a = decision(s);
  const b = decision(changed);
  expect(a).toEqual(b);
  for (const { level } of BOT_LEVELS) {
    const picked = chooseBotAction(level, a, s.db, deterministic);
    expect(a.actions).toContain(picked);
    expect(chooseBotAction(level, b, s.db, deterministic)).toBe(b.actions[a.actions.indexOf(picked)]);
  }
  const worlds = [7, 8, 9, 10].map(seed => model(a.view, 0, s.db, seed));
  expect(new Set(worlds.map(world => world.players[0].deck.join(','))).size).toBeGreaterThan(1);
  expect(worlds.every(world => world.cards[uid(s, 0, 'mmz')].defId === 'thi')).toBe(true);
});

test('bot không đoán lá tạm rút cho bài chưa lộ', () => {
  const hidden = 'banh-mi-ten-lua';
  const card: CardDef = { id: hidden, name: 'Lá cũ', kind: 'monster', monsterType: 'normal',
    level: 4, atk: 1000, def: 500, effects: [], tags: [] };
  const s = scenario({ db: [card], p1: { hand: [hidden] } });
  const view = viewFor(s, 0);
  const guess = model(view, 0, { [hidden]: card }, 7);
  expect(guess.cards[uid(s, 1, 'hand')].defId).not.toBe(hidden);
  expect(model(viewFor(s, 1), 1, { [hidden]: card }, 7).cards[uid(s, 1, 'hand')].defId).toBe(hidden);
});

test('thế bài giả giữ tên lá mà người chơi được phép tìm trong bộ', () => {
  const s = scenario({ p0: { deck: ['vo-tri', 'thi'] } });
  const known = uid(s, 0, 'deck', 1);
  s.prompt = { id: 11, kind: 'target', player: 0, options: [known], min: 1, max: 1 };
  const view = viewFor(s, 0);
  expect(model(view, 0, s.db, 10).cards[known].defId).toBe('thi');
});

test('dựng bàn từ danh sách bộ của mình mà không đọc lá thật trước khi rút', () => {
  const s = scenario({ p0: { hand: ['thi'], deck: ['luong-ve', 'vo-tri'] }, p1: { extra: ['thi-max'] } });
  const ownDeck = { main: ['thi', 'vo-tri', 'luong-ve'], extra: [] };
  const view = decision(s).view;
  const world = model(view, 0, s.db, 3, ownDeck);
  expect(world.players[0].deck.map(uid => world.cards[uid].defId).sort()).toEqual(['luong-ve', 'vo-tri']);
  const unknown = world.db[world.cards[uid(s, 1, 'extra')].defId];
  expect(unknown.fusionMaterials).toBeUndefined();
  s.cards[uid(s, 0, 'deck')].defId = 'thi';
  s.players[0].deck.reverse();
  expect(model(decision(s).view, 0, s.db, 3, ownDeck)).toEqual(world);
});

test('cấp 1 thường bỏ pha chiến đấu dù có thể đánh trực tiếp', () => {
  const s = scenario({ turn: 3, phase: 'battle', p0: { mmz: [{ id: 'vo-tri' }] } });
  s.battleStep = 'battle';
  const d = decision(s);
  const skips = Array.from({ length: 60 }, (_, i) => chooseBotAction(1, { ...d, view: { ...d.view, nextUid: i + 4 } }, s.db))
    .filter(action => action.type === 'nextPhase');
  expect(skips.length).toBeGreaterThan(35);
  expect(skips.length).toBeLessThan(60);
});

const handTrap: CardDef = {
  id: 'test-hand-trap', name: 'Bẫy tay thử', kind: 'monster', monsterType: 'effect', level: 3, atk: 0, def: 0, tags: [],
  effects: [{ type: 'quick', from: 'hand',
    cost: [{ type: 'sendToGrave', target: { select: 'self' } }],
    actions: [{ type: 'negate', target: { select: 'chainLink' } }] }],
};

test('cấp 4 giữ hand-trap ở cửa sổ trống, cấp 5 dùng khi chặn được đòn kết liễu', () => {
  const make = (damage: boolean) => {
    const spell: CardDef = { id: 'test-switch', name: 'Phép thử', kind: 'spell', subtype: 'normal', tags: [],
      effects: [{ type: 'activate', actions: damage ? [{ type: 'damage', side: 'opponent', amount: 3000 }] : [{ type: 'heal', amount: 100 }] }] };
    const s = scenario({ db: [handTrap, spell], turn: 2, turnPlayer: 1,
      p0: { hand: [handTrap.id], lp: 2000 }, p1: { hand: [spell.id] } });
    return applyAction(s, 1, { type: 'activate', uid: uid(s, 1, 'hand'), effectIndex: 0 }).state;
  };
  const empty = make(false);
  expect(decision(empty).actions).toHaveLength(2);
  expect(chooseBotAction(4, decision(empty), empty.db, deterministic)).toEqual({ type: 'pass' });
  const lethal = make(true);
  expect(chooseBotAction(5, decision(lethal), lethal.db, deterministic)).toMatchObject({ type: 'activate' });
});

test('cấp 4 và cấp 5 dùng quái yếu dọn vật cản để dành quái mạnh đánh kết liễu', () => {
  const monster = (id: string, atk: number, def: number): CardDef => ({
    id, name: id, kind: 'monster', monsterType: 'normal', level: 4, atk, def, tags: [], effects: [],
  });
  const strong = monster('strong', 3000, 1000);
  const weak = monster('weak', 1800, 1000);
  const guard = monster('guard', 1000, 1700);
  const s = scenario({ db: [strong, weak, guard], phase: 'battle', turn: 2,
    p0: { mmz: [{ id: strong.id }, { id: weak.id }] }, p1: { lp: 2800, mmz: [{ id: guard.id, pos: 'def' }] } });
  s.battleStep = 'battle';
  for (const level of [4, 5] as const) {
    const first = chooseBotAction(level, decision(s), s.db, deterministic);
    expect(first).toEqual({ type: 'attack', attacker: uid(s, 0, 'mmz', 1), target: uid(s, 1, 'mmz') });
    const next = applyAction(s, 0, first).state;
    expect(applyAction(next, 0, chooseBotAction(level, decision(next), s.db, deterministic)).state.winner).toBe(0);
  }
});

test('cấp 5 có nước dự phòng hợp lệ khi hết ngân sách', () => {
  const s = scenario({ p0: { hand: ['thi', 'vo-tri'] } });
  const d = decision(s);
  expect(d.actions).toContain(chooseBotAction(5, d, s.db, { milliseconds: 0 }));
});

test('bot trả lời trigger hợp lệ khi định nghĩa nguồn còn ẩn', () => {
  const s = scenario({ p1: { hand: ['thi'] } });
  s.pendingTriggers = [{ uid: uid(s, 1, 'hand'), effectIndex: 0, controller: 1, optional: true }];
  s.prompt = { id: 32, player: 0, kind: 'optionalTrigger', options: [0], min: 0, max: 1 };
  const d = decision(s);
  expect(d.actions).toHaveLength(2);
  for (const level of [4, 5] as const) expect(d.actions).toContain(chooseBotAction(level, d, s.db, deterministic));
});

test('bot vẫn chọn được nước khi legalActions có hiệu ứng từ một lá chưa lộ trong bộ', () => {
  const card: CardDef = { ...handTrap, id: 'test-from-deck', effects: [{ type: 'ignition', from: 'deck', actions: [{ type: 'heal', amount: 100 }] }] };
  const s = scenario({ db: [card], p0: { deck: [card.id] } });
  const d = decision(s);
  expect(d.actions).toContainEqual({ type: 'activate', uid: uid(s, 0, 'deck'), effectIndex: 0 });
  for (const { level } of BOT_LEVELS) expect(d.actions).toContain(chooseBotAction(level, d, s.db, deterministic));
});
