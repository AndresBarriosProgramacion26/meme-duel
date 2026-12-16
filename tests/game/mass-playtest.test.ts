import { afterAll, describe, expect, test } from 'vitest';
import { applyAction } from '../../src/engine/apply';
import { defOf } from '../../src/engine/effects/filter';
import { legalActions } from '../../src/engine/legal';
import { canUseXyzMaterial, hostOf } from '../../src/engine/overlay';
import { nextRandom } from '../../src/engine/rng';
import { createGame } from '../../src/engine/setup';
import type { Action, CardInst, GameEvent, GameState, PlayerId, Zone } from '../../src/engine/types';
import { isExtraDeckMonster } from '../../src/engine/zones';
import type { playtestSetup } from '../fixtures/playtest-decks';

const players = [0, 1] as const;
const maxMoves = 2_000;
const defaultSeed = 120_001;
const defaultGames = 2_000;
const env = (globalThis as { process?: { env: Record<string, string | undefined> } }).process?.env ?? {};
const summonEvents = [
  'fusionSummoned', 'ritualSummoned', 'synchroSummoned', 'xyzSummoned', 'linkSummoned', 'pendulumSummoned',
] as const;

function invariant(ok: unknown, message: string): asserts ok {
  if (!ok) throw new Error(message);
}

/** Mỗi uid của Main/Extra ban đầu phải xuất hiện đúng một lần, kể cả khi trở thành nguyên liệu Xyz. */
function checkState(s: GameState, initial: Record<number, CardInst>): void {
  const visited = new Set<number>();
  const checkCard = (uid: number, zone: Zone, player?: PlayerId, index?: number) => {
    const c = s.cards[uid];
    invariant(c?.zone === zone && c.uid === uid && !visited.has(uid), `Uid ${uid} thiếu, trùng hoặc sai vùng ${zone}`);
    visited.add(uid);
    const d = defOf(s, uid);
    invariant(d && players.includes(c.owner) && players.includes(c.controller), `Uid ${uid} thiếu dữ liệu lá hoặc sai chủ`);
    const monsterZone = zone === 'mmz' || zone === 'emz';
    if (monsterZone) {
      invariant(d.kind === 'monster', `${d.id} nằm trong vùng quái`);
      if (d.monsterType === 'link') invariant(c.faceUp && c.position === 'atk', `${d.id} Link bị úp hoặc ở thế thủ`);
    }
    if (c.token) {
      const host = zone === 'overlay' ? hostOf(s, uid) : undefined;
      invariant(c.faceUp && !initial[uid] && (monsterZone || (host !== undefined && canUseXyzMaterial(s, host, uid))),
        `Token ${uid} sai vùng hoặc bị úp`);
    } else invariant(initial[uid]?.owner === c.owner && initial[uid].defId === c.defId, `Uid ${uid} đổi chủ hoặc định nghĩa lá`);
    if (c.equippedTo !== null) {
      const host = s.cards[c.equippedTo];
      invariant(zone === 'stz' && c.faceUp && host?.faceUp && (host.zone === 'mmz' || host.zone === 'emz'),
        `${d.id} trang bị cho quái không còn hợp lệ trên sân`);
    }
    if (zone === 'stz') invariant(d.kind !== 'monster' || c.equippedTo !== null || (d.pendulum && c.faceUp && (index === 0 || index === 4)),
      `${d.id} nằm trong vùng Phép/Bẫy mà không có Trang bị hoặc Scale hợp lệ`);
    if (zone === 'field') invariant(d.kind === 'spell' && d.subtype === 'field', `${d.id} nằm trong vùng Phép Sân`);
    if (zone === 'hand' || zone === 'deck') invariant(!isExtraDeckMonster(d), `${d.id} Extra Deck nằm ở ${zone}`);
    if (zone === 'extra') invariant(isExtraDeckMonster(d) || (d.pendulum && c.faceUp), `${d.id} Main Deck nằm sai ở Extra Deck`);
    if (player !== undefined) {
      const holder = monsterZone || zone === 'stz' || zone === 'field' || zone === 'hand' ? c.controller : c.owner;
      invariant(holder === player, `${d.id} nằm vùng ${zone} của sai người`);
    }
    if (c.overlay.length) invariant(d.monsterType === 'xyz' && monsterZone, `${d.id} giữ nguyên liệu ngoài quái Xyz trên sân`);
  };

  invariant(s.emz.length === 2, 'Sai số ô EMZ');
  for (const uid of s.emz) if (uid !== null) checkCard(uid, 'emz');
  for (const p of players) {
    const pl = s.players[p];
    invariant(s.emz.filter(uid => uid !== null && s.cards[uid].controller === p).length <= 1, `Người ${p} điều khiển cả hai ô EMZ`);
    invariant(Number.isSafeInteger(pl.lp) && pl.lp >= 0 && (pl.lp > 0 || s.winner !== null), `LP không hợp lệ: ${pl.lp}`);
    invariant(pl.mmz.length === 5 && pl.stz.length === 5, 'Sai số ô MMZ/STZ');
    for (const zone of ['hand', 'deck', 'extra', 'gy', 'banished'] as const)
      for (const uid of pl[zone]) checkCard(uid, zone, p);
    for (const zone of ['mmz', 'stz'] as const)
      pl[zone].forEach((uid, i) => { if (uid !== null) checkCard(uid, zone, p, i); });
    if (pl.field !== null) checkCard(pl.field, 'field', p);
  }
  const cards = Object.values(s.cards);
  for (const c of cards)
    for (const uid of c.overlay) checkCard(uid, 'overlay');
  for (const c of cards)
    invariant(visited.has(c.uid), `Uid ${c.uid} có trong cards nhưng vắng ở tất cả các vùng`);
  for (const uid in initial)
    invariant(visited.has(Number(uid)), `Mất uid ban đầu ${uid}`);
}

