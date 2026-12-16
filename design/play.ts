// Bản chơi thử: đấu bot bằng engine thật. Bố cục và style mượn của màn Trận đấu (duel.css, chỉ import, không sửa).
// Dữ liệu lấy từ src/game (createMatch + bộ bài mẫu), vẽ lá bằng renderCard, chỉ dùng ảnh đã duyệt.
//
// Hiệu năng (design/PERF.md): khung bàn dựng một lần; phần tử lá được giữ lại theo "chữ ký" trạng thái (đổi mới tạo lại,
// vì renderCard còn phải đo chữ); mỗi khung chỉ thay ô có lá đổi; chọn lá / rê chuột chỉ đổi class, không vẽ lại.
import { mountNav, h, cardAction } from './shared';
import { mountCardDrag } from './drag';
import { HAND_SUMMON } from '../src/engine/summon';
import { bindAttribute, bindText, mountLanguage, originalText } from '../src/i18n/dom';
import { format, language, onLanguageChange, word } from '../src/i18n/locale';
import { eventText, phrase } from '../src/i18n/phrases';
import { measuredLength } from './tokens/runtime';
import './duel.css';
import './play.css';
import { renderCard, fitCards, fromCardDef, kindLabel, type CardView, type CardDefLike, type RenderOpts } from '../src/ui/card';
import { publishedImage } from '../src/cards/published-art';
import { describeCard } from '../src/cards/describe';
import type { CardDef } from '../src/cards/schema';
import { BOT_LEVELS, DEFAULT_BOT_LEVEL } from '../src/bot/levels';
import type { BotRequest, BotReply } from '../src/bot/worker';
import { CARD_DB, DECKS, type Match, type MatchView } from '../src/game';
import { reportMatchEnd, settlementText } from '../src/economy/match-hook';
import { mountNetIfAsked } from './net-lobby';
import { arrowCells } from '../src/engine/link';
import { effectAt, phaseAfter, REPLAY_CANCEL, REPLAY_DIRECT } from '../src/engine';
import type { Action, CardInst, GameEvent, Phase, PlayerId } from '../src/engine';
import type { HiddenCard, PlayerView } from '../src/engine/view';
import {
  setFxConfig, playSummonFx, playActivateFx, playAttackFx, playDamageFx, playTurnFx, playPhaseFx, playDuelStartFx,
  playResultFx, clearChainFx, playDestroyFx, playBanishFx, playDetachFx, playDrawFx, type SummonKind,
} from '../src/ui/fx';

mountNav();
setFxConfig({ shakeTarget: false, stage: document.getElementById('stage'), speed: 1.4, quality: 'auto' });

// Ghế của máy này; chơi qua mạng thì khách ngồi ghế 1 (startDuel đặt lại).
let ME: PlayerId = 0;
let OPP: PlayerId = 1;
let NAMES: [string, string] = ['Bạn', 'Bot'];
let DB: Record<string, CardDef> = CARD_DB;
/** Chế độ đấu bot (có chọn bộ, cộng thưởng ví, đầu hàng); null khi chơi qua mạng. */
let botGame: { seed: number } | null = null;
const BOT_DELAY = 600;
const $ = (id: string) => document.getElementById(id)!;
const PHASE_VI: Record<Phase, string> = { draw: 'Rút bài', standby: 'Chờ', main1: 'Chính 1', battle: 'Chiến đấu', main2: 'Chính 2', end: 'Kết thúc' };

// ---------- dữ liệu lá ----------
const views = new Map<string, CardView>();
const nameOf = (id: string) => DB[id]?.name;
function cardView(def: CardDef): CardView {
  let cv = views.get(def.id);
  if (!cv) {
    cv = fromCardDef(def as unknown as CardDefLike, describeCard(def, nameOf));
    cv.image = publishedImage(def.id, import.meta.env.BASE_URL);
    views.set(def.id, cv);
  }
  return cv;
}
const BACK = cardView(Object.values(CARD_DB)[0]!); // mặt sau: renderCard chỉ cần một lá bất kỳ

// ---------- trạng thái trang ----------
interface Frame { mv: MatchView; events: GameEvent[]; stats: Record<number, { atk: number; def: number }> }
type Duel = Pick<Match, 'dispose' | 'subscribe'> & { submit(p: PlayerId, a: Action): void };
let duelNumber = 0;
let match: Duel | null = null;
let shown: Frame | null = null; // khung đang vẽ (có thể trễ hơn state thật trong lúc diễn fx)
const queue: Frame[] = [];
let draining = false;
let skipPhasePrompts = false;
let autoEndTurn: number | null = null; // đang tự bấm "pha kế" tới hết lượt này
let autoTimer = 0;
let selected: number | null = null;
let resultShown = false;
let deckMe = DECKS[0]!.id;
let deckBot = DECKS[2]!.id;

const v = () => shown!.mv.view;
const isCard = (c: CardInst | HiddenCard | undefined): c is CardInst => !!c && !('hidden' in c);
const inst = (uid: number) => { const c = v().cards[uid]; return isCard(c) ? c : null; };
const defOf = (uid: number) => { const c = inst(uid); return c ? (c.tokenDef ?? DB[c.defId]) : null; };
const who = (p: PlayerId) => (p === ME ? 'Bạn' : NAMES[p]);
const displayName = (p: number) => p === ME ? word('Bạn') : botGame ? phrase(NAMES[OPP]) : NAMES[OPP];
const viText = (s: string) => s.replace(/[Nn]gười chơi ([12])/g, (m, n: string) => (Number(n) - 1 === ME ? (m[0] === 'N' ? 'Bạn' : 'bạn') : NAMES[(Number(n) - 1) as PlayerId]));
const esc = (s: string) => s.replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]!);
const myActions = (): Action[] => (shown && !queue.length ? shown.mv.actions : []);

/** Promise chạy tối đa ms; hết giờ thì bỏ qua, không để lại timer treo. */
function withTimeout(p: Promise<unknown>, ms: number): Promise<unknown> {
  let t = 0;
  return Promise.race([p.catch((e) => console.error('fx lỗi:', e)), new Promise((r) => (t = window.setTimeout(r, ms)))]).finally(() => clearTimeout(t));
}

// ---------- phần tử lá: giữ lại theo chữ ký ----------
const cache = new Map<string, HTMLElement>();
let used = new Set<string>();
type Slot = 'board' | 'hand' | 'chain' | 'pile' | 'dlg';

/** Lá uid ở chỗ `slot`. Trạng thái nhìn thấy không đổi thì trả lại đúng phần tử cũ (khỏi tạo lại + đo chữ). */
function cardEl(uid: number, size: RenderOpts['size'], slot: Slot = 'board', extra: RenderOpts = {}): HTMLElement {
  const c = inst(uid);
  const d = defOf(uid);
  const onField = !!c && (c.zone === 'mmz' || c.zone === 'emz');
  const st = shown!.stats[uid];
  const playable = !!c && c.controller === ME && (slot === 'board' || slot === 'hand') && actionsFor(uid).length > 0;
  const atk = onField && c!.faceUp ? st?.atk : undefined;
  const df = onField && c!.faceUp ? st?.def : undefined;
  // "dùng được" và "đang chọn" không nằm trong chữ ký: chúng đổi liên tục (đổi lượt, đang diễn fx) mà chỉ cần đổi class
  const key = [slot, uid, size, d?.id ?? '-', c?.faceUp, onField ? c!.position : '', atk, df, c?.overlay.length, c?.counters,
    d ? cardView(d).image : '', extra.position ?? ''].join('|');
  if (slot !== 'dlg') used.add(key);
  let el = slot === 'dlg' ? undefined : cache.get(key);
  if (!el) {
    el = !c || !d
      ? renderCard(BACK, { size, faceDown: true, ...extra })
      : renderCard(cardView(d), {
          size, faceDown: !c.faceUp, position: onField ? c.position : undefined, atk, def: df,
          materials: c.overlay.length || undefined, counters: c.counters || undefined, ...extra,
        });
    el.dataset.uid = String(uid);
    if (slot === 'board' || slot === 'hand') {
      const action = cardAction(d && c ? d.name : 'Lá úp');
      if (d && c && !c.faceUp) bindAttribute(action, 'aria-label', () => format('{0} (úp)', d.name));
      el.append(action);
    }
    if (slot !== 'dlg') cache.set(key, el);
  }
  el.classList.toggle('is-playable', playable);
  el.classList.toggle('is-selected', selected === uid && slot !== 'dlg');
  return el;
}

/** Bỏ phần tử không còn dùng ở lần vẽ vừa rồi. */
function sweep(): void {
  for (const k of cache.keys()) if (!used.has(k)) cache.delete(k);
  used = new Set();
}

/** Đặt el vào ô (thay lá cũ nếu khác); null = ô trống. */
function place(zone: HTMLElement, el: HTMLElement | null): void {
  const cur = zone.querySelector<HTMLElement>(':scope > .mc');
  if (cur === el) return;
  cur?.remove();
  if (el) zone.prepend(el);
}

