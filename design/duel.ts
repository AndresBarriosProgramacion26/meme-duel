import { measuredLength } from './tokens/runtime';
// Mockup màn Trận đấu, bố cục tham khảo kiểu Master Duel (sân nghiêng, tay bài to ở dưới,
// chi tiết lá bên trái, nút pha tròn bên phải, LP ở hai góc). State giả, thao tác giả.
// Khi nối engine: thay `state` bằng góc nhìn đã lọc từ engine, `actionsFor()` lấy từ legalActions,
// và mở prompt theo `state.prompt` thay vì nút "Mockup".
import { mountNav, h, cardAction } from './shared';
import './duel.css';
import { renderCard, kindLabel, type CardView, type RenderOpts } from '../src/ui/card';
import { byId, CARDS } from './data/sample-cards';
import { attachImages } from './data/card-images';
import {
  setFxConfig, playSummonFx, playActivateFx, playChainFx, playChainResolveFx, clearChainFx,
  playAttackFx, playTurnFx, playPhaseFx, playDuelStartFx,
} from '../src/ui/fx';

mountNav();
setFxConfig({ shakeTarget: document.getElementById('stage') }); // rung cả sân, không rung thanh điều hướng

type Who = 'me' | 'opp';
interface Slot { id: string; faceDown?: boolean; position?: 'atk' | 'def'; atk?: number; materials?: number; counters?: number }
interface Side {
  name: string;
  lp: number;
  mmz: (Slot | null)[];
  st: (Slot | null)[];
  field: Slot | null;
  gy: string[];
  banished: string[];
  deck: number;
  extra: string[];
  hand: string[]; // đối thủ: chỉ dùng độ dài
}

function initialState() {
  return {
    turn: 5,
    phase: 2,
    turnOwner: 'me' as Who,
    emz: [
      { owner: 'opp' as Who, slot: { id: 'khong-ai-hoi' } as Slot },
      { owner: 'me' as Who, slot: { id: 'seen-9-gio' } as Slot },
    ] as ({ owner: Who; slot: Slot } | null)[],
    me: {
      name: 'Bạn',
      lp: 3200,
      mmz: [{ id: 'thi', atk: 3000 }, { id: 'mat-cuoi' }, null, { id: 'cheems', faceDown: true, position: 'def' }, { id: 'toang-roi', position: 'def' }],
      st: [{ id: 'quay-xe' }, { id: 'tat-thong-bao', faceDown: true }, { id: 'cuoi-trong-dau-kho', counters: 2 }, null, { id: 'uno-reverse' }],
      field: null,
      gy: ['vo-tri', 'tuyet-doi-dien-anh', 'chan-luon'],
      banished: ['hoi-gi-noi-nay'],
      deck: 27,
      extra: ['thi-max-cap', 'thi-cuoi', 'toang-toan-tap', 'quay-xe-180', 'gigachad', 'hoi-dong-kah'],
      hand: ['block', 'ai-hoi-trap', 'cot-song', 'le-cung-deadline', 'sau-bay'],
    } as Side,
    opp: {
      name: 'Thằng bạn',
      lp: 6100,
      mmz: [{ id: 'dong-nhu-kien', materials: 2, atk: 2800 }, { id: 'gigachad' }, null, { id: 'ai-hoi-q', faceDown: true, position: 'def' }, { id: 'chan-luon' }],
      st: [null, { id: 'doi-trang-thay-den', faceDown: true }, { id: 'ai-hoi-trap', faceDown: true }, null, null],
      field: { id: 'phong-chat-khoa' },
      gy: ['hoi-gi-noi-nay', 'block'],
      banished: [],
      deck: 30,
      extra: ['x', 'x', 'x', 'x', 'x', 'x', 'x', 'x'],
      hand: ['x', 'x', 'x', 'x'],
    } as Side,
    chain: [] as { id: string; who: Who }[],
    log: [
      'Lượt 5 bắt đầu. Bạn bốc 1 lá.',
      'Bạn triệu hồi thường "Mặt cười :)".',
      '"Thì?" +2000 ATK (bạn điều khiển lá :)).',
      'Đối thủ kích hoạt "Phòng chat bị khoá".',
    ],
  };
}
let state = initialState();
let selected: string | null = null; // loc của lá đang chọn
let targeting: { locs: string[]; pick: string | null; onOk: (loc: string) => void } | null = null;
let justPlaced: string | null = null; // loc vừa đặt lá, để chạy hiệu ứng xuất hiện 1 lần