interface Coverage {
  moves: number;
  longest: number;
  finished: number;
  profiles: Set<string>;
  events: Partial<Record<GameEvent['type'], number>>;
  wrappedXyz: number;
  wrappedDetach: number;
}

function emptyCoverage(): Coverage {
  return { moves: 0, longest: 0, finished: 0, profiles: new Set(), events: {}, wrappedXyz: 0, wrappedDetach: 0 };
}

function checkStep(before: GameState, s: GameState, events: GameEvent[], stats: Coverage): void {
  const heal = events.filter(e => e.type === 'lpGained').reduce((sum, e) => sum + (e.amount ?? 0), 0);
  const lp = (state: GameState) => state.players[0].lp + state.players[1].lp;
  invariant(lp(s) <= lp(before) + heal, 'Tổng LP tăng ngoài hiệu ứng hồi LP');
  for (const e of events) {
    if (e.type === 'attackDeclared' && before.prompt?.kind === 'replay')
      invariant(before.attack?.choosingInitialTarget, 'Replay phát lại tuyên bố tấn công');
    if (e.type === 'sentToGrave' && (e.from === 'mmz' || e.from === 'emz') && e.card !== undefined) {
      const old = before.cards[e.card];
      if (old?.zone === e.from && !old.faceUp)
        invariant(!defOf(before, e.card).pendulum, 'Quái Pendulum úp trên sân bị chuyển vào mộ');
    }
    stats.events[e.type] = (stats.events[e.type] ?? 0) + 1;
    if (e.card === undefined || !s.cards[e.card] || !defOf(s, e.card).tags.includes('wrapped')) continue;
    if (e.type === 'xyzSummoned') stats.wrappedXyz++;
    if (e.type === 'detached') {
      invariant(e.host !== undefined && before.cards[e.host]?.overlay.includes(e.card)
        && !s.cards[e.host]?.overlay.includes(e.card), 'Nguyên liệu Wrapped chưa được tháo đúng khỏi quái Xyz');
      stats.wrappedDetach++;
    }
  }
}

function play(seed: number, { tags, actionRng, ...setup }: ReturnType<typeof playtestSetup>, stats: Coverage): void {
  let rng = actionRng;
  let s = createGame({ ...setup, seed });
  const initial = s.cards;
  tags.forEach(tag => stats.profiles.add(tag));
  const history: { player: PlayerId; action: Action }[] = [];
  let move = 0;
  try {
    checkState(s, initial);
    for (; move < maxMoves && s.winner === null; move++) {
      const player = s.prompt?.player ?? s.turnPlayer;
      const actions = legalActions(s, player);
      invariant(actions.length, `Hết hành động ở prompt ${s.prompt?.kind ?? 'trạng thái mở'}`);
      invariant(!legalActions(s, (1 - player) as PlayerId).length, 'Cả hai người có hành động cùng lúc');
      if (s.prompt && s.prompt.kind !== 'priority')
        invariant(actions.every(a => a.type === 'respond' && a.promptId === s.prompt!.id), 'Prompt có hành động sai loại');
      const [r, next] = nextRandom(rng);
      rng = next;
      const action = actions[Math.floor(r * actions.length)];
      history.push({ player, action });
      if (history.length > 8) history.shift();
      const result = applyAction(s, player, action);
      checkState(result.state, initial);
      checkStep(s, result.state, result.events, stats);
      s = result.state;
      stats.moves++;
    }
    invariant(s.winner !== null, 'Vượt giới hạn số nước');
    stats.finished++;
    stats.longest = Math.max(move, stats.longest);
  } catch (cause) {
    const last = history.at(-1)?.action;
    const uid = last && ('uid' in last ? last.uid : last.type === 'attack' ? last.attacker : undefined);
    const lastCard = uid === undefined ? null : s.cards[uid]?.defId;
    const trace = { seed, tags, move: move + 1, turn: s.turn, phase: s.phase, lastCard, prompt: s.prompt, history, log: s.log.slice(-12) };
    throw new Error(JSON.stringify(trace), { cause });
  }
}

