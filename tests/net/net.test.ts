import { describe, expect, it } from 'vitest';
import type { CardDef } from '../../src/cards/schema';
import { CARD_DB, DECKS } from '../../src/game/decks';
import { joinGame } from '../../src/net/client';
import type { Hello } from '../../src/net/handshake';
import { startHost, type NetGame } from '../../src/net/host';
import { heartbeat, memoryPair, parseMsg, type Msg } from '../../src/net/protocol';
import type { PlayerView } from '../../src/engine';

const deck = (i: number) => DECKS[i].list;
const yes = async () => true;
const tick = () => new Promise(r => setTimeout(r, 0));

async function connect(opts: { guestDeck?: Hello['deck']; guestCustom?: CardDef[]; hostConfirm?: () => Promise<boolean> } = {}) {
  const [h, g] = memoryPair();
  const seen: Msg[] = [];
  g.onMessage(m => seen.push(m));
  const host = startHost({ conn: h, me: { name: 'Chủ', deck: deck(0), custom: [] }, confirm: opts.hostConfirm ?? yes, seed: 7 });
  const guest = joinGame({ conn: g, me: { name: 'Khách', deck: opts.guestDeck ?? deck(1), custom: opts.guestCustom ?? [] }, confirm: yes });
  return { h, g, seen, host, guest };
}

/** Không lá nào khách không được thấy (tay/lá úp của host, bộ bài) có defId trong view. */
function leaks(view: PlayerView): string[] {
  const out: string[] = [];
  for (const c of Object.values(view.cards)) {
    if ('hidden' in c) { if ('defId' in c) out.push(`uid ${c.uid} ẩn nhưng có defId`); continue; }
    if (c.zone === 'deck') out.push(`lá ${c.uid} trong bộ bài lộ ${c.defId}`);
    if (c.controller === 0 && (c.zone === 'hand' || !c.faceUp)) out.push(`lá ${c.uid} của host (${c.zone}) lộ ${c.defId}`);
  }
  return out;
}

describe('protocol', () => {
  it('chặn message hỏng, lạ, sai phiên bản', () => {
    expect(parseMsg({ v: 1, t: 'action', action: { type: 'nextPhase', to: 'end' } })).not.toBeNull();
    expect(parseMsg({ v: 1, t: 'action', action: { type: 'nextPhase', to: 'draw' } })).toBeNull();
    expect(parseMsg(null)).toBeNull();
    expect(parseMsg('xin chào')).toBeNull();
    expect(parseMsg({ v: 2, t: 'ping', at: 1 })).toBeNull();
    expect(parseMsg({ v: 1, t: 'hack' })).toBeNull();
    expect(parseMsg({ v: 1, t: 'action', action: { type: 'activate', uid: '1', effectIndex: 0 } })).toBeNull();
    expect(parseMsg({ v: 1, t: 'action', action: { type: 'winGame' } })).toBeNull();
    expect(parseMsg({ v: 1, t: 'hello', name: 'x', deck: { main: [], extra: [] }, custom: [{ id: 'hong' }] })).toBeNull();
    expect(parseMsg({ v: 1, t: 'action', action: { type: 'attack', attacker: 3, target: null } }))
      .toEqual({ v: 1, t: 'action', action: { type: 'attack', attacker: 3, target: null } });
  });

  it('heartbeat đo độ trễ và tự trả pong', async () => {
    const [a, b] = memoryPair();
    heartbeat(b, () => {}, () => {}, 1000, 5);
    const rtts: number[] = [];
    const stop = heartbeat(a, ms => rtts.push(ms), () => {}, 1000, 5);
    await new Promise(r => setTimeout(r, 30));
    stop(); a.close();
    expect(rtts.length).toBeGreaterThan(0);
  });
});