const PHASES = ['Rút bài', 'Chờ', 'Chính 1', 'Chiến đấu', 'Chính 2', 'Kết thúc'];
const $ = (id: string) => document.getElementById(id)!;

// ---------- vẽ ----------
function card(loc: string, s: Slot, size: RenderOpts['size'], extra: RenderOpts = {}): HTMLElement {
  const el = renderCard(byId(s.id), {
    size,
    faceDown: s.faceDown,
    position: s.position,
    atk: s.atk,
    materials: s.materials,
    counters: s.counters,
    selected: selected === loc,
    targetable: targeting?.locs.includes(loc) && targeting.pick !== loc,
    ...extra,
  });
  if (targeting?.pick === loc) el.classList.add('is-selected');
  if (justPlaced === loc && loc.includes(':st:')) el.classList.add('is-new');
  // gợi ý lá dùng được ngay (kiểu viền xanh của Master Duel): chỉ lá của mình, đúng lượt, không đang chọn mục tiêu
  if (!targeting && loc.startsWith('me:') && state.turnOwner === 'me' && actionsFor(loc).length) el.classList.add('is-playable');
  el.dataset.loc = loc;
  el.append(cardAction(s.faceDown && loc.startsWith('opp') ? 'Lá úp của đối thủ' : `${byId(s.id).name}${s.faceDown ? ' (úp)' : ''}`));
  return el;
}

function zone(cls: string, label: string, loc?: string, s?: Slot | null): HTMLElement {
  const z = h(`<div class="z ${cls}"><span class="z-label">${label}</span></div>`);
  if (loc && s) z.append(card(loc, s, 'sm'));
  return z;
}

function pile(who: Who, kind: 'gy' | 'banished' | 'deck' | 'extra', label: string): HTMLElement {
  const side = state[who];
  const n = kind === 'deck' ? side.deck : side[kind].length;
  const z = zone(`z--pile z--${kind}`, label);
  z.dataset.pile = `${who}:${kind}`;
  z.append(cardAction(`${label} ${who === 'me' ? 'của bạn' : 'đối thủ'}: ${n} lá`));
  z.append(h(`<span class="z-count">${n}</span>`));
  if (n === 0) return z;
  const top = kind === 'gy' || kind === 'banished' ? side[kind][n - 1] : null;
  const el = top ? renderCard(byId(top), { size: 'sm' }) : renderCard(byId('thi'), { size: 'sm', faceDown: true });
  el.dataset.pile = z.dataset.pile;
  z.prepend(el);
  return z;
}

/** Hàng sân của 1 người. Đối thủ đảo trái/phải và trên/dưới như ngồi đối diện. */
function sideRows(who: Who): HTMLElement[] {
  const s = state[who];
  const idx = who === 'me' ? [0, 1, 2, 3, 4] : [4, 3, 2, 1, 0];
  const blank = () => h(`<div class="z z--none"></div>`);
  const mz = idx.map((i) => zone('z--m', '', `${who}:mmz:${i}`, s.mmz[i]));
  const sz = idx.map((i) => {
    const pend = i === 0 || i === 4 ? ' z--pend' : '';
    return zone(`z--st${pend}`, i === 0 || i === 4 ? 'P' : '', `${who}:st:${i}`, s.st[i]);
  });
  // 9 cột đối xứng để 5 ô quái hai bên thẳng hàng: [_] [Sân|Mộ] [5 ô] [Mộ|Sân] [Loại bỏ]
  const monCols = [blank(), zone('z--field', 'Sân', `${who}:field`, s.field), ...mz, pile(who, 'gy', 'Mộ'), pile(who, 'banished', 'Loại bỏ')];
  const stCols = [blank(), pile(who, 'extra', 'Extra'), ...sz, pile(who, 'deck', 'Bộ'), blank()];
  if (who === 'opp') monCols.reverse(), stCols.reverse();
  const mon = h(`<div class="row row--${who}"></div>`);
  const st = h(`<div class="row row--${who}"></div>`);
  mon.append(...monCols);
  st.append(...stCols);
  return who === 'me' ? [mon, st] : [st, mon];
}