function renderLinkZones(): void {
  const zones = [...$('board').querySelectorAll<HTMLElement>('[data-cell]')];
  const linked = new Set<string>();
  for (const z of zones) {
    const uid = Number(z.querySelector<HTMLElement>('.mc')?.dataset.uid);
    const card = inst(uid);
    const arrows = defOf(uid)?.linkArrows;
    if (!card?.faceUp || !arrows) continue;
    const [row, col] = z.dataset.cell!.split(':').map(Number);
    for (const cell of arrowCells({ row, col }, card.controller, arrows)) linked.add(`${cell.row}:${cell.col}`);
  }
  for (const z of zones) z.classList.toggle('is-linked', linked.has(z.dataset.cell!));
}

// ---------- khung bàn: dựng một lần mỗi trận ----------
const zones = new Map<string, HTMLElement>();
const PILE_LABEL = { gy: 'Mộ', banished: 'Loại bỏ', deck: 'Bộ', extra: 'Extra' } as const;
type PileKind = keyof typeof PILE_LABEL;

function buildBoard(): void {
  zones.clear();
  cache.clear();
  const board = $('board');
  const mk = (key: string | null, cls: string, label = '') => {
    const z = h(`<div class="z ${cls}"><span class="z-label">${label}</span></div>`);
    if (key) zones.set(key, z);
    return z;
  };
  const pileZone = (p: PlayerId, kind: PileKind) => {
    const z = mk(`${p}:${kind}`, `z--pile z--${kind}`, PILE_LABEL[kind]);
    z.dataset.pile = `${p}:${kind}`;
    z.append(h(`<span class="z-count">0</span>`), cardAction(PILE_LABEL[kind]));
    return z;
  };
  const sideRows = (p: PlayerId) => {
    const idx = [0, 1, 2, 3, 4];
    const blank = () => mk(null, 'z--none');
    const monCols = [blank(), mk(`${p}:field`, 'z--field', 'Sân'), ...idx.map((i) => mk(`${p}:mmz:${i}`, 'z--m')), pileZone(p, 'gy'), pileZone(p, 'banished')];
    const stCols = [blank(), pileZone(p, 'extra'), ...idx.map((i) => mk(`${p}:stz:${i}`, 'z--st')), pileZone(p, 'deck'), blank()];
    if (p === OPP) monCols.reverse(), stCols.reverse();
    const tag = p === ME ? 'me' : 'opp';
    const mon = h(`<div class="row row--${tag}"></div>`);
    const st = h(`<div class="row row--${tag}"></div>`);
    mon.append(...monCols);
    st.append(...stCols);
    return p === ME ? [mon, st] : [st, mon];
  };
  const mid = h(`<div class="row row--mid"></div>`);
  for (let col = 0; col < 9; col++) mid.append(col === 3 || col === 5 ? mk(`emz:${(col === 3) === (ME === 0) ? 0 : 1}`, 'z--emz', 'EX') : mk(null, 'z--none'));
  board.replaceChildren(...sideRows(OPP), mid, ...sideRows(ME));
  for (const c of ['tl', 'tr', 'bl', 'br']) board.append(h(`<i class="orn orn--${c}"></i>`));
  $('hand-me').replaceChildren();
  $('hand-opp').replaceChildren();
  handSlots.clear();
  buildPlates();
  logLen = 0;
  $('log-list').replaceChildren();
  for (const p of [0, 1] as const) for (let i = 0; i < 5; i++) {
    zones.get(`${p}:mmz:${i}`)!.dataset.cell = `${p === 0 ? 2 : 0}:${p === 0 ? i : 4 - i}`;
  }
  zones.get('emz:0')!.dataset.cell = '1:1';
  zones.get('emz:1')!.dataset.cell = '1:3';
  fitBoard();
}

/** Thu sân cho vừa màn: chỉ đọc layout ở đây (lúc dựng khung và khi đổi cỡ), không đọc giữa các lần ghi. */
function fitBoard(): void {
  const board = $('board');
  board.style.setProperty('--fit', '1');
  board.style.setProperty('--fit', String(Math.min(1, ($('stage').clientWidth - 16) / board.offsetWidth)));
}
let resizeRaf = 0;
addEventListener('resize', () => {
  resizeRaf ||= requestAnimationFrame(() => { resizeRaf = 0; if (shown) { fitBoard(); closeMenu(); } fitCards(); });
});

function renderBoard(): void {
  const vw = v();
  for (const p of [0, 1] as PlayerId[]) {
    const pl = vw.players[p];
    for (let i = 0; i < 5; i++) {
      const m = pl.mmz[i] ?? null;
      place(zones.get(`${p}:mmz:${i}`)!, m === null ? null : cardEl(m, 'sm'));
      const s = pl.stz[i] ?? null;
      place(zones.get(`${p}:stz:${i}`)!, s === null ? null : cardEl(s, 'sm'));
    }
    place(zones.get(`${p}:field`)!, pl.field === null ? null : cardEl(pl.field, 'sm'));
    for (const kind of ['gy', 'banished', 'deck', 'extra'] as PileKind[]) renderPile(p, kind);
  }
  for (const i of [0, 1]) {
    const u = vw.emz[i];
    const z = zones.get(`emz:${i}`)!;
    place(z, u === null ? null : cardEl(u, 'sm'));
    z.classList.toggle('is-opp', u !== null && inst(u)?.controller === OPP);
    z.classList.toggle('is-me', u !== null && inst(u)?.controller !== OPP);
  }
  renderLinkZones();
}

function renderPile(p: PlayerId, kind: PileKind): void {
  const list = v().players[p][kind];
  const z = zones.get(`${p}:${kind}`)!;
  const count = z.querySelector('.z-count')!;
  if (count.textContent !== String(list.length)) count.textContent = String(list.length);
  bindAttribute(z.querySelector('button')!, 'aria-label', () =>
    format('{0} của {1}: {2} lá', word(PILE_LABEL[kind]), language() === 'vi' && p === ME ? 'bạn' : displayName(p), list.length));
  const top = kind === 'gy' || kind === 'banished' ? list[list.length - 1] : undefined;
  const glow = p === ME && kind === 'extra' && myActions().some((a) => a.type === 'extraSummon');
  let el: HTMLElement | null = null;
  if (list.length) {
    if (top !== undefined && inst(top)) el = cardEl(top, 'sm', 'pile');
    else {
      const key = `back|${p}|${kind}`;
      used.add(key);
      el = cache.get(key) ?? renderCard(BACK, { size: 'sm', faceDown: true });
      cache.set(key, el);
    }
    el.dataset.pile = `${p}:${kind}`;
    delete el.dataset.uid;
    el.classList.toggle('is-playable', glow); // có quái Extra triệu hồi được: sáng viền chồng Extra
  }
  place(z, el);
}

const handSlots = new Map<number, HTMLElement>();
function renderHands(): void {
  const hand = v().players[ME].hand;
  const n = hand.length;
  const box = $('hand-me');
  const slots = hand.map((uid, i) => {
    let slot = handSlots.get(uid);
    if (!slot) handSlots.set(uid, (slot = h(`<div class="hand-slot"></div>`)));
    const off = i - (n - 1) / 2;
    const style = `--r:${off * 3.5}deg;--y:${measuredLength(Math.abs(off) * 7)};--hand-order:${i + 1}`;
    if (slot.getAttribute('style') !== style) slot.setAttribute('style', style);
    place(slot, cardEl(uid, 'md', 'hand'));
    slot.classList.toggle('is-up', selected === uid);
    return slot;
  });
  for (const u of handSlots.keys()) if (!hand.includes(u)) handSlots.delete(u);
  if (slots.length !== box.children.length || slots.some((s, i) => box.children[i] !== s)) box.replaceChildren(...slots);
  // tay đối thủ: chỉ cần số lá úp
  const opp = $('hand-opp');
  const want = v().players[OPP].hand.length;
  opp.tabIndex = want ? 0 : -1;
  bindAttribute(opp, 'aria-label', () => format('Tay đối thủ, {0} lá úp', want));
  while (opp.children.length > want) opp.lastElementChild!.remove();
  while (opp.children.length < want) opp.append(renderCard(BACK, { size: 'sm', faceDown: true }));
}

