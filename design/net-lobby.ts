// Khung "Tạo phòng / Vào phòng" cho trang chơi + thanh trạng thái kết nối trong trận.
// Kết nối xong thì trả NetGame qua onReady; màn trận (của trang chơi) chỉ dùng game.match như mọi Match khác.
import { h } from './shared';
import { bindText } from '../src/i18n/dom';
import { word } from '../src/i18n/locale';
import { phrase } from '../src/i18n/phrases';
import './screens.css';
import './net-lobby.css';
import type { CardDef } from '../src/cards/schema';
import { DECKS } from '../src/game/decks';
import { joinGame } from '../src/net/client';
import type { ConfirmCustom, Hello } from '../src/net/handshake';
import { startHost, type NetGame, type NetStatus } from '../src/net/host';
import { reportMatchEnd, settlementText } from '../src/economy/match-hook';
import { createRoom, isRoomCode, joinRoom, normalizeCode } from '../src/net/peer';

const NAME_KEY = 'meme-duel.net.name';
const DECK_KEY = 'meme-duel.net.deck';
const load = (k: string) => { try { return localStorage.getItem(k) ?? ''; } catch { return ''; } };
const save = (k: string, v: string) => { try { localStorage.setItem(k, v); } catch { /* bị chặn: chỉ không nhớ */ } };
const esc = (s: string) => s.replace(/[&<>"]/g, ch => `&#${ch.charCodeAt(0)};`);

/** Lá tự tạo của mình. Trình tạo bài chưa lưu lá nào nên tạm là rỗng; khi có, đọc từ kho của trình tạo bài ở đây. */
const myCustomCards = (): CardDef[] => [];

/** Hỏi Chấp nhận/Từ chối lá tự tạo của đối thủ (spec mục 9). */
const confirmCustom: ConfirmCustom = (cards, who) => new Promise(resolve => {
  const dlg = h<HTMLDialogElement>(`<dialog class="net-custom">
    <h3>${esc(who)} dùng ${cards.length} lá tự tạo</h3>
    <ul>${cards.map(c => `<li><b>${esc(c.name)}</b> <small>${c.kind === 'monster' ? `${c.level ?? c.rank ?? ''}★ ${c.atk ?? '?'}/${c.def ?? '?'}` : c.kind}</small></li>`).join('')}</ul>
    <div class="net-row"><button class="btn" value="no">Từ chối</button><button class="btn btn--primary" value="yes">Chấp nhận</button></div>
  </dialog>`);
  dlg.querySelectorAll('button').forEach(b => { b.onclick = () => { dlg.close(); dlg.remove(); resolve(b.value === 'yes'); }; });
  dlg.oncancel = () => resolve(false);
  document.body.append(dlg);
  dlg.showModal();
});

export const roomLink = (code: string) => `${location.origin}${location.pathname}?room=${code}`;

/** Gắn khung phòng vào root. `?room=XXXXXX` trên URL thì điền sẵn mã. */
export function mountLobby(root: HTMLElement, onReady: (game: NetGame, myName: string) => void): void {
  const fromUrl = normalizeCode(new URLSearchParams(location.search).get('room') ?? '');
  const box = h(`<section class="net-lobby panel" aria-label="Chơi với bạn">
    <h2>Chơi với bạn</h2>
    <div class="net-row">
      <label>Tên <input id="net-name" maxlength="20" placeholder="Bạn" autocomplete="nickname"></label>
      <label>Bộ bài <select id="net-deck">${DECKS.map(d => `<option value="${d.id}">${esc(d.name)}</option>`).join('')}</select></label>
    </div>
    <div class="net-row">
      <button class="btn btn--primary" id="net-create">🃏 Tạo phòng</button>
      <form class="join" id="net-join" novalidate>
        <input id="net-code" maxlength="6" placeholder="Mã 6 ký tự" aria-label="Mã phòng" autocomplete="off" spellcheck="false">
        <button class="btn">Vào phòng</button>
      </form>
    </div>
    <div class="room-box" id="net-room" hidden>
      <span>Mã phòng</span><span class="room-code" id="net-room-code"></span>
      <button class="btn btn--sm" id="net-copy">Chép link mời</button>
      <small style="flex-basis:100%">Đang chờ bạn vào… gửi link hoặc mã cho họ. Giữ tab này mở.</small>
    </div>
    <p class="join-msg" id="net-msg" aria-live="polite"></p>
  </section>`);
  root.append(box);
  const $ = <T extends HTMLElement>(id: string) => box.querySelector<T>(`#${id}`)!;
  const name = $<HTMLInputElement>('net-name'), deck = $<HTMLSelectElement>('net-deck'), code = $<HTMLInputElement>('net-code');
  const msg = $('net-msg');
  name.value = load(NAME_KEY);
  deck.value = load(DECK_KEY) || DECKS[0].id;
  code.value = fromUrl;
  const say = (text: string, kind: 'ok' | 'bad' | '' = '') => { msg.textContent = text; msg.className = `join-msg${kind ? ` is-${kind}` : ''}`; };
  const busy = (on: boolean) => box.querySelectorAll<HTMLButtonElement | HTMLInputElement | HTMLSelectElement>('button:not(#net-copy), input, select').forEach(el => { el.disabled = on; });
  let myName = '';
  const me = (): Hello => {
    save(NAME_KEY, name.value.trim()); save(DECK_KEY, deck.value);
    myName = name.value.trim() || 'Bạn';
    return { name: myName, deck: DECKS.find(d => d.id === deck.value)!.list, custom: myCustomCards() };
  };
  const done = (game: NetGame) => { box.remove(); onReady(game, myName); };
  const fail = (e: unknown) => { busy(false); $('net-room').hidden = true; say((e as Error).message, 'bad'); };

  $('net-create').onclick = async () => {
    busy(true); say('Đang tạo phòng…');
    try {
      const room = await createRoom();
      $('net-room').hidden = false;
      $('net-room-code').textContent = room.code;
      $('net-copy').onclick = async () => {
        const b = $('net-copy');
        try { await navigator.clipboard.writeText(roomLink(room.code)); b.textContent = 'Đã chép ✓'; }
        catch { b.textContent = roomLink(room.code); }
        setTimeout(() => (b.textContent = 'Chép link mời'), 1800);
      };
      say('');
      const conn = await room.guest;
      say('Bạn đã vào, đang trao bộ bài…', 'ok');
      done(await startHost({ conn, me: me(), confirm: confirmCustom }));
    } catch (e) { fail(e); }
  };

  code.oninput = () => { code.value = normalizeCode(code.value).slice(0, 6); say(''); };
  $<HTMLFormElement>('net-join').onsubmit = async e => {
    e.preventDefault();
    if (!isRoomCode(code.value)) { say(`Mã phòng có 6 ký tự chữ/số (đang có ${code.value.length}).`, 'bad'); code.focus(); return; }
    busy(true); say(`Đang vào phòng ${code.value}…`);
    try {
      const conn = await joinRoom(code.value);
      say('Đã nối, đang trao bộ bài…', 'ok');
      done(await joinGame({ conn, me: me(), confirm: confirmCustom }));
    } catch (err) { fail(err); }
  };
  if (fromUrl) code.focus();
  else if (new URLSearchParams(location.search).get('net') === 'host') $('net-create').click(); // từ nút Tạo phòng ở trang chủ
}

/** Thanh trạng thái trong trận: chấm màu + độ trễ, báo rõ khi rớt. Trả phần tử để trang chơi đặt chỗ nào tuỳ ý. */
export function netStatusBar(game: NetGame): HTMLElement {
  const el = h(`<div class="net-status" role="status" aria-live="polite"><i></i><span></span><button class="btn btn--sm btn--ghost">Đầu hàng</button></div>`);
  const text = el.querySelector('span')!;
  const resign = el.querySelector('button')!;
  resign.onclick = () => { if (confirm(word('Đầu hàng ván này?'))) game.resign(); };
  const draw = (s: NetStatus) => {
    el.dataset.phase = s.phase;
    resign.hidden = s.phase !== 'playing' || game.match.viewOf(game.me).view.winner !== null;
    const vs = `vs ${game.opponent.name}`;
    const finished = game.match.viewOf(game.me).view.winner !== null;
    bindText(text, () => {
      if (s.phase === 'playing') return `${vs} · ${word('Đã kết nối')}${s.rtt === null ? '' : ` · ${s.rtt} ms`}`;
      if (s.phase === 'ended') return `${vs} · ${phrase(s.message ?? 'Ván đã kết thúc.')} ${word(s.winner === game.me ? 'Bạn thắng!' : 'Bạn thua.')}`;
      if (finished) return `${vs} · ${word('Ván đã xong.')} ${word(s.message ?? '')}`;
      return `${vs} · ${word(s.message ?? 'Mất kết nối.')} ${word('Ván dừng tại đây (chưa hỗ trợ kết nối lại).')}`;
    });
  };
  draw(game.status());
  game.onStatus(draw);
  game.match.subscribe(game.me, () => draw(game.status()));
  return el;
}

export interface DuelStart { match: NetGame['match']; me: NetGame['me']; names: [string, string]; db: NetGame['db'] }

/**
 * Trang chơi gọi một lần: URL có `?room=XXXXXX` hoặc `?net` thì thay màn chọn bộ (#setup) bằng khung phòng,
 * kết nối xong thì gọi startDuel và gắn thanh trạng thái vào .topbar. Trả true nếu đang ở chế độ mạng.
 */
export function mountNetIfAsked(startDuel: (o: DuelStart) => void): boolean {
  const q = new URLSearchParams(location.search);
  if (!q.has('room') && !q.has('net')) return false;
  const setup = document.getElementById('setup');
  if (setup) setup.hidden = true;
  const holder = h(`<section class="setup net-setup"></section>`);
  document.body.append(holder);
  mountLobby(holder, (game, myName) => {
    holder.remove();
    if (import.meta.env.DEV) (window as unknown as { __netGame: NetGame }).__netGame = game; // để thử 2 tab bằng script
    const names: [string, string] = game.me === 0 ? [myName, game.opponent.name] : [game.opponent.name, myName];
    startDuel({ match: game.match, me: game.me, names, db: game.db });
    (document.querySelector('.topbar') ?? document.body).append(netStatusBar(game));
    rewardOnce(game);
  });
  return true;
}

/** Cộng thưởng ví máy này đúng một lần khi ván xong (có người thắng hoặc đầu hàng). Rớt kết nối thì không thưởng. */
function rewardOnce(game: NetGame): void {
  let done = false;
  const settle = (winner: 0 | 1 | 'draw', resignedBy?: 0 | 1) => {
    if (done) return;
    done = true;
    const r = reportMatchEnd({ matchId: game.matchId, me: game.me, winner, vs: 'friend', turns: game.match.viewOf(game.me).view.turn, resignedBy });
    const note = h(`<span class="net-reward"></span>`);
    note.textContent = settlementText(r);
    (document.querySelector('.net-status') ?? document.body).append(note);
  };
  game.match.subscribe(game.me, mv => { if (mv.view.winner !== null) settle(mv.view.winner); });
  game.onStatus(s => { if (s.phase === 'ended' && s.winner !== undefined) settle(s.winner, (1 - s.winner) as 0 | 1); });
}