function renderBoard(): void {
  const board = $('board');
  board.replaceChildren();
  const mid = h(`<div class="row row--mid"></div>`);
  for (let col = 0; col < 9; col++) {
    if (col === 3 || col === 5) {
      const i = col === 3 ? 0 : 1;
      const e = state.emz[i];
      const z = zone('z--emz', 'EX', e ? `${e.owner}:emz:${i}` : undefined, e?.slot);
      if (e) z.classList.add(`is-${e.owner}`);
      mid.append(z);
    } else mid.append(h(`<div class="z z--none"></div>`));
  }
  board.append(...sideRows('opp'), mid, ...sideRows('me'));
  for (const c of ['tl', 'tr', 'bl', 'br']) board.append(h(`<i class="orn orn--${c}"></i>`));
  fitBoard();
}

/** Màn hẹp hơn sân thì thu nhỏ cả sân cho vừa (shortcut: bố cục dọc cho điện thoại làm ở kế hoạch 9). */
function fitBoard(): void {
  const board = $('board');
  board.style.setProperty('--fit', String(Math.min(1, ($('stage').clientWidth - 16) / board.offsetWidth)));
}
addEventListener('resize', fitBoard);

function renderHands(): void {
  const me = $('hand-me');
  const n = state.me.hand.length;
  me.replaceChildren(
    ...state.me.hand.map((id, i) => {
      const off = i - (n - 1) / 2;
      const slot = h(`<div class="hand-slot" style="--r:${off * 3.5}deg;--y:${measuredLength(Math.abs(off) * 7)};--hand-order:${i + 1}"></div>`);
      slot.append(card(`me:hand:${i}`, { id }, 'md'));
      if (selected === `me:hand:${i}`) slot.classList.add('is-up');
      return slot;
    }),
  );
  const opp = $('hand-opp');
  opp.replaceChildren(...state.opp.hand.map(() => renderCard(byId('thi'), { size: 'sm', faceDown: true })));
}

function renderPlates(): void {
  for (const who of ['opp', 'me'] as Who[]) {
    const s = state[who];
    const pct = Math.max(0, Math.min(100, (s.lp / 8000) * 100));
    $(`p-${who}`).innerHTML = `
      <span class="avatar">${who === 'me' ? ':)' : ':|'}</span>
      <div class="plate-body">
        <div class="plate-name">${s.name}${who === state.turnOwner ? '<i class="turn-dot" title="Đang tới lượt"></i>' : ''}</div>
        <div class="plate-lp"><small>LP</small><span>${s.lp}</span></div>
        <div class="lp-bar"><i style="width:${pct}%"></i></div>
        <div class="plate-meta">Tay ${s.hand.length} · Bộ ${s.deck} · Mộ ${s.gy.length}</div>
      </div>`;
  }
}

function renderPhase(): void {
  $('phase-turn').textContent = `Lượt ${state.turn} · ${state.turnOwner === 'me' ? 'Bạn' : 'Đối thủ'}`;
  $('phase-name').textContent = PHASES[state.phase]!;
  $('phase-btn').classList.toggle('is-opp', state.turnOwner === 'opp');
}

function renderChain(): void {
  const c = $('chain');
  c.hidden = state.chain.length === 0;
  c.replaceChildren(
    h(`<header>Chain ${state.chain.length}<small>giải quyết từ trái sang</small></header>`),
    ...[...state.chain].reverse().map((l, k) => {
      const n = state.chain.length - k;
      const li = h(`<div class="chain-link is-${l.who}"><span class="cl-num">${n}</span><span class="cl-who">${l.who === 'me' ? 'Bạn' : 'Đối thủ'}</span></div>`);
      li.prepend(renderCard(byId(l.id), { size: 'sm' }));
      return li;
    }),
  );
}

function renderLog(): void {
  $('log-list').innerHTML = state.log.map((l) => `<li>${l}</li>`).join('');
  $('log-list').scrollTop = 1e6;
}

// ---------- hàng đợi hoạt ảnh ----------
// Thao tác đổi state → vẽ state mới → diễn fx theo thứ tự. Trong lúc diễn: sân khoá (inert) và
// render() được hoãn tới khi xong, để fx không chạy trên phần tử đã bị thay.
const fxQueue: (() => Promise<unknown>)[] = [];
const fx = (job: () => Promise<unknown>) => fxQueue.push(job);
const at = (loc: string) => document.querySelector<HTMLElement>(`.mc[data-loc="${loc}"]`);
let fxBusy = false;
let renderPending = false;
let running: Promise<void> = Promise.resolve();