const plate: Partial<Record<'me' | 'opp', { name: HTMLElement; lp: HTMLElement; bar: HTMLElement; meta: HTMLElement }>> = {};
function buildPlates(): void {
  for (const p of [OPP, ME]) {
    const k = p === ME ? 'me' : 'opp';
    const root = $(`p-${k}`);
    root.innerHTML = `
      <span class="avatar">${p === ME ? ':)' : botGame ? '🤖' : ':|'}</span>
      <div class="plate-body">
        <div class="plate-name"></div>
        <div class="plate-lp"><small>LP</small><span class="lp-val"></span></div>
        <div class="lp-bar"><i></i></div>
        <div class="plate-meta"></div>
      </div>`;
    plate[k] = { name: root.querySelector('.plate-name')!, lp: root.querySelector('.lp-val')!, bar: root.querySelector('.lp-bar i')!, meta: root.querySelector('.plate-meta')! };
  }
}
const setText = (el: HTMLElement, s: string) => { if (el.textContent !== s) el.textContent = s; };
function renderPlates(): void {
  for (const p of [OPP, ME]) {
    const pl = v().players[p];
    const r = plate[p === ME ? 'me' : 'opp']!;
    const deck = botGame ? ` · ${DECKS.find((d) => d.id === (p === ME ? deckMe : deckBot))!.name}` : '';
    const name = `${who(p)}${deck}`;
    if (r.name.dataset.v !== `${name}|${p === v().turnPlayer}`) {
      r.name.dataset.v = `${name}|${p === v().turnPlayer}`;
      bindText(r.name, () => displayName(p) + deck);
      if (p === v().turnPlayer) r.name.append(h('<i class="turn-dot" title="Đang tới lượt"></i>'));
    }
    setText(r.lp, String(pl.lp));
    r.bar.style.width = `${Math.max(0, Math.min(100, (pl.lp / 8000) * 100))}%`;
    setText(r.meta, `Tay ${pl.hand.length} · Bộ ${pl.deck.length} · Mộ ${pl.gy.length}`);
  }
}

function renderPhase(): void {
  const vw = v();
  const acts = myActions();
  const next = acts.some((a) => a.type === 'nextPhase');
  const waitingMe = vw.prompt?.player === ME && acts.length > 0;
  bindText($('phase-turn'), () => format('Lượt {0}', vw.turn) + ' · ' + displayName(vw.turnPlayer));
  setText($('phase-name'), PHASE_VI[vw.phase]);
  const nextPhase = phaseLabel();
  setText($('phase-sec'), next ? (vw.phase === 'end' ? '→ hết lượt' : `→ ${nextPhase}`) : waitingMe ? 'Bấm: chọn' : vw.winner !== null ? '' : 'chờ…');
  const btn = $('phase-btn') as HTMLButtonElement;
  btn.classList.toggle('is-opp', vw.turnPlayer === OPP);
  btn.classList.toggle('is-disabled', !next && !waitingMe);
  btn.disabled = !next && !waitingMe;
  btn.setAttribute('aria-disabled', String(btn.disabled));
  btn.title = waitingMe ? 'Mở lựa chọn đang chờ' : next ? 'Sang ' + nextPhase : 'Đang chờ đối thủ';
  const end = $('end-btn') as HTMLButtonElement;
  end.hidden = !next || vw.phase === 'end';
  const busy = !acts.length && vw.winner === null;
  bindText($('status'), () => busy ? (vw.prompt?.player === OPP || vw.turnPlayer === OPP
    ? format('{0} đang nghĩ…', displayName(OPP)) : '') : waitingMe ? word('Đang chờ bạn chọn') : '');
  $('pendulum-btn').hidden = !myActions().some(a => a.type === 'pendulumSummon');
  $('link-btn').hidden = !myActions().some(a => a.type === 'extraSummon' && a.method === 'link');
}

let chainEls: HTMLElement[] = [];
function renderChain(): void {
  const ch = [...v().chain].reverse();
  const els = ch.map((l) => cardEl(l.uid, 'sm', 'chain'));
  if (els.length === chainEls.length && els.every((e, i) => e === chainEls[i])) return; // chain không đổi
  chainEls = els;
  const box = $('chain');
  box.hidden = ch.length === 0;
  if (!ch.length) return void clearChainFx();
  box.replaceChildren(
    h(`<header>Chain ${ch.length}<small>giải quyết từ trái sang</small></header>`),
    ...ch.map((l, k) => {
      const li = h(`<div class="chain-link is-${l.controller === ME ? 'me' : 'opp'}"><span class="cl-num">${ch.length - k}</span><span class="cl-who">${esc(who(l.controller))}</span></div>`);
      bindText(li.querySelector('.cl-who')!, () => displayName(l.controller));
      li.prepend(els[k]!);
      return li;
    }),
  );
}

let logLen = 0;
const QUIET = /^(Pha |Lượt \d+|Bắt đầu ván)/; // dòng chuyển pha: mờ trong nhật ký, không bật thông báo
function renderLog(): void {
  const log = v().log;
  if (log.length < logLen) { logLen = 0; $('log-list').replaceChildren(); }
  if (log.length === logLen) return;
  const list = $('log-list');
  const frag = document.createDocumentFragment();
  for (let i = logLen; i < log.length; i++) {
    const line = log[i];
    if (line === 'Pha Rút bài.' && log[i - 1] === line) continue;
    const li = document.createElement('li');
    const t = viText(line);
    bindText(li, () => language() === 'vi' ? t : eventText(line, displayName));
    if (QUIET.test(t)) li.className = 'is-dim';
    frag.append(li);
  }
  list.append(frag);
  while (list.children.length > 300) list.firstElementChild!.remove();
  if (!$('log').hidden) list.scrollTop = list.scrollHeight;
  const last = [...log.slice(logLen)].reverse().find((line) => !QUIET.test(viText(line)));
  if (last) toast(() => language() === 'vi' ? viText(last) : eventText(last, displayName));
  logLen = log.length;
}

// ?perf: ghi thời gian vẽ / từng fx vào window.__perf để đo (design/PERF.md)
const PERF = new URLSearchParams(location.search).has('perf');
const perf: Record<string, number[]> = {};
(window as unknown as { __perf: typeof perf }).__perf = perf;
function timeIt<T>(name: string, fn: () => T): T {
  if (!PERF) return fn();
  const t0 = performance.now();
  const r = fn();
  (perf[name] ??= []).push(performance.now() - t0); // phần đồng bộ (cái gây long task)
  return r;
}

let nextPaint: Promise<void> | undefined;
function scheduleRender(): Promise<void> {
  return nextPaint ??= new Promise(resolve => requestAnimationFrame(() => {
    nextPaint = undefined;
    if (shown) timeIt('render', () => {
      renderBoard();
      renderHands();
      renderChain();
      sweep();
      renderPlates();
      renderPhase();
      renderLog();
      if (inspectedUid !== undefined) showDetail(inspectedUid);
    });
    resolve();
  }));
}

// ---------- nhận khung từ bộ điều khiển, diễn fx theo thứ tự ----------
function onUpdate(mv: MatchView, events: GameEvent[]): void {
  cancelDrag();
  // Giao diện có thể đang mở bộ phụ lúc khung mới của đối thủ tới.
  // Không để nút cũ tiếp tục thao tác trên trạng thái khác.
  closeMenu();
  ($('choice') as HTMLDialogElement).close();
  ($('prompt-pile') as HTMLDialogElement).close();
  queue.push({ mv, events, stats: mv.stats ?? {} });
  void drain();
}

async function drain(): Promise<void> {
  if (draining) return;
  draining = true;
  const duel = duelNumber;
  try {
    while (queue.length) {
      const prev = shown;
      // phá huỷ / loại bỏ / tháo nguyên liệu: diễn trên DOM cũ (lá còn đó) rồi mới vẽ khung mới
      if (prev) await withTimeout(preFx(queue[0]!), 4000);
      if (duel !== duelNumber) return;
      shown = queue.shift()!;
      closeMenu();
      $('stage').inert = true; // khoá sân trong lúc diễn fx; drain xong mới mở
      await scheduleRender();
      if (duel !== duelNumber) return;
      await withTimeout(playFx(prev, shown), 6000);
      if (duel !== duelNumber) return;
    }
  } finally {
    if (duel === duelNumber) {
      draining = false;
      $('stage').inert = false;
    }
  }
  afterSettled();
}

const at = (uid: number) => document.querySelector<HTMLElement>(`.stage .mc[data-uid="${uid}"]`);
const SUMMON_KIND: Partial<Record<GameEvent['type'], SummonKind>> = {
  normalSummoned: 'normal', specialSummoned: 'special', fusionSummoned: 'fusion', ritualSummoned: 'ritual', synchroSummoned: 'synchro', xyzSummoned: 'xyz', pendulumSummoned: 'pendulum', linkSummoned: 'link',
};

async function preFx(cur: Frame): Promise<void> {
  const gone = new Set<number>();
  for (const e of cur.events) {
    if (e.card === undefined) continue;
    if (e.type === 'detached' && e.host !== undefined) { const el = at(e.host); if (el) await timeIt('fx:detach', () => playDetachFx(el)); continue; }
    if ((e.type !== 'destroyed' && e.type !== 'banished') || gone.has(e.card)) continue;
    const el = document.querySelector<HTMLElement>(`.board .z .mc[data-uid="${e.card}"]`); // chỉ lá trên sân
    if (!el) continue;
    gone.add(e.card);
    await timeIt('fx:destroy', () => (e.type === 'banished' ? playBanishFx(el) : playDestroyFx(el)));
    cache.forEach((x, k) => x === el && cache.delete(k)); // fx để lá ở opacity 0: đừng dùng lại phần tử này
  }
}