describe('host + client qua transport trong bộ nhớ', () => {
  it('chơi tới hết ván; khách không bao giờ thấy defId lá trên tay hay lá úp của host', async () => {
    const { h, g, seen, host, guest } = await connect();
    const [H, G] = await Promise.all([host, guest]);
    let steps = 0;
    // Hai bên đều chọn action đầu tiên (thường là pass/nextPhase), giới hạn số bước cho ván kết thúc nhờ hết bài.
    while (H.match.actor() !== null && steps < 3000) {
      const p = H.match.actor()!;
      if (p === 0) {
        const acts = H.match.viewOf(0).actions;
        H.match.submit(0, acts.find(a => a.type === 'normalSummon' || a.type === 'setSpellTrap') ?? acts.find(a => a.type === 'nextPhase' && !a.to) ?? acts[acts.length - 1]);
      } else {
        await tick();
        const acts = G.match.viewOf(1).actions;
        G.match.submit(1, acts.find(a => a.type === 'normalSummon' || a.type === 'attack') ?? acts.find(a => a.type === 'nextPhase' && !a.to) ?? acts[acts.length - 1]);
        await tick();
      }
      steps++;
    }
    await tick();
    expect(H.match.state().winner).not.toBeNull();
    const views = seen.filter(m => m.t === 'view');
    expect(views.length).toBeGreaterThan(10);
    for (const m of views) expect(leaks(m.view)).toEqual([]);
    // Có lúc host thực sự có lá úp/tay mà khách chỉ thấy dạng ẩn.
    expect(views.some(m => Object.values(m.view.cards).some(c => 'hidden' in c))).toBe(true);
    expect(G.match.viewOf(1).view.winner).toBe(H.match.state().winner);
    H.leave(); G.leave();
    void h; void g;
  });

  it('khách gửi action không hợp lệ thì bị từ chối, state không đổi', async () => {
    const { g, host, guest } = await connect();
    const [H, G] = await Promise.all([host, guest]);
    const rejects: string[] = [];
    G.onReject(r => rejects.push(r));
    const before = JSON.stringify(H.match.state());
    const hostHand = H.match.state().players[0].hand[0];
    g.send({ v: 1, t: 'action', action: { type: 'normalSummon', uid: hostHand, tributes: [] } }); // lá của host
    g.send({ v: 1, t: 'action', action: { type: 'activate', uid: hostHand, effectIndex: 0 } }); // kích hoạt lá trên tay host
    g.sendRaw({ v: 1, t: 'action', action: { type: 'winGame' } }); // hỏng: bị parseMsg chặn, không trả lời
    await tick(); await tick();
    expect(rejects).toEqual(['Nước đi không hợp lệ lúc này.', 'Nước đi không hợp lệ lúc này.']);
    expect(JSON.stringify(H.match.state())).toBe(before);
    H.leave(); G.leave();
  });

  it('bộ bài khách sai thì cả hai bên nhận lỗi rõ ràng', async () => {
    const { host, guest } = await connect({ guestDeck: { main: ['khong-co-la-nay'], extra: [] } });
    await expect(host).rejects.toThrow(/Không bắt đầu được trận/);
    await expect(guest).rejects.toThrow(/Không bắt đầu được trận/);
  });

  it('từ chối bộ có lá tạm rút trước khi hỏi về lá tự tạo hoặc gửi bàn đấu', async () => {
    const before = deck(1);
    const guestDeck = { ...before, main: ['ca-ro-cam-dep-lao', ...before.main.slice(1)] };
    const custom = { ...CARD_DB['vo-tri'], id: 'la-thu', name: 'Lá thử' };
    let asked = false;
    for (const opts of [{ guestDeck, guestCustom: [custom] }, { guestCustom: [{ ...custom, id: 'ca-ro-cam-dep-lao' }] }]) {
      const { host, guest, seen } = await connect({ ...opts, hostConfirm: async () => (asked = true) });
      for (const result of await Promise.allSettled([host, guest])) {
        expect(result.status).toBe('rejected');
        if (result.status === 'rejected') expect(result.reason.message).toMatch(/tạm rút/);
      }
      expect(asked).toBe(false);
      expect(seen.some(m => m.t === 'view')).toBe(false);
    }
  });

  it('khách mới từ chối bộ tạm rút do chủ phòng phiên bản cũ gửi', async () => {
    const [h, g] = memoryPair();
    const guest = joinGame({ conn: g, me: { name: 'Khách', deck: deck(1), custom: [] }, confirm: yes });
    h.send({ v: 1, t: 'hello', name: 'Chủ', deck: { ...deck(0), main: ['banh-mi-ten-lua', ...deck(0).main.slice(1)] }, custom: [] });
    h.send({ v: 1, t: 'error', message: 'Dừng phiên thử.' });
    await expect(guest).rejects.toThrow(/tạm rút/);
  });

  it('lá tự tạo: chủ phòng từ chối thì trận không bắt đầu', async () => {
    const custom: CardDef = { ...Object.values(CARD_DB).find(c => c.kind === 'monster' && c.monsterType === 'normal')!, id: 'la-tu-tao', name: 'Lá tự tạo' };
    const asked: string[] = [];
    const { host, guest } = await connect({ guestCustom: [custom], hostConfirm: async () => { asked.push('x'); return false; } });
    await expect(host).rejects.toThrow(/từ chối/);
    await expect(guest).rejects.toThrow(/từ chối/);
    expect(asked).toEqual(['x']);
  });

  it('rớt kết nối thì báo trạng thái closed cho bên còn lại', async () => {
    const { host, guest } = await connect();
    const [H, G]: NetGame[] = await Promise.all([host, guest]);
    G.leave();
    await tick(); await tick();
    expect(H.status().phase).toBe('closed');
    expect(H.status().message).toMatch(/ngắt kết nối/);
  });

  it('đầu hàng báo người thắng cho cả hai', async () => {
    const { host, guest } = await connect();
    const [H, G] = await Promise.all([host, guest]);
    expect(G.matchId).toBe(H.matchId);
    expect(H.matchId).toMatch(/^net-[0-9a-f]{16}$/);
    G.resign();
    await tick();
    expect(H.status()).toMatchObject({ phase: 'ended', winner: 0 });
    expect(G.status()).toMatchObject({ phase: 'ended', winner: 0 });
    H.leave();
  });
});