/** Chạy các fx đang chờ; trả Promise xong khi mọi fx đã đưa vào (kể cả lượt trước) diễn xong. */
function flushFx(): Promise<void> {
  if (!fxQueue.length) return running;
  const jobs = fxQueue.splice(0);
  running = running.then(async () => {
    fxBusy = true;
    $('stage').inert = true;
    try {
      // chốt an toàn: một fx lỗi/treo không được khoá sân mãi (tab nền làm fx chậm lại chứ không treo)
      for (const job of jobs)
        await Promise.race([job().catch((e) => console.error('fx lỗi:', e)), new Promise((r) => setTimeout(r, 8000))]);
    } finally {
      fxBusy = false;
      $('stage').inert = false;
      if (renderPending) render();
    }
  });
  return running;
}

function render(): void {
  if (fxBusy) return void (renderPending = true);
  renderPending = false;
  renderBoard();
  renderHands();
  renderPlates();
  renderPhase();
  renderChain();
  renderLog();
  justPlaced = null;
  void flushFx();
}

// ---------- chi tiết lá (bên trái) ----------
let hideTimer = 0;
function showDetail(c: CardView | null, s?: Slot): void {
  clearTimeout(hideTimer);
  const d = $('detail');
  if (!c) {
    // trễ một nhịp để rê qua khe giữa hai lá không làm bảng nháy
    hideTimer = window.setTimeout(() => (d.hidden = true), 160);
    return;
  }
  d.hidden = false;
  if (d.dataset.id === c.id && d.dataset.atk === String(s?.atk)) return;
  d.dataset.id = c.id;
  d.dataset.atk = String(s?.atk);
  const stats =
    c.kind !== 'monster' ? '' : c.monsterType === 'link' ? `ATK ${s?.atk ?? c.atk} · LINK-${c.linkRating}` : `ATK ${s?.atk ?? c.atk} · DEF ${c.def}`;
  const info = h(`<div class="detail-info">
      <h4></h4>
      <div class="detail-meta">${kindLabel(c)}${stats ? ` · <b>${stats}</b>` : ''}</div>
      ${c.pendulumText ? `<p class="detail-pend"><b>Pendulum · Scale ${c.pendulumScale}:</b> <span></span></p>` : ''}
      <p class="detail-text"></p>
    </div>`);
  info.querySelector('h4')!.textContent = c.name;
  info.querySelector('.detail-text')!.textContent = c.text ?? c.flavor ?? '';
  if (c.pendulumText) info.querySelector('.detail-pend span')!.textContent = c.pendulumText;
  d.replaceChildren(renderCard(c, { size: 'lg', inspect: true, atk: s?.atk, materials: s?.materials }), info);
}

function slotAt(loc: string): Slot | null {
  const [who, area, i] = loc.split(':') as [Who, string, string?];
  if (area === 'hand') return { id: state[who].hand[Number(i)]! };
  if (area === 'mmz' || area === 'st') return state[who][area][Number(i)] ?? null;
  if (area === 'emz') return state.emz[Number(i)]?.slot ?? null;
  if (area === 'field') return state[who].field;
  return null;
}

function detailFor(loc: string): void {
  const s = slotAt(loc);
  // lá úp của đối thủ: không lộ thông tin
  if (!s || (s.faceDown && loc.startsWith('opp'))) return showDetail(null);
  showDetail(byId(s.id), s);
}

document.addEventListener('mouseover', (e) => {
  const el = (e.target as HTMLElement).closest<HTMLElement>('.mc[data-loc]');
  if (el) detailFor(el.dataset.loc!);
  else if (!selected) showDetail(null);
});

// ---------- menu hành động (nổi phía trên lá) ----------
type Item = [label: string, run: () => void];