async function playFx(prev: Frame | null, cur: Frame): Promise<void> {
  const pv: PlayerView | undefined = prev?.mv.view;
  const vw = cur.mv.view;
  if (pv && pv.turn !== vw.turn) await timeIt('fx:turn', () => playTurnFx(vw.turnPlayer === ME ? 'me' : 'opp', { turn: vw.turn }));
  else if (pv && pv.phase !== vw.phase && vw.phase !== 'draw' && vw.phase !== 'standby') await timeIt('fx:phase', () => playPhaseFx(PHASE_VI[vw.phase]));
  const kinds = new Map<number, SummonKind>();
  for (const e of cur.events) {
    const k = e.card !== undefined ? SUMMON_KIND[e.type] : undefined;
    if (k && (!kinds.has(e.card!) || k !== 'special')) kinds.set(e.card!, k);
  }
  for (const [uid, k] of kinds) {
    const el = at(uid);
    const d = defOf(uid);
    if (!el) continue;
    const kind = k === 'normal' && (d?.level ?? 0) >= 5 ? 'tribute' : k;
    await timeIt('fx:summon', () => playSummonFx(kind, el, inst(uid)?.faceUp && d ? { card: cardView(d) } : { cutIn: false }));
  }
  const drawn: [number[], number] = [[], 0]; // lá mình rút (uid), số lá đối thủ rút
  for (const e of cur.events) if (e.type === 'drew' && pv) e.player === ME ? e.card !== undefined && drawn[0].push(e.card) : drawn[1]++;
  const deck = (p: PlayerId) => zones.get(`${p}:deck`) ?? null;
  const mine = drawn[0].map(at).filter((x): x is HTMLElement => !!x);
  if (mine.length && deck(ME)) await timeIt('fx:draw', () => playDrawFx(deck(ME)!, mine));
  const oppEls = [...$('hand-opp').children].slice(-drawn[1]) as HTMLElement[];
  if (drawn[1] && oppEls.length && deck(OPP)) await timeIt('fx:draw', () => playDrawFx(deck(OPP)!, oppEls, { faceDown: true }));
  for (const e of cur.events) {
    if (e.type === 'activated' && e.card !== undefined) {
      const el = at(e.card);
      const d = defOf(e.card);
      if (el) await timeIt('fx:activate', () => playActivateFx(el, { type: d?.kind === 'trap' ? (d.subtype === 'counter' ? 'counter' : 'trap') : d?.kind === 'spell' ? (d.subtype === 'quickplay' ? 'quickplay' : 'spell') : 'monster' }));
    }
    if (e.type === 'attackDeclared' && e.card !== undefined) {
      const el = at(e.card);
      const tgt = vw.attack?.target ?? null;
      if (el) await timeIt('fx:attack', () => playAttackFx(el, tgt !== null ? at(tgt) : $(`p-${e.player === ME ? 'opp' : 'me'}`), { direct: tgt === null }));
    }
    if ((e.type === 'battleDamage' || e.type === 'effectDamage') && e.amount && pv) {
      const pl = $(`p-${e.player === ME ? 'me' : 'opp'}`);
      await timeIt('fx:damage', () => playDamageFx(pl, -e.amount!, { valueEl: pl.querySelector<HTMLElement>('.lp-val') ?? undefined, from: pv.players[e.player].lp, to: vw.players[e.player].lp }));
    }
  }
}

/** Sau khi diễn xong: tự trả lời những gì không cần hỏi, mở prompt, hết ván thì hiện kết quả. */
function afterSettled(): void {
  if (!shown || queue.length) return;
  const vw = v();
  if (vw.winner !== null) return void showResult(vw.winner);
  const acts = myActions();
  if (!acts.length) return;
  const pr = vw.prompt;
  // chỉ còn "bỏ qua" (không có lá nào phản hồi được) hoặc xếp thứ tự trigger: tự trả lời
  if (pr?.kind === 'priority') {
    const phaseWindow = (pr.context as { nextPhase?: boolean } | undefined)?.nextPhase;
    if (acts.length === 1 || (skipPhasePrompts && phaseWindow && !vw.chain.length)) return send({ type: 'pass' });
    if (!phaseWindow) skipPhasePrompts = false;
  }
  if (pr?.kind === 'triggerOrder') return send(acts[0]!);
  if (pr?.player === ME) return openPrompt();
  if (autoEndTurn === vw.turn) {
    const next = endTurnAction(acts);
    clearTimeout(autoTimer);
    if (next) return void (autoTimer = window.setTimeout(() => { if (shown && autoEndTurn === v().turn && myActions().includes(next)) send(next); }, 120));
  }
  autoEndTurn = null;
}

function send(a: Action): void {
  if (!match) return;
  try {
    match.submit(ME, a);
  } catch (e) {
    toast((e as Error).message);
    console.warn('action bị từ chối:', a, e);
  }
}

const endTurnAction = (acts: Action[]) => acts.find(a => a.type === 'nextPhase' && a.to === 'end') ?? acts.find(a => a.type === 'nextPhase');

function phaseLabel(to?: 'end'): string {
  const next = phaseAfter(v(), to);
  return next === 'battle' && v().phase === 'battle' ? 'bước cuối pha Chiến đấu' : `pha ${PHASE_VI[next]}`;
}

// ---------- menu hành động của lá ----------
type Item = [label: string, run: () => void];
const counterName = (name: string) => name === 'donate' ? 'Donate' : name === 'khoang' ? 'Khoáng' : name;
const sameSet = (a: number[], b: number[]) => a.length === b.length && a.every((x) => b.includes(x));

function actionsFor(uid: number, acts = myActions(), dropped = false): Item[] {
  if (!acts.length || (v().prompt && v().prompt!.kind !== 'priority')) return [];
  const items: Item[] = [];
  const sums = acts.filter((a): a is Extract<Action, { type: 'normalSummon' | 'set' }> => (a.type === 'normalSummon' || a.type === 'set') && a.uid === uid);
  for (const type of ['normalSummon', 'set'] as const) {
    const list = sums.filter((a) => a.type === type);
    for (const n of new Set(list.map(a => a.tributes.length))) {
      const opts = list.filter(a => a.tributes.length === n);
      const def = defOf(uid);
      const alt = type === 'normalSummon' && !n && !def?.noTributeWhen ? def : null;
      const tokens = alt?.normalSummonCountersInsteadOfTribute;
      const cost = n ? ` (tế ${n})` : alt?.normalSummonLpInsteadOfTribute ? ` (−${alt.normalSummonLpInsteadOfTribute} LP)`
        : tokens ? ` (−${tokens.count} ${counterName(tokens.name)})` : '';
      const label = (type === 'normalSummon' ? 'Triệu hồi' : 'Úp') + cost;
      items.push([label, () => n ? chooseTributes(uid, opts) : send(opts[0]!)]);
    }
  }
  const effs = acts.filter((a): a is Extract<Action, { type: 'activate' }> => a.type === 'activate' && a.uid === uid);
  for (const a of effs) {
    const cost = defOf(uid)?.handSummon?.counterCost;
    const label = a.effectIndex === HAND_SUMMON ? 'Triệu hồi đặc biệt' + (cost ? ` (−${cost.count} ${counterName(cost.name)})` : '')
      : effs.length > 1 && a.effectIndex >= 0 ? `Kích hoạt (hiệu ứng ${a.effectIndex + 1})` : 'Kích hoạt';
    items.push([label, () => send(a)]);
  }
  for (const a of acts) {
    if (a.type === 'placePendulum' && a.uid === uid)
      items.push([`Đặt Scale ${defOf(uid)?.pendulumScale} bên ${a.index === 0 ? 'trái' : 'phải'}`, () => send(a)]);
    if (a.type === 'setSpellTrap' && a.uid === uid) items.push(['Úp', () => send(a)]);
    if (a.type === 'flipSummon' && a.uid === uid) items.push(['Lật lên', () => send(a)]);
    if (a.type === 'changePosition' && a.uid === uid) items.push([`Đổi sang thế ${inst(uid)?.position === 'atk' ? 'thủ' : 'công'}`, () => send(a)]);
    if (a.type === 'extraSummon' && a.uid === uid) items.push([`Triệu hồi ${({ synchro: 'Synchro', xyz: 'Xyz', xyzAlt: 'Xyz', link: 'Link' } as Record<string, string>)[a.method] ?? ''}`, () => send(a)]);
  }
  const atks = acts.filter((a): a is Extract<Action, { type: 'attack' }> => a.type === 'attack' && a.attacker === uid);
  if (atks.length === 1 && atks[0]!.target === null) items.push(['Tấn công trực tiếp', () => send(atks[0]!)]);
  else if (dropped && atks.length === 1) items.push(['Tấn công', () => send(atks[0]!)]);
  else if (atks.length) items.push(['Tấn công', () => chooseAttack(uid, atks)]);
  return items;
}