// Cả catalog và bộ mẫu công khai đều đã ẩn Wrapped. Chạy thêm một ván riêng
// bằng định nghĩa gốc để giữ phép thử Xyz mà không thay đổi dãy seed công khai.
test.skipIf(!env.PLAYTEST)('Wrapped triệu hồi Xyz và tháo nguyên liệu trong một ván đầy đủ', async () => {
  const { CARD_DB_ALL } = await import('../../src/game/decks');
  const wrapped = Object.values(CARD_DB_ALL).filter(c => c.tags.includes('wrapped'));
  const deck = {
    main: wrapped.filter(c => !isExtraDeckMonster(c)).flatMap(c => [c.id, c.id]),
    extra: wrapped.filter(isExtraDeckMonster).map(c => c.id),
  };
  const db = Object.fromEntries(wrapped.map(c => [c.id, c]));
  const seed = 120_002;
  const stats = emptyCoverage();
  play(seed, { tags: ['wrapped', 'wrapped'], decks: [deck, deck], db, firstPlayer: 0, actionRng: seed }, stats);
  console.log('PLAYTEST_WRAPPED_RESULT ' + JSON.stringify({
    seed, moves: stats.moves, wrappedXyz: stats.wrappedXyz, wrappedDetach: stats.wrappedDetach,
  }));
  expect(stats.finished).toBe(1);
  expect(stats.wrappedXyz).toBeGreaterThan(0);
  expect(stats.wrappedDetach).toBeGreaterThan(0);
});

describe.skipIf(!env.PLAYTEST)('playtest bot ngẫu nhiên theo seed', () => {
  const first = Number(env.PLAYTEST_SEED ?? defaultSeed);
  const games = Number(env.PLAYTEST_GAMES ?? defaultGames);
  invariant(Number.isSafeInteger(games) && games > 0 && Number.isSafeInteger(first) && Number.isSafeInteger(first + games),
    'PLAYTEST_SEED và PLAYTEST_GAMES phải là số nguyên hợp lệ');
  const stats = emptyCoverage();
  // Giữ giới hạn 15 phút cho từng lô theo docs/rules/BUGS.md.
  // Độ phủ được kiểm một lần trên toàn bộ dãy, kể cả lô cuối chưa đủ 400 ván.
  const batchSize = 400;
  for (let start = first; start < first + games; start += batchSize) {
    const end = Math.min(start + batchSize, first + games);
    test(`seed ${start}–${end - 1}`, async () => {
      const { playtestSetup } = await import('../fixtures/playtest-decks');
      const failures = new Map<string, { count: number; trace: string; stack?: string }>();
      for (let seed = start; seed < end; seed++) {
        try {
          play(seed, playtestSetup(seed), stats);
        } catch (e) {
          if (!(e instanceof Error) || !(e.cause instanceof Error)) throw e;
          const key = e.cause.message.replace(/\b\d+\b/g, '#');
          const previous = failures.get(key);
          if (previous) previous.count++;
          else failures.set(key, { count: 1, trace: e.message, stack: e.cause.stack });
        }
      }
      if (failures.size) throw new Error([...failures].map(([msg, f]) => `${f.count} ván: ${msg}\n${f.trace}\n${f.stack}`).join('\n\n'));
    }, 900_000);
  }
  afterAll(async () => {
    const { playtestProfiles } = await import('../fixtures/playtest-decks');
    const uncovered = playtestProfiles.map(p => p.tag).filter(tag => !stats.profiles.has(tag));
    console.log('PLAYTEST_RESULT ' + JSON.stringify({
      first, games, finished: stats.finished, moves: stats.moves, longest: stats.longest, profiles: stats.profiles.size, uncovered,
      summons: Object.fromEntries(summonEvents.map(event => [event, stats.events[event] ?? 0])),
    }));
    expect(stats.finished).toBe(games);
    if (games >= defaultGames) {
      expect(uncovered).toEqual([]);
      for (const event of summonEvents) expect(stats.events[event], event).toBeGreaterThan(0);
    }
  });
});