function actionsFor(loc: string): Item[] {
  const s = slotAt(loc)!;
  const c = byId(s.id);
  const [who, area] = loc.split(':');
  if (who === 'opp') return [];
  // lượt đối thủ: chỉ còn kích hoạt được Bẫy/Phép Nhanh đang úp
  if (state.turnOwner === 'opp' && !(area === 'st' && s.faceDown)) return [];
  if (area === 'hand') {
    if (c.kind === 'monster') {
      // quái Nghi lễ chỉ ra sân bằng phép Nghi lễ; 5–6 sao tế 1, từ 7 sao tế 2 (khi nối engine: lấy từ legalActions)
      if (c.monsterType === 'ritual') return c.pendulum ? [['Đặt Scale', () => log(`Bạn đặt "${c.name}" vào ô Pendulum.`)]] : [];
      const lv = c.level ?? 0;
      const tribute = lv >= 7 ? ' (tế 2)' : lv >= 5 ? ' (tế 1)' : '';
      const items: Item[] = [
        [`Triệu hồi${tribute}`, () => summon(loc, false)],
        [`Úp${tribute}`, () => summon(loc, true)],
      ];
      if (c.pendulum) items.push(['Đặt Scale', () => log(`Bạn đặt "${c.name}" vào ô Pendulum.`)]);
      return items;
    }
    const items: Item[] = [['Úp', () => setST(loc)]];
    if (c.kind === 'spell') items.unshift(['Kích hoạt', () => activate(loc)]);
    return items;
  }
  if (area === 'mmz' || area === 'emz') {
    if (s.faceDown) return [['Lật lên', () => { s.faceDown = false; s.position = 'atk'; log(`Bạn lật "${c.name}".`); }]];
    return [
      ['Tấn công', () => attack(loc)],
      ['Đổi thế', () => { s.position = s.position === 'def' ? 'atk' : 'def'; log(`"${c.name}" đổi sang thế ${s.position === 'def' ? 'thủ' : 'công'}.`); }],
      ['Hiệu ứng', () => log(`Bạn kích hoạt hiệu ứng của "${c.name}".`)],
    ];
  }
  if (area === 'st' && s.faceDown) return [['Kích hoạt', () => { s.faceDown = false; addChain(s.id, 'me', loc); }]];
  return [];
}

function openMenu(loc: string, anchor: HTMLElement): void {
  const menu = $('menu');
  const items = actionsFor(loc);
  menu.replaceChildren();
  for (const [label, run] of items) {
    const b = h<HTMLButtonElement>(`<button>${label}</button>`);
    b.onclick = () => { closeMenu(); run(); render(); };
    menu.append(b);
  }
  if (!items.length) return;
  menu.hidden = false;
  const r = anchor.getBoundingClientRect();
  const m = menu.getBoundingClientRect();
  menu.style.left = `${measuredLength(Math.max(8, Math.min(r.left + r.width / 2 - m.width / 2, innerWidth - m.width - 8)))}`;
  menu.style.top = `${measuredLength(Math.max(46, r.top - m.height - 10))}`;
  menu.querySelector('button')?.focus({ preventScroll: true });
}
function closeMenu(): void {
  $('menu').hidden = true;
  selected = null;
}

document.addEventListener('click', (e) => {
  const t = e.target as HTMLElement;
  if (t.closest('#menu, dialog, .phase-dial, .topbar, .log')) return;
  $('phase-menu').hidden = true;
  const pileEl = t.closest<HTMLElement>('[data-pile]');
  if (pileEl && !targeting) return openPile(pileEl.dataset.pile!);
  const el = t.closest<HTMLElement>('.mc[data-loc]');
  if (targeting) {
    if (el && targeting.locs.includes(el.dataset.loc!)) pick(el.dataset.loc!);
    else if (el) toast('Chọn một trong các lá đang sáng viền xanh.');
    return;
  }
  if (!el) {
    closeMenu();
    showDetail(null);
    return render();
  }
  selected = el.dataset.loc!;
  detailFor(selected);
  render();
  const again = document.querySelector<HTMLElement>(`.mc[data-loc="${selected}"]`) ?? el;
  openMenu(selected, again);
});

// ---------- thao tác giả ----------
function log(s: string): void {
  state.log.push(s);
  toast(s);
}

let toastTimer = 0;
/** Thông báo ngắn sau mỗi thao tác, để người chơi biết việc vừa xảy ra mà không phải mở nhật ký. */
function toast(msg: string): void {
  const t = $('toast');
  t.textContent = msg;
  t.classList.remove('is-on');
  void t.offsetWidth;
  t.classList.add('is-on');
  clearTimeout(toastTimer);
  toastTimer = window.setTimeout(() => t.classList.remove('is-on'), 2400);
}