function openMenu(uid: number, anchor: HTMLElement, options?: Action[]): void {
  const menu = $('menu');
  const frame = shown;
  const items = actionsFor(uid, options, !!options);
  if (!items.length) return void (menu.hidden = true);
  menu.replaceChildren(...items.map(([label, run]) => {
    const b = h<HTMLButtonElement>(`<button></button>`);
    bindText(b, () => phrase(label));
    b.onclick = () => {
      if (!b.isConnected || !inputReady() || frame !== shown) return;
      closeMenu();
      run();
    };
    return b;
  }));
  if (options?.some(a => a.type === 'attack')) anchor.classList.add('drop-confirm');
  menu.hidden = false;
  const stage = $('stage').getBoundingClientRect();
  const r = anchor.getBoundingClientRect();
  const gap = 8;
  const width = menu.offsetWidth, height = menu.offsetHeight;
  const right = r.right - stage.left + gap, left = r.left - stage.left - width - gap;
  const beside = right + width <= stage.width - gap || left >= gap;
  const x = beside ? (right + width <= stage.width - gap ? right : left) : r.left - stage.left + (r.width - width) / 2;
  let y = beside ? r.top - stage.top + (r.height - height) / 2 : r.top - stage.top - height - gap;
  if (matchMedia('(max-width: 760px) and (orientation: portrait)').matches && anchor.closest('#hand-me')) {
    const phaseTop = document.querySelector<HTMLElement>('.phase-dial')!.getBoundingClientRect().top;
    y = Math.min(phaseTop, r.top) - stage.top - height - gap;
  }
  menu.style.left = Math.round(Math.max(gap, Math.min(x, stage.width - width - gap))) + 'px';
  menu.style.top = Math.round(Math.max(gap, Math.min(y, stage.height - height - gap))) + 'px';
  menu.querySelector('button')?.focus({ preventScroll: true });
}

/** Đánh dấu lá đang chọn bằng class, không vẽ lại bàn. */
function setSelected(uid: number | null): void {
  selected = uid;
  for (const el of document.querySelectorAll<HTMLElement>('.stage .mc.is-selected')) el.classList.remove('is-selected');
  for (const el of document.querySelectorAll<HTMLElement>('.hand-slot.is-up')) el.classList.remove('is-up');
  if (uid === null) return;
  for (const el of document.querySelectorAll<HTMLElement>(`.stage .mc[data-uid="${uid}"]`)) el.classList.add('is-selected');
  handSlots.get(uid)?.classList.add('is-up');
}
function closeMenu(): void {
  $('menu').hidden = true;
  $('stage').querySelector('.drop-confirm')?.classList.remove('drop-confirm');
  if (selected !== null) setSelected(null);
}

// Máy luật tự xếp quái thường và Phép/Bẫy vào hàng. Chỉ đặt Pendulum
// và đòn đánh có địa chỉ đích cụ thể. Mỗi vùng chỉ giữ các lệnh có trong
// khung đang xem, kể cả khi đang dùng ghế khách hoặc đối thủ đang úp bài.
const cancelDrag = mountCardDrag($('stage'), (uid, el) => {
  if (!inputReady()) return;
  const frame = shown, duel = match, card = inst(uid), def = defOf(uid);
  if (!frame || !duel || !card || !def || card.controller !== ME) return;
  const hand = card.zone === 'hand';
  const targets = new Map<HTMLElement, Action[]>();
  const include = (target: HTMLElement | undefined, act: Action) => {
    if (!target) return;
    const group = targets.get(target) ?? [];
    group.push(act);
    targets.set(target, group);
  };
  const center = $('board').querySelector<HTMLElement>('.row--mid > .z:nth-child(5)')!;
  const pl = frame.mv.view.players[ME];
  const legal = myActions();
  // Máy luật xếp ô. Kể cả khi hết chỗ, thả lên hàng quái chỉ chọn hàng,
  // tuyệt đối không dùng ô thả để chọn sẵn hoặc loại bớt phương án trả giá.
  const replaceable = new Set<number>();
  if (!pl.mmz.includes(null)) for (const a of legal) {
    if ((a.type === 'normalSummon' || a.type === 'set') && a.uid === uid)
      for (const t of a.tributes) replaceable.add(t);
  }
  const row = (kind: 'mmz' | 'stz', act: Action) => pl[kind].forEach((occupant, i) => {
    if (occupant === null || (kind === 'mmz' && replaceable.has(occupant)))
      include(zones.get(`${ME}:${kind}:${i}`), act);
  });
  for (const act of legal) {
    if (act.type === 'attack' && act.attacker === uid) {
      const target = act.target === null ? $('p-opp') :
        $('board').querySelector<HTMLElement>(`.mc[data-uid="${act.target}"]`)?.closest<HTMLElement>('.z');
      include(target ?? undefined, act);
      continue;
    }
    if (!('uid' in act) || act.uid !== uid) continue;
    if (hand && (act.type === 'normalSummon' || act.type === 'set' ||
        (act.type === 'activate' && act.effectIndex === HAND_SUMMON))) row('mmz', act);
    else if (hand && act.type === 'placePendulum') include(zones.get(`${ME}:stz:${act.index}`), act);
    else if (hand && def.kind !== 'monster' && (act.type === 'setSpellTrap' || act.type === 'activate')) {
      if (def.subtype === 'field') include(zones.get(`${ME}:field`), act);
      else row('stz', act);
    } else if (act.type === 'activate' || act.type === 'flipSummon' || act.type === 'changePosition' || act.type === 'normalSummon') {
      include(center, act);
    }
  }
  return {
    targets,
    valid: () => frame === shown && match === duel && inputReady() && el.isConnected,
    start() {
      closeMenu();
      showDetail(uid);
      const attacking = [...targets.values()].some(group => group.some(a => a.type === 'attack'));
      $('drop-tip').textContent = attacking ? 'Thả lên mục tiêu rồi xác nhận.' :
        hand ? 'Thả vào vùng sáng để chọn cách chơi. Ô thường được xếp tự động.' : 'Thả vào giữa sân để chọn hành động.';
    },
    drop(target, actions) {
      setSelected(uid);
      openMenu(uid, target, actions);
    },
  };
});

function inputReady(): boolean {
  return !!match && !!shown && !draining && !queue.length && !resultShown && !$('stage').inert &&
    v().winner === null && !document.querySelector('dialog[open]');
}

document.addEventListener('click', (e) => {
  const t = e.target as HTMLElement;
  if (!inputReady() || t.closest('#menu, dialog, .phase-dial, .topbar, .log, .setup, .topnav, .md-original')) return;
  if (t.closest('#hand-opp')) { closeMenu(); showDetail(-1); return; }
  const pileEl = t.closest<HTMLElement>('[data-pile]');
  if (pileEl) return openPile(pileEl.dataset.pile!);
  const el = t.closest<HTMLElement>('.mc[data-uid]');
  if (!el) return closeMenu();
  const uid = Number(el.dataset.uid);
  showDetail(uid);
  setSelected(uid);
  openMenu(uid, el);
}, true);

// ---------- hộp thoại chọn ----------
interface Opt { value: number; uid?: number; label?: string }
interface Ask { title: string; desc: string; translatedDesc?: () => string; opts: Opt[]; min: number; max: number; onOk: (choice: number[]) => void; quietPhase?: boolean; compatible?: (ids: number[]) => boolean; cancel?: string; onCancel?: () => void; okLabel?: string }

function ask(q: Ask): void {
  const dlg = $('choice') as HTMLDialogElement;
  const frame = shown;
  let chosen: number[] = [];
  $('ch-title').textContent = q.title;
  if (q.translatedDesc) bindText($('ch-desc'), q.translatedDesc);
  else $('ch-desc').textContent = q.desc;
  delete $('ch-detail').dataset.uid;
  $('ch-detail').replaceChildren();
  const ok = h<HTMLButtonElement>(`<button class="pbtn pbtn--ok"></button>`);
  ok.textContent = q.okLabel ?? 'Xác nhận';
  const sync = () => {
    ok.disabled = chosen.length < q.min || chosen.length > q.max || q.compatible?.(chosen) === false;
    for (const el of $('ch-picks').children) {
      const active = chosen.includes(Number((el as HTMLElement).dataset.value));
      el.classList.toggle('is-selected', active);
      el.setAttribute('aria-pressed', String(active));
      (el as HTMLButtonElement).disabled = q.max > 1 && !active && (chosen.length >= q.max ||
        q.compatible?.([...chosen, Number((el as HTMLElement).dataset.value)]) === false);
    }
  };
  $('ch-picks').scrollLeft = 0;
  $('ch-picks').replaceChildren(
    ...q.opts.map((o) => {
      let el: HTMLElement;
      if (o.uid !== undefined) {
        el = h(`<button type="button" class="pick-wrap"></button>`);
        const choiceDef = DB[v().choiceCards?.[o.uid] ?? ''];
        el.append(choiceDef ? renderCard(cardView(choiceDef), { size: 'sm' })
          : cardEl(o.uid, 'sm', 'dlg', { position: 'atk', ...(inst(o.uid)?.controller === ME && { faceDown: false }) }));
        const name = (choiceDef ?? defOf(o.uid))?.name;
        el.firstElementChild?.removeAttribute('role');
        el.firstElementChild?.removeAttribute('tabindex');
        el.append(h('<small></small>'));
        const caption = () => (name ?? word('Lá úp')) + (o.label ? ' · ' + phrase(o.label) : '');
        bindText(el.lastElementChild!, caption);
        bindAttribute(el, 'aria-label', caption);
        const uid = o.uid;
        el.onmouseenter = el.onfocus = () => dialogDetail(uid);
      } else {
        el = h(`<button class="pick-text"></button>`);
        el.textContent = o.label ?? String(o.value);
      }
      el.dataset.value = String(o.value);
      el.onclick = (ev) => {
        ev.stopPropagation();
        if (o.uid !== undefined) dialogDetail(o.uid);
        if (q.max === 1) chosen = [o.value];
        else chosen = chosen.includes(o.value) ? chosen.filter((x) => x !== o.value) : [...chosen, o.value];
        sync();
        if (q.max === 1 && q.min === 1 && o.uid === undefined) ok.click(); // chọn chữ: một chạm là xong
      };
      return el;
    }),
  );
  const actions: HTMLElement[] = [];
  if (q.cancel) {
    const c = h<HTMLButtonElement>(`<button class="pbtn pbtn--ghost"></button>`);
    c.textContent = q.cancel;
    c.onclick = () => { if (!c.isConnected || shown !== frame || draining || queue.length) return; dlg.close(); q.onCancel?.(); };
    actions.push(c);
  }
  if (q.quietPhase) {
    const quiet = h<HTMLButtonElement>('<button class="pbtn pbtn--ghost">Không hỏi tới khi có việc</button>');
    quiet.onclick = () => { if (!quiet.isConnected || shown !== frame || draining || queue.length) return; skipPhasePrompts = true; dlg.close(); q.onCancel?.(); };
    actions.push(quiet);
  }
  // nút của hộp thoại cũ (đã bị thay) không được đóng hộp thoại mới
  ok.onclick = () => { if (ok.disabled || !ok.isConnected || shown !== frame || draining || queue.length) return; dlg.close(); q.onOk(chosen); };
  actions.push(ok);
  $('ch-actions').replaceChildren(...actions);
  sync();
  if (!dlg.open) dlg.showModal();
  dlg.querySelector<HTMLButtonElement>('button:not(:disabled)')?.focus({ preventScroll: true });
  fitCards(dlg); // lá trong dialog chỉ đo được kích thước sau khi dialog hiện
  const first = q.opts.find((o) => o.uid !== undefined);
  if (first) dialogDetail(first.uid!);
}
($('choice') as HTMLDialogElement).addEventListener('cancel', (e) => e.preventDefault()); // Esc không đóng prompt bắt buộc

/** Chữ hiệu ứng của lá đang rê trong hộp thoại (bảng chi tiết bên trái bị phủ khi hộp thoại mở). */
function dialogDetail(uid: number, box = $('ch-detail')): void {
  const choiceDef = DB[v().choiceCards?.[uid] ?? ''];
  const d = choiceDef ?? defOf(uid);
  if (box.dataset.uid === String(uid)) return;
  box.dataset.uid = String(uid);
  if (!d || !choiceDef && !inst(uid)?.faceUp && inst(uid)?.controller !== ME) return void box.replaceChildren();
  const cv = cardView(d);
  box.replaceChildren(h(`<b></b>`), h(`<small></small>`), h(`<p></p>`));
  box.children[0]!.textContent = cv.name;
  box.children[1]!.textContent = detailMeta(cv, uid);
  box.children[2]!.textContent = detailText(cv);
  originalText(box, cv.text || cv.flavor, cv.pendulumText);
}

function chooseTributes(uid: number, opts: Extract<Action, { type: 'normalSummon' | 'set' }>[]): void {
  const n = opts[0]!.tributes.length;
  const pool = [...new Set(opts.flatMap((a) => a.tributes))];
  ask({
    title: `Chọn ${n} quái để tế`, desc: `Tế để ${opts[0]!.type === 'set' ? 'úp' : 'triệu hồi'} "${defOf(uid)?.name}".`,
    opts: pool.map((u) => ({ value: u, uid: u })), min: n, max: n, cancel: 'Huỷ',
    compatible: c => opts.some(o => c.every(u => o.tributes.includes(u))),
    onOk: (c) => { const a = opts.find((o) => sameSet(o.tributes, c)); if (a) send(a); },
  });
}

function chooseAttack(uid: number, atks: Extract<Action, { type: 'attack' }>[]): void {
  ask({
    title: `Tấn công bằng "${defOf(uid)?.name}"`, desc: '',
    translatedDesc: () => format('Chọn quái của {0} làm mục tiêu.', displayName(OPP)),
    opts: atks.map((a) => (a.target === null ? { value: 0, label: 'Tấn công trực tiếp' } : { value: a.target, uid: a.target })),
    min: 1, max: 1, cancel: 'Huỷ',
    onOk: ([t]) => { const a = atks.find((x) => (x.target ?? 0) === t); if (a) send(a); },
  });
}

const PROMPT_TITLE: Record<string, string> = {
  target: 'Chọn mục tiêu', cost: 'Chọn lá trả giá', mode: 'Chọn hiệu ứng', discard: 'Bỏ bớt bài', attackTarget: 'Chọn mục tiêu tấn công',
  replay: 'Mục tiêu thay đổi: tấn công lại?', tributes: 'Chọn quái để tế', fusionMonster: 'Chọn quái Fusion', ritualMonster: 'Chọn quái Nghi lễ',
  pendulumMonster: 'Chọn quái triệu hồi Pendulum', materials: 'Chọn nguyên liệu', zone: 'Chọn ô', optionalTrigger: 'Dùng hiệu ứng?',
};

/** Mở hộp thoại cho prompt engine đang hỏi người chơi. */
function openPrompt(): void {
  const pr = v().prompt!;
  const acts = myActions();
  const top = v().chain[v().chain.length - 1];
  const src = top ? defOf(top.uid) : null;
  const respond = (choice: number[]) => send({ type: 'respond', promptId: pr.id, choice });
  if (pr.kind === 'priority') {
    const effs = acts.filter((a): a is Extract<Action, { type: 'activate' }> => a.type === 'activate');
    const ctx = pr.context as { nextPhase?: boolean; to?: 'end' } | undefined;
    const phaseWindow = !top && !!ctx?.nextPhase;
    const what = () => top ? format('{0} vừa kích hoạt "{1}".', displayName(top.controller), src?.name ?? '') : word('Bạn có thể phản hồi việc vừa xảy ra.');
    return ask({
      title: phaseWindow ? `Kích hoạt trước khi sang ${phaseLabel(ctx?.to)}?` : top ? 'Xâu chuỗi?' : 'Dùng hiệu ứng?',
      desc: '',
      translatedDesc: () => (phaseWindow ? '' : what() + ' ') + word('Chọn lá để kích hoạt, hoặc bỏ qua.'),
      quietPhase: phaseWindow,
      opts: effs.map((a, i) => ({ value: i, uid: a.uid, label: effs.filter((b) => b.uid === a.uid).length > 1 ? `Hiệu ứng ${a.effectIndex + 1}` : undefined })),
      min: 1, max: 1, cancel: 'Bỏ qua', okLabel: 'Kích hoạt',
      onCancel: () => send({ type: 'pass' }), onOk: ([i]) => send(effs[i!]!),
    });
  }
  if (pr.kind === 'optionalTrigger') {
    const t = v().pendingTriggers[pr.options[0]!];
    return ask({
      title: 'Dùng hiệu ứng?', desc: `Hiệu ứng của "${t ? defOf(t.uid)?.name : ''}" có thể kích hoạt.`,
      opts: t ? [{ value: pr.options[0]!, uid: t.uid }] : [], min: 0, max: 1, cancel: 'Không', okLabel: 'Dùng',
      onCancel: () => respond([]), onOk: () => respond([pr.options[0]!]),
    });
  }
  if (pr.kind === 'pendulumMonster') return ask({
    title: PROMPT_TITLE.pendulumMonster!, desc: pr.min ? 'Chọn một quái, rồi chọn ô cho nó.' : 'Chọn thêm quái hoặc triệu hồi cả nhóm.',
    opts: pr.options.map(uid => ({ value: uid, uid })), min: 1, max: 1, onOk: respond,
    ...(pr.min === 0 && { cancel: `Triệu hồi nhóm (${v().pendingPendulum!.picks.length})`, onCancel: () => respond([]) }),
  });
  const sets = (pr.context as { sets?: number[][] } | undefined)?.sets;
  if (pr.kind === 'materials' && sets) {
    return ask({
      title: 'Chọn tổ hợp nguyên liệu', desc: 'Mỗi dòng là một tổ hợp hợp lệ.',
      opts: sets.map((set, i) => ({ value: i, label: set.map((u) => defOf(u)?.name ?? '?').join(' + ') })),
      min: 1, max: 1, onOk: ([i]) => respond(sets[i!]!),
    });
  }
  const opts: Opt[] = pr.options.map((o) => {
    if (pr.kind === 'mode') return { value: o, label: (src && top ? effectAt(src, top.effectIndex)?.modes?.[o]?.label : undefined) ?? `Lựa chọn ${o + 1}` };
    if (pr.kind === 'zone') return { value: o, label: o < 5 ? `Ô quái ${o + 1}${v().pendingExtra?.method === 'link' ? ' · mũi tên Link' : ''}` : `Ô Extra ${(o === 5) === (ME === 0) ? 'trái' : 'phải'}` };
    if (pr.kind === 'replay' && o === REPLAY_DIRECT) return { value: o, label: 'Tấn công trực tiếp' };
    if (pr.kind === 'replay' && o === REPLAY_CANCEL) return { value: o, label: 'Huỷ tấn công' };
    return { value: o, uid: o };
  });
  const range = pr.min === pr.max ? `${pr.min}` : `${pr.min}–${pr.max}`;
  ask({
    title: PROMPT_TITLE[pr.kind] ?? 'Chọn', desc: `${src && (pr.kind === 'target' || pr.kind === 'cost' || pr.kind === 'mode') ? `"${src.name}": ` : ''}chọn ${range}.`,
    opts, min: pr.min, max: pr.max, onOk: respond,
  });
}