function takeFromHand(loc: string): string {
  return state.me.hand.splice(Number(loc.split(':')[2]), 1)[0]!;
}

function summon(loc: string, set: boolean): void {
  const free = state.me.mmz.indexOf(null);
  if (free < 0) return log('Hết ô quái.');
  const id = takeFromHand(loc);
  state.me.mmz[free] = set ? { id, faceDown: true, position: 'def' } : { id };
  const at_ = `me:mmz:${free}`;
  justPlaced = at_;
  const lv = byId(id).level ?? 0;
  fx(async () => {
    const el = at(at_);
    if (el) await playSummonFx(lv >= 5 ? 'tribute' : 'normal', el, set ? { cutIn: false } : { card: byId(id) });
  });
  log(set ? 'Bạn úp 1 quái.' : `Bạn triệu hồi thường "${byId(id).name}".`);
}

/** Phép từ tay: đặt ngửa vào ô Phép/Bẫy trống rồi kích hoạt (như luật thật). Trả loc mới. */
function placeSpell(loc: string): string | null {
  const free = [1, 2, 3, 0, 4].find((i) => !state.me.st[i]);
  if (free === undefined) return log('Hết ô Phép/Bẫy.'), null;
  state.me.st[free] = { id: takeFromHand(loc) };
  return `me:st:${free}`;
}

function setST(loc: string): void {
  const free = [1, 2, 3, 0, 4].find((i) => !state.me.st[i]);
  if (free === undefined) return log('Hết ô Phép/Bẫy.');
  state.me.st[free] = { id: takeFromHand(loc), faceDown: true };
  justPlaced = `me:st:${free}`;
  log('Bạn úp 1 lá Phép/Bẫy.');
}

function addChain(id: string, who: Who, loc?: string): void {
  state.chain.push({ id, who });
  const n = state.chain.length;
  log(`${who === 'me' ? 'Bạn' : 'Đối thủ'} kích hoạt "${byId(id).name}" (CL${n}).`);
  if (loc)
    fx(async () => {
      const el = at(loc);
      if (!el) return;
      await playActivateFx(el);
      await playChainFx(el, n);
    });
}

/** Giải chain từ link cao nhất về 1, rồi xoá chain. */
function resolveChain(): void {
  if (!state.chain.length) return;
  const links = [...state.chain];
  fx(async () => {
    for (let n = links.length; n >= 1; n--) {
      log(`Giải CL${n}: "${byId(links[n - 1]!.id).name}".`);
      await playChainResolveFx(n);
    }
    state.chain = [];
    clearChainFx();
    renderPending = true;
  });
  void flushFx();
}

function oppFaceUpMonsters(): string[] {
  const locs = state.opp.mmz.flatMap((s, i) => (s && !s.faceDown ? [`opp:mmz:${i}`] : []));
  state.emz.forEach((e, i) => e?.owner === 'opp' && locs.push(`opp:emz:${i}`));
  return locs;
}

function activate(loc: string): void {
  const id = slotAt(loc)!.id;
  if (id !== 'block') {
    const st = placeSpell(loc);
    if (st) addChain(id, 'me', st);
    return;
  }
  askTarget('Block', 'Chọn 1 quái ngửa của đối thủ; vô hiệu hiệu ứng của nó cho tới hết lượt.', oppFaceUpMonsters(), (t) => {
    const st = placeSpell(loc);
    if (!st) return;
    addChain('block', 'me', st);
    log(`Mục tiêu: "${byId(slotAt(t)!.id).name}".`);
    state.opp.st[2] = { id: 'ai-hoi-trap' };
    addChain('ai-hoi-trap', 'opp', 'opp:st:2');
    render();
    // hỏi xâu chuỗi sau khi fx kích hoạt của hai bên diễn xong
    void flushFx().then(() => askYesNo('tat-thong-bao', 'Đối thủ xâu chuỗi "Ai hỏi" (CL2). Kích hoạt "Tắt thông báo" đang úp làm CL3?'));
  });
}