// ---------- bảng chi tiết lá (cố định bên trái) ----------
let detailKey = '';
let inspectedUid: number | undefined;

function detailMeta(cv: CardView, uid: number): string {
  const parts = [kindLabel(cv)];
  if (cv.kind === 'monster') {
    const stats = shown!.stats[uid];
    parts.push('ATK ' + (stats?.atk ?? cv.atk ?? 0));
    if (cv.monsterType !== 'link') parts.push('DEF ' + (stats?.def ?? cv.def ?? 0));
    if (cv.pendulum) parts.push('Scale ' + cv.pendulumScale);
  }
  return parts.join(' · ');
}

function detailText(cv: CardView): string {
  const text = [cv.pendulumText, cv.text || cv.flavor].filter(Boolean).join('\n\n');
  return text || (cv.monsterType === 'normal' ? 'Quái thường, không có hiệu ứng.' : 'Chưa có mô tả hiệu ứng.');
}

function showDetail(uid: number): void {
  const c = inst(uid);
  const d = defOf(uid);
  const visible = c && d && (c.faceUp || c.controller === ME);
  inspectedUid = uid;
  const cv = visible ? cardView(d) : null;
  const st = shown!.stats[uid];
  const key = cv ? [cv.id, st?.atk, st?.def, cv.image].join('|') : 'hidden';
  if (key === detailKey) return;
  detailKey = key;
  const det = $('detail');
  const info = h('<div class="detail-info"><h4></h4><div class="detail-meta"></div><p class="detail-text"></p></div>');
  bindText(info.querySelector('h4')!, () => cv?.name ?? word('Lá úp'));
  info.querySelector('.detail-meta')!.textContent = cv ? detailMeta(cv, uid) : '';
  info.querySelector('.detail-text')!.textContent = cv ? detailText(cv) : 'Thông tin lá bài đang ẩn.';
  if (cv) originalText(info, cv.text || cv.flavor, cv.pendulumText);
  det.replaceChildren(renderCard(cv ?? BACK, { size: 'lg', inspect: true, faceDown: !cv, atk: st?.atk, def: st?.def }), info);
  det.hidden = false;
}
function resetDetail(): void {
  detailKey = '';
  inspectedUid = undefined;
  $('detail').replaceChildren(h('<p class="detail-hint">Bấm lá để mở menu, hoặc kéo vào vùng sáng rồi xác nhận.</p>'));
}

for (const event of ['mouseover', 'focusin']) {
  document.addEventListener(event, e => {
    if (!shown || $('stage').classList.contains('is-dragging')) return;
    const target = e.target as HTMLElement;
    if (target.closest('#hand-opp')) return showDetail(-1);
    const el = target.closest<HTMLElement>('.stage .mc[data-uid]');
    if (el) showDetail(Number(el.dataset.uid));
  });
}

function openPile(key: string): void {
  const frame = shown;
  closeMenu();
  const [p, kind] = key.split(':') as [string, PileKind];
  const pid = Number(p) as PlayerId;
  const names = { gy: 'Mộ', banished: 'Vùng loại bỏ', deck: 'Bộ bài', extra: 'Extra Deck' };
  bindText($('pile-title'), () => format('{0} của {1}', word(names[kind]),
    language() === 'vi' && pid === ME ? 'bạn' : displayName(pid)));
  const list = v().players[pid][kind];
  const visible = list.filter((u) => inst(u));
  const detail = $('pile-detail');
  const actions = $('pile-actions');
  delete detail.dataset.uid;
  detail.replaceChildren();
  actions.replaceChildren();
  const inspect = (uid: number) => {
    if (detail.dataset.uid === String(uid)) return;
    dialogDetail(uid, detail);
    actions.replaceChildren(...(pid === ME ? actionsFor(uid) : []).map(([label, run]) => {
      const button = h<HTMLButtonElement>('<button class="pbtn"></button>');
      button.textContent = label;
      button.onclick = () => {
        if (!button.isConnected || shown !== frame || draining || queue.length) return;
        ($('prompt-pile') as HTMLDialogElement).close();
        run();
      };
      return button;
    }));
  };
  $('pile-grid').replaceChildren(
    ...(visible.length
      ? visible.map((u) => {
          const el = cardEl(u, 'md', 'dlg', pid === ME ? { faceDown: false } : {});
          el.classList.toggle('is-playable', pid === ME && actionsFor(u).length > 0);
          const action = cardAction(el.querySelector('.mc-name span')?.textContent ?? 'Xem lá úp');
          action.onfocus = () => inspect(u);
          el.append(action);
          el.onmouseenter = el.onclick = () => inspect(u);
          return el;
        })
      : [h(`<p>${list.length ? `${list.length} lá, không xem được.` : 'Trống.'}</p>`)]),
  );
  ($('prompt-pile') as HTMLDialogElement).showModal();
  $('prompt-pile').querySelector<HTMLButtonElement>('[data-close]')?.focus({ preventScroll: true });
  fitCards($('prompt-pile'));
  if (visible.length) inspect(visible[0]!);
}
for (const b of document.querySelectorAll<HTMLButtonElement>('[data-close]')) b.onclick = () => b.closest('dialog')!.close();

$('pendulum-btn').onclick = () => {
  const action = myActions().find(a => a.type === 'pendulumSummon');
  if (action) send(action);
};
$('link-btn').onclick = () => {
  const links = myActions().filter(a => a.type === 'extraSummon' && a.method === 'link');
  ask({ title: 'Triệu hồi Link', desc: 'Chọn quái trong Extra Deck.', min: 1, max: 1, cancel: 'Huỷ',
    opts: links.flatMap((a, i) => a.type === 'extraSummon' ? [{ value: i, uid: a.uid }] : []), onOk: ([i]) => send(links[i]!) });
};

// ---------- nút pha ----------
$('phase-btn').onclick = () => {
  if (!shown) return;
  // prompt đang chờ mà hộp thoại đã đóng: mở lại
  if (v().prompt?.player === ME && myActions().length && !($('choice') as HTMLDialogElement).open) return openPrompt();
  const next = myActions().find((a) => a.type === 'nextPhase');
  if (!next) return toast(v().turnPlayer === OPP ? `Đang là lượt của ${who(OPP)}.` : 'Đang chờ, chưa chuyển pha được.');
  send(next);
};
$('end-btn').onclick = () => {
  const next = endTurnAction(myActions());
  if (!next) return;
  autoEndTurn = v().turn;
  send(next);
};

let toastTimer = 0;
function toast(msg: string | (() => string)): void {
  const t = $('toast');
  if (typeof msg === 'string') t.textContent = msg;
  else bindText(t, msg);
  t.classList.remove('is-on');
  requestAnimationFrame(() => t.classList.add('is-on')); // bật lại animation mà không ép layout
  clearTimeout(toastTimer);
  toastTimer = window.setTimeout(() => t.classList.remove('is-on'), 2400);
}

$('log-btn').onclick = () => { const l = $('log'); l.hidden = !l.hidden; if (!l.hidden) $('log-list').scrollTop = 1e6; };
document.querySelector('[data-close-log]')!.addEventListener('click', () => ($('log').hidden = true));
$('resign-btn').onclick = () => {
  if (!match || !shown || v().winner !== null || resultShown) return;
  if (confirm(word('Đầu hàng ván này?'))) resign();
};
document.addEventListener('keydown', (e) => {
  if (e.key === 'Escape') { closeMenu(); $('log').hidden = true; return; }
  const t = e.target as HTMLElement;
  if ((e.key === 'Enter' || e.key === ' ') && t.matches('.mc[data-uid], [data-pile], #hand-opp')) { e.preventDefault(); t.click(); }
});

// ---------- kết quả ----------
function resign(): void {
  closeDuel();
  clearTimeout(autoTimer);
  void showResult(OPP, true);
}

async function showResult(winner: PlayerId | 'draw', resigned = false): Promise<void> {
  if (resultShown) return;
  resultShown = true;
  window.removeEventListener('beforeunload', protectDuel);
  ($('choice') as HTMLDialogElement).close();
  ($('prompt-pile') as HTMLDialogElement).close();
  $('resign-btn').hidden = true;
  $('end-btn').hidden = true;
  const res = winner === 'draw' ? 'draw' : winner === ME ? 'win' : 'lose';
  const el = await playResultFx(res);
  const box = h(`<div class="result-actions"><p></p><small></small><button class="btn btn--primary">Chơi lại</button><button class="btn">Đổi bộ bài</button></div>`);
  bindText(box.querySelector('p')!, () => resigned ? word('Bạn đã đầu hàng.') :
    res === 'win' ? format('Bạn thắng {0}!', displayName(OPP)) :
    res === 'lose' ? format('{0} thắng. Gỡ lại không?', displayName(OPP)) : word('Hoà.'));
  if (botGame) {
    // ví tự chặn cộng 2 lần cùng matchId, ván quá ngắn hay đầu hàng thì không tính
    const r = reportMatchEnd({ matchId: `bot-${botGame.seed}`, me: ME, winner, vs: 'bot', turns: shown ? v().turn : 0, resignedBy: resigned ? ME : undefined });
    box.querySelector('small')!.textContent = settlementText(r);
  }
  const [again, change] = box.querySelectorAll('button');
  again!.onclick = () => { el.remove(); if (botGame) start(); else location.href = location.pathname; };
  change!.onclick = () => { el.remove(); backToSetup(); };
  if (!botGame) (again!.textContent = 'Về màn chọn bộ'), change!.remove();
  el.append(box);
  again!.focus();
}

// ---------- chọn bộ & vào trận ----------
function renderSetup(): void {
  for (const [id, get, set] of [['pick-me', () => deckMe, (x: string) => (deckMe = x)], ['pick-bot', () => deckBot, (x: string) => (deckBot = x)]] as const) {
    const row = $(id);
    const heading = $(id + '-title');
    const strip = h('<div class="picker-nav"></div>');
    const move = (step: number) => {
      const button = h<HTMLButtonElement>('<button class="icon-btn" type="button"></button>');
      button.setAttribute('aria-controls', id);
      bindAttribute(button, 'aria-label', () => word(step < 0 ? 'Trước' : 'Tiếp theo') + ' · ' + word(id === 'pick-me' ? 'Bộ của bạn' : 'Bộ của bot'));
      button.textContent = step < 0 ? '‹' : '›';
      button.onclick = () => row.scrollBy({ left: step * (row.clientWidth - 16) });
      return button;
    };
    const prev = move(-1), next = move(1);
    const arrows = () => {
      prev.disabled = row.scrollLeft <= 1;
      next.disabled = row.scrollLeft + row.clientWidth >= row.scrollWidth - 1;
    };
    strip.append(prev, next);
    heading.after(strip);
    row.onscroll = arrows;
    new ResizeObserver(arrows).observe(row);
    row.replaceChildren(
      ...DECKS.map((d) => {
        const b = h<HTMLButtonElement>(`<button class="deck-opt${get() === d.id ? ' is-on' : ''}" aria-pressed="${get() === d.id}"></button>`);
        const face = CARD_DB[d.list.main.find((x) => CARD_DB[x]!.kind === 'monster')!]!;
        b.append(renderCard(cardView(face), { size: 'sm' }), h(`<b>${d.name}</b>`), h(`<small>${d.list.extra.length ? `Extra ${d.list.extra.length}` : 'Không Extra'}</small>`));
        b.onclick = () => {
          set(d.id);
          // Giữ chỗ đang xem trong dãy bộ và tiêu điểm bàn phím.
          for (const el of $(id).children) {
            el.classList.toggle('is-on', el === b);
            el.setAttribute('aria-pressed', String(el === b));
          }
        };
        return b;
      }),
    );
  }
}

/** Vào trận với một Match có sẵn (đấu bot, hoặc Match của src/net cho chơi qua mạng). Màn trận chỉ dùng subscribe/submit/viewOf,
 *  không gọi match.state(). names theo ghế [0, 1]; db: kho lá để vẽ (CARD_DB + lá tự tạo). */
export function startDuel(o: { match: Duel; me: PlayerId; names: [string, string]; db: Record<string, CardDef> }): void {
  closeDuel();
  shown = null;
  resultShown = false;
  autoEndTurn = null;
  skipPhasePrompts = false;
  clearTimeout(autoTimer);
  chainEls = [];
  $('chain').hidden = true;
  ME = o.me;
  OPP = (1 - o.me) as PlayerId;
  NAMES = o.names;
  if (DB !== o.db) views.clear();
  DB = o.db;
  $('setup').hidden = true;
  $('stage').tabIndex = -1;
  $('stage').focus({ preventScroll: true });
  $('resign-btn').hidden = !botGame;
  buildBoard();
  resetDetail();
  $('detail').hidden = false;
  match = o.match;
  window.addEventListener('beforeunload', protectDuel);
  void playDuelStartFx({ me: o.names[ME], opp: o.names[OPP] });
  match.subscribe(ME, onUpdate);
}

function start(): void {
  const seed = Date.now() % 2147483647;
  const bot = BOT_LEVELS.find(x => String(x.level) === botLevel.value) ?? BOT_LEVELS[DEFAULT_BOT_LEVEL - 1];
  const queryBudget = new URLSearchParams(location.search).get('botMs');
  const milliseconds = queryBudget?.trim() && Number.isFinite(Number(queryBudget))
    ? Math.min(2000, Math.max(0, Number(queryBudget))) : undefined;
  const worker = new Worker(new URL('../src/bot/worker.ts', import.meta.url), { type: 'module' });
  let waiting = false;
  const duel: Duel = {
    subscribe(_p, listener) {
      worker.onmessage = ({ data }: MessageEvent<BotReply>) => {
        waiting = false;
        if ('error' in data) {
          $('stage').inert = false;
          if (!shown) backToSetup();
          toast(data.error);
        } else listener(data.view, data.events);
      };
      return () => { worker.onmessage = null; };
    },
    submit(_p, action) {
      if (waiting) return;
      waiting = true;
      $('stage').inert = true;
      worker.postMessage({ type: 'action', action } satisfies BotRequest);
    },
    dispose() { worker.terminate(); },
  };
  botGame = { seed };
  startDuel({ match: duel, me: 0, names: ['Bạn', `Bot · ${bot.name}`], db: CARD_DB });
  worker.onerror = () => { backToSetup(); toast('Không thể chạy bot. Hãy mở lại trận.'); };
  worker.postMessage({ type: 'start', seed, delay: BOT_DELAY, level: bot.level, milliseconds,
    decks: [DECKS.find(d => d.id === deckMe)!.list, DECKS.find(d => d.id === deckBot)!.list],
  } satisfies BotRequest);
}

// Trình duyệt tự hỏi khi đóng hoặc điều hướng sang trang khác sau thao tác
// đầu tiên. Đổi ngôn ngữ trong ván và sau khi mất phòng không hiện xác nhận.
function protectDuel(e: BeforeUnloadEvent): void {
  if (!match || resultShown || shown?.mv.view.winner != null ||
      document.querySelector('.net-status:not([data-phase="playing"])')) return;
  e.preventDefault();
  e.returnValue = true;
}

function closeDuel(): void {
  window.removeEventListener('beforeunload', protectDuel);
  cancelDrag();
  duelNumber++;
  match?.dispose();
  match = null;
  queue.length = 0;
  draining = false;
  $('stage').inert = false;
}

function backToSetup(): void {
  closeDuel();
  shown = null;
  clearTimeout(autoTimer);
  ($('choice') as HTMLDialogElement).close();
  $('resign-btn').hidden = true;
  $('end-btn').hidden = true;
  $('detail').hidden = true;
  $('setup').hidden = false;
  $('stage').inert = true;
  $('start').focus({ preventScroll: true });
}

for (const id of ['choice', 'prompt-pile']) {
  const bar = document.createElement('div');
  bar.className = 'dialog-language';
  $(id).prepend(bar);
  mountLanguage(bar);
}
mountLanguage($('log').querySelector('header')!);
onLanguageChange(() => {
  cancelDrag();
  if (!shown || resultShown) return;
  fitBoard();
  const menu = $('menu');
  if (!menu.hidden) {
    const stage = $('stage');
    menu.style.left = Math.max(0, Math.min(menu.offsetLeft, stage.clientWidth - menu.offsetWidth - 8)) + 'px';
    menu.style.top = Math.max(0, Math.min(menu.offsetTop, stage.clientHeight - menu.offsetHeight - 8)) + 'px';
  }
});
$('start').onclick = start;
const botLevel = $('bot-level') as HTMLSelectElement;
botLevel.replaceChildren(...BOT_LEVELS.map(x => new Option(`${x.level} ${x.name}`, String(x.level))));
botLevel.value = String(DEFAULT_BOT_LEVEL);
renderSetup();
// ?room=XXXXXX hoặc ?net: khung Tạo/Vào phòng của src/net thay cho màn chọn bộ, kết nối xong gọi startDuel
mountNetIfAsked((o) => { botGame = null; startDuel(o); });