function attack(loc: string): void {
  const s = slotAt(loc)!;
  const targets = state.opp.mmz.flatMap((x, i) => (x ? [`opp:mmz:${i}`] : []));
  askTarget(`Tấn công bằng "${byId(s.id).name}"`, 'Chọn quái của đối thủ làm mục tiêu tấn công.', targets, (t) => {
    const tgt = slotAt(t)!;
    log(`"${byId(s.id).name}" tấn công ${tgt.faceDown ? 'lá úp' : `"${byId(tgt.id).name}"`}.`);
    fx(async () => {
      const a = at(loc);
      if (a) await playAttackFx(a, at(t));
    });
  });
}

// ---------- prompt ----------
function askTarget(title: string, desc: string, locs: string[], onOk: (loc: string) => void): void {
  targeting = { locs, pick: null, onOk };
  $('pt-title').textContent = title;
  $('pt-desc').textContent = desc;
  ($('pt-ok') as HTMLButtonElement).disabled = true;
  renderPicks();
  ($('prompt-target') as HTMLDialogElement).show(); // không modal: vẫn bấm được lá trên sân
  render();
}

function pick(loc: string): void {
  targeting!.pick = loc;
  ($('pt-ok') as HTMLButtonElement).disabled = false;
  renderPicks();
  render();
}

function renderPicks(): void {
  if (!targeting) return;
  $('pt-picks').replaceChildren(
    ...targeting.locs.map((loc) => {
      const s = slotAt(loc)!;
      const el = card(loc, s, 'md', { position: 'atk', faceDown: s.faceDown });
      el.onclick = () => pick(loc);
      return el;
    }),
  );
}

$('pt-ok').onclick = () => {
  const t = targeting!;
  targeting = null;
  ($('prompt-target') as HTMLDialogElement).close();
  t.onOk(t.pick!);
  render();
};

let ynTimer = 0;
function askYesNo(id: string, desc: string): void {
  const dlg = $('prompt-yesno') as HTMLDialogElement;
  $('yn-card').replaceChildren(renderCard(byId(id), { size: 'md' }));
  $('yn-desc').textContent = desc;
  let left = 15;
  const tick = () => {
    $('yn-sec').textContent = String(left);
    ($('yn-bar') as HTMLElement).style.width = `${(left / 15) * 100}%`;
    if (left-- <= 0) dlg.close();
  };
  tick();
  clearInterval(ynTimer);
  ynTimer = window.setInterval(tick, 1000);
  $('yn-ok').onclick = () => {
    const i = state.me.st.findIndex((s) => s?.id === id);
    if (i >= 0) state.me.st[i]!.faceDown = false;
    addChain(id, 'me', i >= 0 ? `me:st:${i}` : undefined);
    dlg.close();
    render();
  };
  // đóng prompt (kích hoạt hoặc bỏ qua) = không ai xâu chuỗi thêm → giải chain sau khi fx xong
  dlg.onclose = () => {
    clearInterval(ynTimer);
    void flushFx().then(resolveChain);
  };
  dlg.showModal();
}

function openPile(key: string): void {
  const [who, kind] = key.split(':') as [Who, 'gy' | 'banished' | 'deck' | 'extra'];
  const names = { gy: 'Mộ', banished: 'Vùng loại bỏ', deck: 'Bộ bài', extra: 'Extra Deck' };
  $('pile-title').textContent = `${names[kind]} của ${who === 'me' ? 'bạn' : 'đối thủ'}`;
  const hidden = kind === 'deck' || (kind === 'extra' && who === 'opp');
  $('pile-grid').replaceChildren(
    ...(hidden
      ? [h(`<p>Không xem được: ${kind === 'deck' ? `còn ${state[who].deck} lá, thứ tự bị giấu.` : `${state[who].extra.length} lá úp.`}</p>`)]
      : state[who][kind as 'gy'].map((id) => renderCard(byId(id), { size: 'md' }))),
  );
  const dialog = $('prompt-pile') as HTMLDialogElement;
  const trigger = document.activeElement;
  dialog.addEventListener('close', () => {
    const next = trigger instanceof HTMLElement && trigger.isConnected
      ? trigger : $('board').querySelector<HTMLButtonElement>(`[data-pile="${key}"] button`);
    next?.focus({ preventScroll: true });
  }, { once: true });
  dialog.showModal();
}

for (const b of document.querySelectorAll<HTMLButtonElement>('[data-close]')) {
  b.onclick = () => {
    const dialog = b.closest('dialog')!;
    dialog.close();
    if (dialog.id === 'prompt-target') {
      targeting = null;
      render();
    }
  };
}

// ---------- dải lượt (dùng playTurnFx của src/ui/fx) ----------
function banner(side: Who): void {
  fx(() => playTurnFx(side, { turn: state.turn }));
}

// ---------- nút pha + đồng hồ ----------
$('phase-btn').onclick = () => {
  if (state.turnOwner === 'opp') return toast('Đang là lượt đối thủ, chờ họ kết thúc.');
  const m = $('phase-menu');
  m.hidden = !m.hidden;
  if (m.hidden) return;
  m.replaceChildren(
    ...PHASES.map((p, i) => {
      const b = h<HTMLButtonElement>(`<button ${i <= state.phase ? 'disabled' : ''}>${i === PHASES.length - 1 ? 'Kết thúc lượt' : p}</button>`);
      b.onclick = () => {
        m.hidden = true;
        if (i === PHASES.length - 1) {
          state.turnOwner = state.turnOwner === 'me' ? 'opp' : 'me';
          state.turn += 1;
          state.phase = 0;
          log(`Lượt ${state.turn} bắt đầu.`);
          banner(state.turnOwner);
          // mockup: đối thủ "suy nghĩ" 3 giây rồi trả lượt
          if (state.turnOwner === 'opp') setTimeout(() => endOppTurn(), 3000);
        } else {
          state.phase = i;
          log(`Chuyển sang pha ${p}.`);
          fx(() => playPhaseFx(p));
        }
        sec = 120;
        render();
      };
      return b;
    }),
  );
};

function endOppTurn(): void {
  if (state.turnOwner !== 'opp') return;
  state.turnOwner = 'me';
  state.turn += 1;
  state.phase = 2;
  log(`Lượt ${state.turn}: tới lượt bạn.`);
  banner('me');
  sec = 120;
  render();
}

let sec = 120;
setInterval(() => {
  sec = sec <= 0 ? 120 : sec - 1;
  const btn = $('phase-btn');
  btn.style.setProperty('--p', String(sec / 120));
  btn.classList.toggle('is-low', sec <= 20);
  $('phase-sec').textContent = `${sec} giây`;
}, 1000);

// ---------- thanh trên ----------
$('log-btn').onclick = () => ($('log').hidden = !$('log').hidden);
document.querySelector('[data-close-log]')!.addEventListener('click', () => ($('log').hidden = true));
document.querySelector('.design-bar')!.addEventListener('click', (e) => {
  const k = (e.target as HTMLElement).dataset.demo;
  if (k === 'target') activate('me:hand:0');
  if (k === 'yesno') askYesNo('ai-hoi-trap', 'Đối thủ kích hoạt "Tuyệt đối điện ảnh" (Phép). Kích hoạt "Ai hỏi" để vô hiệu và phá lá đó?');
  if (k === 'gy') openPile('me:gy');
  if (k === 'banner') (banner('me'), void flushFx());
  if (k === 'reset') {
    state = initialState();
    clearChainFx();
    render();
  }
});

// ---------- bàn phím ----------
document.addEventListener('keydown', (e) => {
  if (e.key === 'Escape') {
    if (document.querySelector('dialog:modal')) return;
    // Esc: đóng lớp trên cùng trước (menu → menu pha → nhật ký → bỏ chọn)
    if (!$('menu').hidden) closeMenu();
    else if (!$('phase-menu').hidden) $('phase-menu').hidden = true;
    else if (!$('log').hidden) $('log').hidden = true;
    else if (targeting) {
      targeting = null;
      ($('prompt-target') as HTMLDialogElement).close();
    } else showDetail(null);
    render();
    return;
  }
});
document.addEventListener('focusin', (e) => {
  const el = (e.target as HTMLElement).closest<HTMLElement>('.mc[data-loc]');
  if (el) detailFor(el.dataset.loc!);
});

// mở trận: màn "DUEL!" rồi dải lượt
fx(() => playDuelStartFx({ me: state.me.name, opp: state.opp.name }));
banner('me');
render();
attachImages(CARDS, render); // ảnh đã duyệt tải xong thì vẽ lại sân và tay bài
