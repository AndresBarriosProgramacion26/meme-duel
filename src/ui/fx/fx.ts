import { measuredLength, motionEase, motionTime, playOnDocument, themeColor } from '../../../design/tokens/runtime';
// Hoạt ảnh trận đấu Meme Duel. Lấy cảm hứng nhịp từ Master Duel (xem design/fx/RESEARCH.md), tự vẽ hết.
// Mọi hàm play*Fx trả Promise xong khi phần chính diễn xong, để UI `await` rồi mới vẽ state kế tiếp.
import './fx.css';
import { burst, type BurstOpts } from './particles';
import { renderCard } from '../card';
import type { CardView, LinkArrow } from '../card';

// ---------------------------------------------------------------- cấu hình

export interface FxConfig {
  /** false = bỏ hết hoạt ảnh, Promise trả ngay */
  enabled: boolean;
  /** hệ số tốc độ: 2 = nhanh gấp đôi */
  speed: number;
  /** bản "meme hoá": rung mạnh, chữ to bay ra, deep-fry, kính râm */
  meme: boolean;
  /** 'auto' theo prefers-reduced-motion của máy */
  reducedMotion: 'auto' | 'always' | 'never';
  /** Phần tử rung khi va chạm. null dùng body, false chỉ diễn hiệu ứng trên lá trúng đòn và bảng LP. */
  shakeTarget: HTMLElement | null | false;
  /** tâm sân khấu mặc định cho Fusion/Synchro/Xyz/Link/Ritual/Pendulum (thường là khung sân); mặc định giữa màn */
  stage: HTMLElement | null;
  /** 'low': ít hạt, bỏ filter trên lá, canvas 1× (máy yếu). 'auto': low khi ≤ 4 nhân CPU hoặc ≤ 4 GB RAM. */
  quality: 'auto' | 'high' | 'low';
}

const cfg: FxConfig = { enabled: true, speed: 1, meme: false, reducedMotion: 'auto', shakeTarget: null, stage: null, quality: 'auto' };

export function setFxConfig(p: Partial<FxConfig>): void { Object.assign(cfg, p); layerEl?.classList.toggle('fx-low', low()); }
export function getFxConfig(): Readonly<FxConfig> { return { ...cfg }; }

const reduced = () => cfg.reducedMotion === 'always' || (cfg.reducedMotion === 'auto' && matchMedia('(prefers-reduced-motion: reduce)').matches);
const weakHw = (navigator.hardwareConcurrency || 8) <= 4 || ((navigator as { deviceMemory?: number }).deviceMemory ?? 8) <= 4;
const low = () => cfg.quality === 'low' || (cfg.quality === 'auto' && weakHw);
/** Hệ số số hạt: máy yếu 0,4; màn cảm ứng 0,6 (điện thoại thường nhỏ, ít hạt vẫn đủ dày). */
const pScale = () => (low() ? 0.4 : matchMedia('(pointer: coarse)').matches ? 0.6 : 1);
/** Hệ số nhịp riêng của lần diễn hiện tại (playSummonFx nén các kiểu Extra về ~1,5 s). */
let pace = 1;
const T = (ms: number) => skipping || reduced() ? 0
  : ms / motionTime('event-reference') * motionTime('event') / Math.max(0.1, cfg.speed * pace);

// ---- bỏ qua: chạm / bấm khi đang diễn, hoặc UI gọi skipFx() (ví dụ khi người chơi thao tác) ----
let skipping = false;
let depth = 0;
const live = new Set<Animation>();
const skipBus = new EventTarget();
/** Tua hết hoạt ảnh đang diễn tới trạng thái cuối; Promise của hàm play*Fx đang chạy trả ngay sau đó. */
export function skipFx(): void {
  if (!depth) return;
  skipping = true;
  for (const a of live) { if (a.effect?.getComputedTiming().iterations === Infinity) a.cancel(); else a.finish(); }
  skipBus.dispatchEvent(new Event('skip'));
}
/** Bọc hàm play*Fx: đếm lớp lồng để biết khi nào lần diễn ngoài cùng xong thì tắt cờ bỏ qua. */
function top<A extends unknown[], R>(f: (...a: A) => Promise<R>): (...a: A) => Promise<R> {
  return async (...a: A) => {
    depth++;
    try { return await f(...a); } finally { if (--depth === 0) { skipping = false; pace = 1; } }
  };
}
/** Lớp trong suốt bắt chạm / phím để bỏ qua hoạt ảnh dài (cut-in, triệu hồi Extra). Trả hàm gỡ. */
function skipCatcher(): () => void {
  const el = document.createElement('div');
  el.className = 'fx-skip';
  el.setAttribute('aria-label', 'Bỏ qua hoạt ảnh');
  const key = (e: KeyboardEvent) => { if (e.key === 'Escape' || e.key === ' ' || e.key === 'Enter') { e.preventDefault(); skipFx(); } };
  el.addEventListener('pointerdown', (e) => { e.preventDefault(); skipFx(); });
  addEventListener('keydown', key);
  layer().append(el);
  return () => { el.remove(); removeEventListener('keydown', key); };
}
const wait = (ms: number) => new Promise<void>((r) => {
  if (skipping) return r();
  const done = () => { clearTimeout(t); skipBus.removeEventListener('skip', done); r(); };
  const t = setTimeout(done, T(ms));
  skipBus.addEventListener('skip', done);
});
const rnd = <X>(a: readonly X[]) => a[Math.floor(Math.random() * a.length)]!;

// ---------------------------------------------------------------- lớp phủ + tiện ích

let layerEl: HTMLElement | null = null;
/** Lớp phủ gắn vào <html> (không phải <body>) để rung <body> không kéo theo lớp hiệu ứng. */
function layer(): HTMLElement {
  if (!layerEl?.isConnected) {
    layerEl = document.createElement('div');
    layerEl.className = 'fx-layer';
    layerEl.setAttribute('aria-hidden', 'true');
    layerEl.classList.toggle('fx-low', low());
    document.documentElement.append(layerEl);
  }
  return layerEl;
}

type Pt = { x: number; y: number };
const center = (el: Element): Pt => { const r = el.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; };
const unit = (el: Element) => { const r = el.getBoundingClientRect(); return Math.max(40, Math.min(r.width, r.height)); };
const stagePt = (stage?: HTMLElement): Pt => { const s = stage ?? cfg.stage; return s ? center(s) : { x: innerWidth / 2, y: innerHeight * 0.45 }; };

/** Anchor 0×0 tại điểm p; con đầu tiên căn giữa. Luôn animate anchor (translate/scale/rotate/opacity). */
function put(p: Pt, html: string, vars = ''): HTMLElement {
  const a = document.createElement('div');
  a.className = 'fx-a';
  a.style.cssText = `left:${measuredLength(p.x)};top:${measuredLength(p.y)};${vars}`;
  a.innerHTML = html;
  layer().append(a);
  return a;
}

function play(el: Element, kf: Keyframe[], ms: number, o: { delay?: number; easing?: string; fill?: FillMode; iterations?: number; whole?: boolean } = {}): Promise<void> {
  // whole: easing cho cả dòng thời gian (quỹ đạo nhiều điểm cần tăng tốc liền mạch)
  // easing áp cho TỪNG đoạn giữa hai keyframe (không phải cả dòng thời gian), để các nhịp "giữ" đứng yên đúng offset
  const ez = o.easing ?? motionEase('enter');
  const per = kf.length > 2 && !o.whole;
  // Chỉ để lại thuộc tính compositor xử lý được (transform / opacity). filter làm trình duyệt vẽ lại phần tử
  // mỗi khung; z-index trong keyframe bắt tính lại thứ tự lớp mỗi khung: đặt tĩnh cho cả lần diễn.
  let z: string | undefined;
  kf = kf.map(({ filter: _f, zIndex, ...k }) => { if (zIndex != null) z = String(zIndex); return k; });
  const frames = per ? kf.map((k) => (k.easing ? k : { ...k, easing: ez })) : kf;
  const h = el as HTMLElement;
  const page = !h.closest?.('.fx-layer'); // phần tử của trang (lá, sân): bật will-change trong lúc diễn rồi gỡ
  const w0 = h.style.willChange;
  if (z) { h.classList.add('fx-elevated'); if (getComputedStyle(h).position === 'static') h.classList.add('fx-positioned'); }
  if (page) h.style.willChange = 'transform, opacity';
  const a = playOnDocument(el, frames, { duration: T(ms), delay: T(o.delay ?? 0), easing: per ? motionEase('linear') : ez, fill: o.fill ?? 'both', iterations: o.iterations ?? 1 });
  live.add(a);
  return a.finished.then(() => undefined, () => undefined).finally(() => {
    live.delete(a);
    if (z) h.classList.remove('fx-elevated', 'fx-positioned');
    if (page) h.style.willChange = w0;
  });
}
/** Diễn rồi xoá phần tử. */
const fling = (el: Element, kf: Keyframe[], ms: number, o?: Parameters<typeof play>[3]) => play(el, kf, ms, o).then(() => el.remove());

function particles(p: Pt, o: BurstOpts): void {
  if (!reduced() && !skipping) burst(layer(), p.x, p.y, { timeScale: cfg.speed * pace, dpr: 1, ...o, n: Math.max(1, Math.round((o.n ?? 16) * pScale())) });
}

/** Bản sao tạm của một lá (để tan / vỡ / bay) mà không đụng DOM của trang. */
function ghost(el: HTMLElement): HTMLElement {
  const tf = getComputedStyle(el).transform;
  const a = put(center(el), '');
  const c = el.cloneNode(true) as HTMLElement;
  c.style.setProperty('--w', `${measuredLength(el.offsetWidth)}`);
  c.style.transform = `translate(-50%,-50%) ${tf === 'none' ? '' : tf}`;
  c.style.transition = 'none';
  c.style.opacity = ''; // bản gốc có thể đã bị ẩn trước khi sao
  a.append(c);
  return a;
}

function ring(p: Pt, s: number, c: string, ms = 520, delay = 0): void {
  void fling(put(p, '<div class="fx-ring"></div>', `--s:${measuredLength(s)};--c:${c}`), [{ scale: 0.15, opacity: 1 }, { scale: 1, opacity: 0 }], ms, { delay, easing: motionEase('enter') });
}
function flash(p: Pt, s: number, c = themeColor('text'), ms = 380, delay = 0): Promise<void> {
  return fling(put(p, '<div class="fx-flash"></div>', `--s:${measuredLength(s)};--c:${c}`), [{ scale: 0.2, opacity: 0 }, { scale: 1, opacity: 1, offset: 0.3 }, { scale: 1.3, opacity: 0 }], ms, { delay });
}
function pillar(p: Pt, w: number, h: number, c: string, ms = 600): Promise<void> {
  return fling(put(p, '<div class="fx-pillar"></div>', `--w:${measuredLength(w)};--h:${measuredLength(h)};--c:${c}`),
    [{ scale: '0.2 0', opacity: 0, transformOrigin: '0 0' }, { scale: '1 1', opacity: 1, offset: 0.35 }, { scale: '0.1 1', opacity: 0 }], ms);
}
function whiteout(ms = 260): void {
  if (reduced()) return;
  const el = document.createElement('div');
  el.className = 'fx-whiteout';
  layer().append(el);
  void fling(el, [{ opacity: 0 }, { opacity: 0.6, offset: 0.25 }, { opacity: 0 }], ms);
}

export function shake(power = 1): void {
  if (cfg.shakeTarget === false || reduced() || !cfg.enabled) return;
  if (skipping) return;
  const amp = Math.min(power, 1.6) * (cfg.meme ? 7 : 3);
  const kf: Keyframe[] = [];
  for (let i = 0; i < 8; i++) { const k = 1 - i / 8; kf.push({ translate: `${measuredLength((Math.random() - 0.5) * 2 * amp * k)} ${measuredLength((Math.random() - 0.5) * 2 * amp * k)}` }); }
  kf.push({ translate: '0 0' });
  void play(cfg.shakeTarget ?? document.body, kf, Math.min(360, 220 + power * 60), { easing: motionEase('linear'), fill: 'none' });
}

// ---------------------------------------------------------------- meme

const MEME = {
  summon: ['GÉT GÔ!', 'XUẤT HIỆN!', '+9999 AURA', 'ĐỈNH NÓC KỊCH TRẦN', 'BÙM!'],
  attack: ['ĂN NÀY!', 'BONK!', 'ỐI DỒI ÔI', 'CHỊU CHƯA?'],
  damage: ['EMOTIONAL DAMAGE', 'TOANG!', 'ĐAU QUÁ ĐI'],
  destroy: ['TOANG!', 'RIP', 'BAY MÀU', 'ĐÃ XEM'],
  activate: ['ỦA ALO?', 'BẤT NGỜ CHƯA', 'KÍCH HOẠT!'],
  chain: ['KHOAN ĐÃ!', 'QUAY XE!', 'ANH EM ƠI'],
  draw: ['CẦU TRỜI…', 'RÚT!'],
} as const;

function memeText(p: Pt, words: readonly string[], size = 44): void {
  if (!cfg.meme || reduced()) return;
  const r = (Math.random() - 0.5) * 24;
  const a = put({ x: p.x + (Math.random() - 0.5) * 80, y: p.y - 30 }, `<div class="fx-text">${rnd(words)}</div>`, `--fs:${measuredLength(size)};--c:var(--md-color-raised);rotate:${r}deg`);
  void fling(a, [
    { scale: 0, opacity: 0 }, { scale: 1.35, opacity: 1, offset: 0.15 }, { scale: 1, offset: 0.3 },
    { translate: '0 -30px', scale: 1, opacity: 1, offset: 0.8 }, { translate: '0 -50px', scale: 1.1, opacity: 0 },
  ], 1100);
}
// Deep-fry (filter trên <html>) đã bỏ: bắt vẽ lại toàn trang mỗi khung.
function deepFry(): void { /* cố ý để trống */ }
function shades(p: Pt, s: number): void {
  if (!cfg.meme || reduced()) return;
  void fling(put(p, '<div class="fx-shades">😎</div>', `--s:${measuredLength(s)}`), [
    { translate: `0 ${measuredLength(-innerHeight * 0.4)}`, opacity: 1 }, { translate: '0 0', offset: 0.35, easing: motionEase('enter') },
    { translate: '0 0', opacity: 1, offset: 0.85 }, { translate: '0 0', opacity: 0 },
  ], 1400);
}

// ---------------------------------------------------------------- triệu hồi

export type SummonKind = 'normal' | 'tribute' | 'special' | 'fusion' | 'ritual' | 'synchro' | 'xyz' | 'pendulum' | 'link';

export interface SummonFxOpts {
  /** Lá nguyên liệu / hiến tế còn trên sân (sẽ bị làm mờ; UI vẽ lại sau). Synchro: phần tử đầu là Tuner. */
  materials?: HTMLElement[];
  /** Dữ liệu lá để vẽ lá lớn / splash cho nét và đọc cấp, ATK/DEF, mũi tên Link. */
  card?: CardView;
  name?: string;
  level?: number;
  extraDeck?: boolean;
  /** Ép bật/tắt splash quái ace. Mặc định: cấp ≥ 7 hoặc quái Extra Deck. */
  cutIn?: boolean;
  /** Synchro: số vòng = cấp Tuner (mặc định 3) */
  tunerLevel?: number;
  /** Pendulum: hai lá ở ô Scale */
  scales?: [HTMLElement, HTMLElement];
  /** Pendulum: các lá khác được triệu hồi cùng lúc */
  targets?: HTMLElement[];
  linkArrows?: LinkArrow[];
  /** Phần tử lấy tâm làm sân khấu (thường là khung sân); mặc định giữa màn */
  stage?: HTMLElement;
}

const EXTRA_KINDS = new Set<SummonKind>(['fusion', 'synchro', 'xyz', 'link']);
const isExtraEl = (el: Element) => /\bmc--(fusion|synchro|xyz|link)\b/.test(el.className);
const levelOf = (el: Element) => el.querySelectorAll('.mc-line:not(.mc-line--rank) .mc-star').length;

function wantsCutIn(kind: SummonKind, el: HTMLElement, o: SummonFxOpts): boolean {
  if (o.cutIn != null) return o.cutIn;
  const lv = o.level ?? o.card?.level ?? levelOf(el);
  const extra = o.extraDeck ?? (o.card ? ['fusion', 'synchro', 'xyz', 'link'].includes(o.card.monsterType ?? '') : isExtraEl(el) || EXTRA_KINDS.has(kind));
  return lv >= 7 || extra;
}

const KIND_COLOR: Record<SummonKind, [string, string]> = {
  normal: [themeColor('warning'), themeColor('page')], tribute: [themeColor('warning'), themeColor('page')], special: [themeColor('info'), themeColor('field')],
  fusion: [themeColor('opponent'), themeColor('raised')], ritual: [themeColor('info'), themeColor('field')], synchro: [themeColor('info'), themeColor('field')],
  xyz: [themeColor('warning'), themeColor('raised')], pendulum: [themeColor('success'), themeColor('field')], link: [themeColor('info'), themeColor('field')],
};
const KIND_LABEL: Record<SummonKind, string> = {
  normal: 'THƯỜNG', tribute: 'HIẾN TẾ', special: 'ĐẶC BIỆT', fusion: 'FUSION', ritual: 'RITUAL',
  synchro: 'SYNCHRO', xyz: 'XYZ', pendulum: 'PENDULUM', link: 'LINK',
};
/** Cạnh ngắn màn hình: hiệu ứng lớn tính theo số này, không theo cỡ lá trên sân. */
const BIG = () => Math.min(innerWidth, innerHeight);

/** Sân tối lại + vạch tốc độ toả từ S (như camera Master Duel đẩy vào). Trả hàm tắt. */
function cinema(S: Pt): () => Promise<void> {
  const el = document.createElement('div');
  el.className = 'fx-cinema';
  el.style.cssText = `--cx:${measuredLength(S.x)};--cy:${measuredLength(S.y)}`;
  el.innerHTML = '<div class="fx-dim"></div><div class="fx-speed"></div>';
  layer().prepend(el); // dưới canvas hạt và mọi hiệu ứng khác
  void play(el, [{ opacity: 0 }, { opacity: 1 }], 280, { fill: 'forwards' });
  const sp = playOnDocument(el.lastElementChild!, [{ rotate: '0deg', opacity: 0.5 }, { rotate: '8deg', opacity: 1 }], { duration: T(900), fill: 'forwards' });
  let done: Promise<void> | null = null;
  return () => (done ??= fling(el, [{ opacity: 1 }, { opacity: 0 }], 340).then(() => sp.cancel()));
}

/** Camera "đẩy" nhẹ vào điểm p (phóng to phần tử sân). */
// Camera đẩy (phóng to cả khung sân) đã bỏ: sân nghiêng 3D nhiều lá, phóng to buộc vẽ lại lớp rất lớn mỗi khung.
function bump(_p: Pt, _k = 0): void { /* cố ý để trống */ }

function bigCard(cardEl: HTMLElement, card?: CardView): HTMLElement {
  const el = card ? renderCard(card, { size: 'lg' }) : (cardEl.cloneNode(true) as HTMLElement);
  el.classList.remove('mc--def', 'mc--sm', 'mc--md', 'is-selected', 'is-new');
  el.classList.add('mc--lg');
  el.style.opacity = '';
  el.style.transition = 'none';
  return el;
}
const nameOf = (cardEl: HTMLElement, o: Pick<SummonFxOpts, 'card' | 'name'>) => o.name ?? o.card?.name ?? cardEl.querySelector('.mc-name')?.textContent ?? '';

/** Lá đáp xuống ô. power ~ độ mạnh sóng / rung. 'arrive' = lá lớn vừa bay về tới ô. */
async function land(card: HTMLElement, power = 1, from: 'drop' | 'white' | 'rise' | 'arrive' = 'drop'): Promise<void> {
  const p = center(card), u = unit(card);
  card.style.opacity = '';
  const kf: Keyframe[] =
    from === 'drop' ? [
      { translate: `0 ${measuredLength(-u * 1.2)}`, scale: 2, opacity: 0, filter: 'brightness(2)' },
      { translate: '0 0', scale: 0.9, opacity: 1, filter: 'brightness(1.6)', offset: 0.7 },
      { translate: '0 0', scale: 1, filter: 'brightness(1)' }]
    : from === 'rise' ? [
      { translate: `0 ${measuredLength(u * 0.5)}`, scale: 0.7, opacity: 0, filter: 'brightness(3) saturate(0)' },
      { translate: `0 ${measuredLength(-u * 0.12)}`, scale: 1.12, opacity: 1, filter: 'brightness(2)', offset: 0.7 },
      { translate: '0 0', scale: 1, filter: 'brightness(1)' }]
    : from === 'arrive' ? [
      { scale: 1.25, opacity: 1, filter: 'brightness(3)' },
      { scale: 0.94, filter: 'brightness(1.6)', offset: 0.4 },
      { scale: 1, filter: 'brightness(1)' }]
    : [
      { opacity: 0, scale: 1.35, filter: 'brightness(6) saturate(0)' },
      { opacity: 1, scale: 0.95, filter: 'brightness(3) saturate(0)', offset: 0.45 },
      { opacity: 1, scale: 1, filter: 'brightness(1) saturate(1)' }];
  const ms = from === 'arrive' ? 300 : 440;
  const done = play(card, kf, ms, { fill: 'backwards', easing: from === 'drop' ? 'cubic-bezier(.55,0,.75,1)' : 'ease-out' });
  await wait(from === 'arrive' ? 0 : ms * 0.7);
  ring(p, u * 3.2 * power, themeColor('warning'), 620);
  ring(p, u * 2 * power, themeColor('text'), 460, 70);
  void flash(p, u * 2.6 * power, themeColor('text'), 320);
  particles(p, { n: Math.round(26 * power), colors: [themeColor('warning'), themeColor('warning'), themeColor('text')], speed: 320 * power, life: 0.7, size: 3.5, gravity: 420 });
  particles(p, { n: 14, colors: [themeColor('text')], speed: 520 * power, life: 0.35, shape: 'spark', size: 2.5 });
  bump(p, 0.02 * power);
  if (power >= 1.2) shake(power - 0.5);
  await done;
}

/** Nguyên liệu sáng lên rồi tan; trả về tâm của chúng. */
function dissolve(mats: HTMLElement[], how: 'rise' | 'fade' = 'rise', ms = 480): Pt[] {
  return mats.map((m) => {
    const p = center(m);
    const g = ghost(m);
    m.style.opacity = '0';
    void fling(g, [{ filter: 'brightness(1)', opacity: 1 }, { filter: 'brightness(3)', opacity: 1, offset: 0.4 },
      { filter: 'brightness(4) blur(2px)', opacity: 0, translate: how === 'rise' ? `0 ${measuredLength(-unit(m) * 0.8)}` : '0 0', scale: 0.85 }], ms);
    return p;
  });
}

/** Quỹ đạo xoắn ốc từ a vào tâm c. */
function spiral(a: Pt, c: Pt, turns: number, steps = 16): Keyframe[] {
  const r0 = Math.hypot(a.x - c.x, a.y - c.y), a0 = Math.atan2(a.y - c.y, a.x - c.x);
  const kf: Keyframe[] = [];
  for (let i = 0; i <= steps; i++) {
    const t = i / steps, rr = r0 * (1 - t), ang = a0 + t * turns * Math.PI * 2;
    kf.push({ translate: `${measuredLength(c.x + Math.cos(ang) * rr - a.x)} ${measuredLength(c.y + Math.sin(ang) * rr * 0.75 - a.y)}` });
  }
  return kf;
}

/** Quả cầu sáng bay từ a tới b. */
function orbTo(a: Pt, b: Pt, c: string, s: number, ms = 280, delay = 0): Promise<void> {
  return fling(put(a, '<div class="fx-orb"></div>', `--s:${measuredLength(s)};--c:${c}`), [{ translate: '0 0', scale: 1.4 }, { translate: `${measuredLength(b.x - a.x)} ${measuredLength(b.y - a.y)}`, scale: 0.6 }], ms, { delay, easing: motionEase('enter') });
}

/** Bùng nổ ở tâm: flash lớn + hạt + loé trắng + rung. */
function climax(S: Pt, colors: string[], power = 1): void {
  const B = BIG();
  void flash(S, B * 0.95 * power, colors[0], 520);
  particles(S, { n: 90, colors: [...colors, themeColor('text')], speed: B * 1.3, shape: 'spark', life: 0.7, size: 4 });
  particles(S, { n: 40, colors, speed: B * 0.5, life: 1, size: 5, gravity: 200 });
  whiteout(340); shake(1.1 * power); deepFry();
}

/**
 * Lá hiện to giữa màn (tia sáng xoay sau lưng, tên ở dưới), giữ một nhịp rồi bay về ô và đáp.
 * Đây là khoảnh khắc "lộ diện" của mọi kiểu triệu hồi Extra trong Master Duel.
 */
async function heroReveal(cardEl: HTMLElement, S: Pt, kind: SummonKind, o: SummonFxOpts, onLeave?: () => void): Promise<void> {
  const [c] = KIND_COLOR[kind];
  const B = BIG(), hw = Math.round(Math.min(300, Math.max(120, B * 0.28))), hh = (hw * 86) / 59;
  const rays = put(S, '<div class="fx-rays-s"></div>', `--s:${measuredLength(B * 1.3)};--c:${c}`);
  const halo = put(S, '<div class="fx-halo"></div>', `--s:${measuredLength(hw * 2.6)};--c:${c}`);
  const spin = playOnDocument(rays, [{ rotate: '0deg' }, { rotate: '90deg' }], { duration: T(3200), iterations: Infinity });
  const a = put(S, '', `--hw:${measuredLength(hw)};--hh:${measuredLength(hh)}`);
  const big = bigCard(cardEl, o.card);
  big.classList.add('fx-hero-card');
  const cap = document.createElement('div');
  cap.className = 'fx-text fx-hero-cap';
  cap.style.cssText = `--fs:${measuredLength(Math.round(Math.max(20, hw * 0.15)))};--c:var(--md-color-raised)`;
  cap.textContent = nameOf(cardEl, o);
  a.append(big, cap);
  void play(rays, [{ scale: 0, opacity: 0 }, { scale: 1, opacity: 1 }], 420, { fill: 'forwards' });
  void play(halo, [{ scale: 0, opacity: 0 }, { scale: 1.25, opacity: 1, offset: 0.4 }, { scale: 1, opacity: 0.85 }], 520, { fill: 'forwards' });
  void play(cap, [{ opacity: 0, translate: '0 20px' }, { opacity: 1, translate: '0 0' }], 300, { delay: 200 });
  await play(a, [{ scale: 0.15, opacity: 0, filter: 'brightness(6)' }, { scale: 1.12, opacity: 1, filter: 'brightness(1.8)', offset: 0.6 }, { scale: 1, opacity: 1, filter: 'brightness(1)' }], 380, { fill: 'forwards', easing: motionEase('enter') });
  particles(S, { n: 40, colors: [c, themeColor('text')], speed: B * 0.8, shape: 'star', life: 0.8, size: 4 });
  await play(a, [{ scale: 1, translate: '0 0' }, { scale: 1.05, translate: '0 -6px' }], 520, { fill: 'forwards', easing: 'ease-in-out' });
  // bay về ô
  onLeave?.();
  const p = center(cardEl), k = (cardEl.offsetWidth || unit(cardEl)) / hw;
  const rot = cardEl.classList.contains('mc--def') ? -90 : 0;
  void fling(rays, [{ opacity: 1 }, { opacity: 0, scale: 0.5 }], 280).then(() => spin.cancel());
  void fling(halo, [{ opacity: 0.85 }, { opacity: 0 }], 220);
  void fling(cap, [{ opacity: 1 }, { opacity: 0 }], 140);
  await fling(a, [{ translate: '0 -6px', scale: 1.05, rotate: '0deg' }, { translate: `${measuredLength(p.x - S.x)} ${measuredLength(p.y - S.y)}`, scale: k, rotate: `${rot}deg` }], 340, { easing: motionEase('enter') });
  await land(cardEl, 1.5, 'arrive');
}

/** Xoáy Fusion: các cánh xoắn ốc SVG (conic-gradient chỉ ra nan quạt, không ra xoắn). */
function swirlSvg(colors: string[], arms = 6): string {
  const paths: string[] = [];
  for (let k = 0; k < arms; k++) {
    const pts: string[] = [];
    for (let i = 0; i <= 40; i++) {
      const t = i / 40, r = 6 + t * 44, ang = (k / arms) * Math.PI * 2 + t * Math.PI * 1.6;
      pts.push(`${(50 + Math.cos(ang) * r).toFixed(1)},${(50 + Math.sin(ang) * r).toFixed(1)}`);
    }
    const c = colors[k % colors.length];
    paths.push(`<polyline points="${pts.join(' ')}" fill="none" style="--swirl-stroke:${c}" stroke="var(--swirl-stroke, var(--md-color-accent))" stroke-width="var(--md-stroke-icon)" stroke-linecap="round" vector-effect="non-scaling-stroke" opacity="${k % 2 ? 0.55 : 0.9}"/>`,
      `<polyline points="${pts.join(' ')}" fill="none" stroke="var(--md-color-text)" stroke-width="var(--md-stroke-icon)" stroke-linecap="round" opacity="0.8"/>`);
  }
  return `<svg class="fx-swirl" viewBox="0 0 100 100"><defs><radialGradient id="fxsw"><stop offset="0" stop-color="var(--md-color-raised)"/><stop offset=".18" stop-color="var(--md-color-raised)"/><stop offset=".5" style="--swirl-stop:${colors[0]}" stop-color="var(--swirl-stop, var(--md-color-accent))" stop-opacity=".25"/><stop offset="1" stop-color="var(--md-color-raised)" stop-opacity="0"/></radialGradient></defs><circle cx="50" cy="50" r="50" style="--swirl-fill:url(#fxsw)" fill="var(--swirl-fill, var(--md-color-field))"/>${paths.join('')}</svg>`;
}

/**
 * Hoạt ảnh triệu hồi. `cardEl` là lá đã nằm ở ô đích (UI vẽ state mới trước rồi gọi hàm này);
 * lá bị ẩn trong pha dồn rồi đáp xuống ở cuối.
 */
/** Nén nhịp từng kiểu (thời lượng gốc ở 1× chia cho hệ số này). Thường ~0,5 s; Extra / Nghi lễ / Pendulum ~1,5 s. */
const PACE: Record<SummonKind, number> = { normal: 1.2, tribute: 2, special: 1.6, fusion: 2.1, ritual: 2.2, synchro: 2.3, xyz: 2.2, pendulum: 2, link: 2 };

export const playSummonFx = top(async (kind: SummonKind, cardEl: HTMLElement, opts: SummonFxOpts = {}): Promise<void> => {
  const mats = opts.materials ?? [];
  const targets = [cardEl, ...(opts.targets ?? [])];
  if (!cfg.enabled) { for (const m of mats) m.style.opacity = '0'; return; }
  if (reduced()) {
    for (const m of mats) m.style.opacity = '0';
    await Promise.all(targets.map((t) => play(t, [{ opacity: 0 }, { opacity: 1 }], 220, { fill: 'backwards', easing: motionEase('linear') })));
    return;
  }
  for (const t of targets) t.style.opacity = '0';
  const p = center(cardEl), u = unit(cardEl);
  // Kiểu Extra đã có "lộ diện" giữa màn (heroReveal) đóng vai cut-in, không chèn thêm splash trừ khi ép cutIn: true.
  const heroKinds = kind === 'fusion' || kind === 'ritual' || kind === 'synchro' || kind === 'xyz' || kind === 'link';
  const cut = heroKinds ? opts.cutIn === true : wantsCutIn(kind, cardEl, opts);
  pace = PACE[kind];
  const long = heroKinds || kind === 'pendulum' || cut;
  const unCatch = long ? skipCatcher() : () => undefined;
  try {
  const S = stagePt(opts.stage);
  const B = BIG();

  switch (kind) {
    case 'normal':
      if (cut) await playCutIn(cardEl, opts, kind);
      await land(cardEl, cut ? 1.6 : 1.1, 'drop');
      break;

    case 'tribute': {
      const from = dissolve(mats, 'rise');
      from.forEach((f) => particles(f, { n: 26, colors: [themeColor('text'), themeColor('warning'), themeColor('warning')], to: p, life: 0.55, size: 3 }));
      await wait(560);
      if (cut) await playCutIn(cardEl, opts, kind);
      await land(cardEl, 1.7, 'drop');
      break;
    }

    case 'special':
      if (mats.length) { dissolve(mats); await wait(300); }
      if (cut) await playCutIn(cardEl, opts, kind);
      void pillar(p, u * 1.3, Math.max(u * 6, B * 0.6), themeColor('info'), 700);
      particles(p, { n: 24, colors: [themeColor('info'), themeColor('text')], speed: 200, angle: -Math.PI / 2, spread: 0.7, life: 0.7 });
      await wait(200);
      await land(cardEl, 1.3, 'white');
      break;

    case 'fusion': {
      const end = cinema(S);
      const vortex = put(S, swirlSvg([themeColor('warning'), themeColor('info'), themeColor('opponent'), themeColor('warning')]), `--s:${measuredLength(B * 1.25)}`);
      const spin = playOnDocument(vortex, [{ rotate: '0deg' }, { rotate: '-360deg' }], { duration: T(1100), iterations: Infinity });
      void play(vortex, [{ scale: 0, opacity: 0 }, { scale: 1, opacity: 1 }], 420, { fill: 'forwards' });
      await Promise.all(mats.map((m, i) => {
        const a = center(m), g = ghost(m);
        m.style.opacity = '0';
        return fling(g, [...spiral(a, S, 1.2 + i * 0.2).map((k, j, arr) => ({ ...k, scale: 2.2 - (j / arr.length) * 2, rotate: `${j * 35}deg`, filter: `brightness(${1 + j / 5})` })), { translate: `${measuredLength(S.x - a.x)} ${measuredLength(S.y - a.y)}`, scale: 0, opacity: 0 }], 1100, { delay: 200 + i * 110, easing: motionEase('enter'), whole: true });
      }));
      if (!mats.length) await wait(900);
      await play(vortex, [{ scale: 1 }, { scale: 0.3 }], 300, { fill: 'forwards', easing: motionEase('exit') });
      climax(S, [themeColor('warning'), themeColor('opponent'), themeColor('info')]);
      await fling(vortex, [{ scale: 0.3, opacity: 1 }, { scale: 2.2, opacity: 0 }], 280);
      spin.cancel();
      if (cut) await playCutIn(cardEl, opts, kind);
      await heroReveal(cardEl, S, kind, opts, end);
      await end();
      break;
    }

    case 'ritual': {
      const end = cinema(S);
      const R = B * 0.66;
      const circle = put(S, `<div class="fx-circle"></div>`, `--s:${measuredLength(R)}`);
      const runes = put(S, `<div class="fx-runes">${'ᚠᚢᚦᚨᚱᚲᚷᚹᚺᚾᛃᛇ'.split('').map((r, i) => `<span style="--r:${i * 30}deg">${r}</span>`).join('')}</div>`, `--s:${measuredLength(R)}`);
      circle.style.transform = runes.style.transform = 'scale(1, 0.82)'; // hơi nghiêng như nhìn xuống sân
      const spinKf = (deg: number) => [{ transform: 'translate(-50%,-50%) rotate(0deg)' }, { transform: `translate(-50%,-50%) rotate(${deg}deg)` }];
      const spinA = playOnDocument(circle.firstElementChild!, spinKf(360), { duration: T(3000), iterations: Infinity });
      const spinB = playOnDocument(runes.firstElementChild!, spinKf(-360), { duration: T(4200), iterations: Infinity });
      void play(circle, [{ opacity: 0, scale: 0.2 }, { opacity: 1, scale: 1 }], 480, { fill: 'forwards', easing: motionEase('enter') });
      void play(runes, [{ opacity: 0, scale: 0.4 }, { opacity: 1, scale: 1 }], 560, { fill: 'forwards', delay: 140 });
      await wait(420);
      const flames = Array.from({ length: 8 }, (_, i) => {
        const ang = (i / 8) * Math.PI * 2 - Math.PI / 2;
        const f = put({ x: S.x + Math.cos(ang) * R * 0.5, y: S.y + Math.sin(ang) * R * 0.41 }, '<div class="fx-flame"></div>', `--s:${measuredLength(R * 0.075)}`);
        void play(f, [{ scale: 0, opacity: 0 }, { scale: 1.3, opacity: 1, offset: 0.6 }, { scale: 1, opacity: 1 }], 260, { delay: i * 70, fill: 'forwards' });
        playOnDocument(f.firstElementChild!, [{ transform: 'translate(-50%,-50%) scale(1,1)' }, { transform: 'translate(-50%,-55%) scale(0.9,1.2)' }], { duration: T(180), iterations: Infinity, direction: 'alternate' });
        return f;
      });
      for (const m of mats) {
        const a = center(m), g = ghost(m);
        m.style.opacity = '0';
        void fling(g, [{ translate: '0 0' }, { translate: `${measuredLength(S.x - a.x)} ${measuredLength(S.y - a.y)}`, scale: 1.4, offset: 0.6, filter: 'brightness(2)' }, { translate: `${measuredLength(S.x - a.x)} ${measuredLength(S.y - a.y)}`, scale: 0.2, opacity: 0, filter: 'brightness(4) hue-rotate(180deg)' }], 760);
      }
      await wait(mats.length ? 760 : 560);
      void pillar({ x: S.x, y: S.y + R * 0.35 }, R * 0.4, B * 1.1, themeColor('info'), 900);
      particles(S, { n: 50, colors: [themeColor('info'), themeColor('info'), themeColor('danger'), themeColor('text')], speed: B * 0.4, angle: -Math.PI / 2, spread: 1.2, life: 1, gravity: -200, size: 4 });
      await wait(280);
      climax(S, [themeColor('info'), themeColor('danger')]);
      if (cut) await playCutIn(cardEl, opts, kind);
      const out = () => {
        void end();
        for (const el of [circle, runes, ...flames]) void fling(el, [{ opacity: 1 }, { opacity: 0, scale: 1.2 }], 360);
        setTimeout(() => { spinA.cancel(); spinB.cancel(); }, T(380));
      };
      await heroReveal(cardEl, S, kind, opts, out);
      break;
    }

    case 'synchro': {
      const end = cinema(S);
      const n = Math.max(1, Math.min(8, opts.tunerLevel ?? 3));
      const rw = B * 0.46, gap = B * 0.06;
      const ringY = (i: number) => S.y - ((n - 1) * gap) / 2 + i * gap;
      const [tuner, ...rest] = mats;
      if (tuner) {
        const a = center(tuner), g = ghost(tuner);
        tuner.style.opacity = '0';
        void fling(g, [{ translate: '0 0', filter: 'brightness(1)' }, { translate: `${measuredLength(S.x - a.x)} ${measuredLength(ringY(0) - a.y)}`, scale: 1.6, opacity: 0, filter: 'brightness(4) hue-rotate(80deg)' }], 460);
        await wait(300);
      }
      const rings = Array.from({ length: n }, (_, i) => {
        const r = put({ x: S.x, y: ringY(i) }, '<div class="fx-sring"></div>', `--s:${measuredLength(rw)}`);
        void play(r, [{ scale: 0, opacity: 0 }, { scale: 1.15, opacity: 1, offset: 0.7 }, { scale: 1, opacity: 1 }], 300, { delay: i * 80, fill: 'forwards' });
        return r;
      });
      await wait(300 + n * 80);
      const top = ringY(0) - B * 0.22, bottom = ringY(n - 1) + B * 0.06;
      const stars = (rest.length ? rest : [null, null]).map((m, i, arr) => {
        const a = m ? center(m) : { x: S.x + (i - 0.5) * B * 0.3, y: S.y + B * 0.3 };
        if (m) dissolve([m], 'fade', 260);
        const lv = m ? levelOf(m) || 2 : 2;
        const dx = (i - (arr.length - 1) / 2) * B * 0.08;
        const st = put(a, `<div class="fx-star">${'★'.repeat(Math.min(lv, 4))}</div>`, `--s:${measuredLength(B * 0.07)}`);
        const trail = setInterval(() => { const q = center(st); particles(q, { n: 3, colors: [themeColor('text'), themeColor('success')], speed: 40, life: 0.4, size: 2.5, shape: 'star' }); }, 40);
        setTimeout(() => clearInterval(trail), T(820 + i * 120));
        return fling(st, [
          { translate: '0 0', opacity: 0, scale: 0.5 },
          { translate: `${measuredLength(S.x + dx - a.x)} ${measuredLength(top - a.y)}`, opacity: 1, scale: 1, offset: 0.45 },
          { translate: `${measuredLength(S.x - a.x)} ${measuredLength(bottom - a.y)}`, opacity: 1, scale: 0.7, offset: 0.9, easing: motionEase('exit') },
          { translate: `${measuredLength(S.x - a.x)} ${measuredLength(bottom - a.y)}`, opacity: 0, scale: 0.2 },
        ], 820, { delay: i * 120 });
      });
      await wait(560);
      rings.forEach((r, i) => void play(r, [{ filter: 'brightness(1)' }, { filter: 'brightness(3)' }], 140, { delay: i * 30, fill: 'forwards' }));
      await Promise.all(stars);
      void pillar({ x: S.x, y: bottom + B * 0.1 }, B * 0.14, B * 1.1, themeColor('text'), 800);
      const hud = put(S, '<div class="fx-hud"></div>', `--s:${measuredLength(B * 1.15)};--c:var(--md-color-info)`);
      void fling(hud, [{ scale: 0.3, opacity: 0, rotate: '-30deg' }, { scale: 1, opacity: 1, rotate: '0deg', offset: 0.45 }, { scale: 1.15, opacity: 0, rotate: '20deg' }], 700);
      climax(S, [themeColor('info'), themeColor('success')]);
      rings.forEach((r) => void fling(r, [{ scale: 1, opacity: 1 }, { scale: '2.6 0.2', opacity: 0 }], 320));
      await wait(380);
      if (cut) await playCutIn(cardEl, opts, kind);
      await heroReveal(cardEl, S, kind, opts, end);
      break;
    }

    case 'xyz': {
      const end = cinema(S);
      const gal = put(S, '<div class="fx-galaxy"></div>', `--s:${measuredLength(B * 1.3)}`);
      const spin = playOnDocument(gal, [{ rotate: '0deg' }, { rotate: '360deg' }], { duration: T(1800), iterations: Infinity });
      void play(gal, [{ scale: 0, opacity: 0 }, { scale: 1, opacity: 1 }], 420, { fill: 'forwards' });
      // cánh tay xoắn bằng hạt vàng hút vào tâm
      const emit = setInterval(() => {
        const ang = (performance.now() / T(500)) % (Math.PI * 2);
        for (const k of [0, Math.PI]) {
          particles({ x: S.x + Math.cos(ang + k) * B * 0.55, y: S.y + Math.sin(ang + k) * B * 0.32 }, { n: 6, colors: [themeColor('warning'), themeColor('warning'), themeColor('opponent')], to: S, life: 0.7, size: 2.6, shape: 'star' });
        }
      }, 45);
      const R = B * 0.3;
      const orbs = (mats.length ? mats : [null, null]).map((m, i, arr) => {
        const a = m ? center(m) : { x: S.x + (i ? R * 2 : -R * 2), y: S.y + R };
        if (m) dissolve([m], 'fade', 300);
        const o = put(a, '<div class="fx-orb"></div>', `--s:${measuredLength(B * 0.07)};--c:${i % 2 ? themeColor('opponent') : themeColor('warning')}`);
        const phase = (i / arr.length) * Math.PI * 2;
        const kf: Keyframe[] = [{ translate: '0 0' }];
        for (let k = 0; k <= 14; k++) {
          const ang = phase + (k / 14) * Math.PI * 3, rr = R * (1 - (k / 14) * 0.35);
          kf.push({ translate: `${measuredLength(S.x + Math.cos(ang) * rr - a.x)} ${measuredLength(S.y + Math.sin(ang) * rr * 0.5 - a.y)}` });
        }
        kf.push({ translate: `${measuredLength(S.x - a.x)} ${measuredLength(S.y - a.y)}`, scale: 0.3 });
        return fling(o, kf, 1300, { delay: 150 + i * 90, easing: motionEase('enter'), whole: true });
      });
      await Promise.all(orbs);
      clearInterval(emit);
      await play(gal, [{ scale: 1 }, { scale: 0.25 }], 260, { fill: 'forwards', easing: motionEase('exit') });
      void fling(put({ x: S.x, y: S.y + B * 0.08 }, '<div class="fx-erupt"></div>', `--w:${measuredLength(B * 0.4)};--h:${measuredLength(B * 1)};--c:var(--md-color-success)`),
        [{ scale: '0.3 0', opacity: 1, transformOrigin: '0 0' }, { scale: '1 1', opacity: 1, offset: 0.4 }, { scale: '0.4 1.1', opacity: 0 }], 700);
      climax(S, [themeColor('warning'), themeColor('success'), themeColor('opponent')]);
      await fling(gal, [{ scale: 0.25, opacity: 1 }, { scale: 1.6, opacity: 0 }], 260);
      spin.cancel();
      if (cut) await playCutIn(cardEl, opts, kind);
      await heroReveal(cardEl, S, kind, opts, end);
      // nguyên liệu Xyz quay quanh lá rồi chui vào (trang trí, không chờ)
      const count = Math.max(1, mats.length);
      for (let i = 0; i < count; i++) {
        const o = put(p, '<div class="fx-orb"></div>', `--s:${measuredLength(u * 0.3)};--c:var(--md-color-warning)`);
        const kf: Keyframe[] = [];
        for (let k = 0; k <= 10; k++) { const ang = (i / count) * Math.PI * 2 + (k / 10) * Math.PI * 2; const rr = u * 0.8 * (1 - k / 14); kf.push({ translate: `${measuredLength(Math.cos(ang) * rr)} ${measuredLength(Math.sin(ang) * rr * 0.5)}`, opacity: k === 10 ? 0 : 1 }); }
        void fling(o, kf, 800, { easing: motionEase('linear') });
      }
      break;
    }

    case 'pendulum': {
      const end = cinema(S);
      const sx = [innerWidth * 0.2, innerWidth * 0.8];
      const pcols = [themeColor('success'), themeColor('danger')];
      const hw = Math.round(Math.min(170, Math.max(80, B * 0.2)));
      const pils = sx.map((x, i) => {
        const el = put({ x, y: innerHeight }, '<div class="fx-pillar"></div>', `--w:${measuredLength(hw * 1.5)};--h:${measuredLength(innerHeight * 1.05)};--c:${pcols[i]}`);
        void play(el, [{ scale: '1 0', opacity: 0 }, { scale: '1 1', opacity: 0.6 }], 380, { delay: i * 120, fill: 'forwards' });
        return el;
      });
      // hai lá Scale đứng to trong cột sáng, số Scale lớn bên dưới
      const bigs = sx.map((x, i) => {
        const src = opts.scales?.[i];
        const val = src?.querySelector('.mc-scale')?.textContent?.replace(/\D/g, '') ?? '';
        const el = put({ x, y: S.y }, `<div class="fx-scale-big"><b>${val}</b></div>`, `--hw:${measuredLength(hw)};--c:${pcols[i]};--fs:${measuredLength(Math.round(hw * 0.55))}`);
        if (src) { const c = bigCard(src); el.firstElementChild!.prepend(c); src.style.opacity = '0'; }
        void play(el, [{ translate: `${i ? 40 : -40}vw 0`, opacity: 0 }, { translate: '0 0', opacity: 1 }], 380, { delay: 140 + i * 120, fill: 'forwards', easing: motionEase('enter') });
        return el;
      });
      await wait(640);
      // vạch đỏ nối hai Scale + con lắc đung đưa
      const beam = put({ x: S.x, y: S.y }, '<div class="fx-slash"></div>', `--w:${measuredLength(sx[1]! - sx[0]!)};--c:var(--md-color-danger)`);
      void play(beam, [{ scale: '0 1' }, { scale: '1 1' }], 260, { fill: 'forwards' });
      const pivot = { x: S.x, y: Math.max(20, S.y - B * 0.5) };
      const len = B * 0.34;
      const pend = put(pivot, '<div class="fx-arm"></div><div class="fx-bob"></div>', `--len:${measuredLength(len)}`);
      await play(pend, [{ rotate: '-55deg', opacity: 0 }, { rotate: '45deg', opacity: 1, offset: 0.3 }, { rotate: '-32deg', offset: 0.6 }, { rotate: '18deg', offset: 0.85 }, { rotate: '0deg' }], 1000, { easing: 'ease-in-out' });
      const src = { x: pivot.x, y: pivot.y + len };
      const portal = put(src, '<div class="fx-portal"></div>', `--s:${measuredLength(Math.min(innerWidth * 0.6, B * 0.7))}`);
      void fling(pend, [{ opacity: 1 }, { opacity: 0 }], 200);
      await play(portal, [{ scale: 0, opacity: 0 }, { scale: 1, opacity: 1 }], 340, { fill: 'forwards', easing: motionEase('enter') });
      particles({ x: S.x, y: innerHeight }, { n: 80, colors: [themeColor('danger'), themeColor('warning'), themeColor('success'), themeColor('info'), themeColor('opponent'), themeColor('text')], speed: B * 1.1, angle: -Math.PI / 2, spread: 1.1, life: 0.9, shape: 'spark', size: 4 });
      whiteout(260); deepFry();
      if (cut) await playCutIn(cardEl, opts, kind);
      void end();
      for (const el of [...pils, ...bigs, beam]) void fling(el, [{ opacity: 0 }], 300);
      opts.scales?.forEach((s) => (s.style.opacity = ''));
      await Promise.all(targets.map(async (t, i) => {
        await orbTo(src, center(t), i % 2 ? themeColor('danger') : themeColor('success'), B * 0.06, 320, i * 100);
        await land(t, 1.3, 'arrive');
      }));
      void fling(portal, [{ opacity: 1 }, { scale: '1.4 0', opacity: 0 }], 300);
      break;
    }

    case 'link': {
      const end = cinema(S);
      const ORDER: LinkArrow[] = ['t', 'tr', 'r', 'br', 'b', 'bl', 'l', 'tl'];
      const ANG: Record<LinkArrow, number> = { t: 0, tr: 45, r: 90, br: 135, b: 180, bl: 225, l: 270, tl: 315 };
      const s = B * 0.55;
      const arrows = opts.linkArrows ?? opts.card?.linkArrows ?? ORDER.filter((_, i) => i % 2 === 0).slice(0, Math.max(1, mats.length));
      const gate = put(S, `<div class="fx-gate"><i></i>${ORDER.map((d) => `<b data-d="${d}" style="--r:${ANG[d]}deg"></b>`).join('')}</div>`, `--s:${measuredLength(s)}`);
      await play(gate, [{ scale: 0, rotate: '-90deg', opacity: 0 }, { scale: 1, rotate: '0deg', opacity: 1 }], 420, { fill: 'forwards', easing: motionEase('enter') });
      const steps = Math.max(arrows.length, mats.length);
      for (let i = 0; i < steps; i++) {
        const d = arrows[i % arrows.length]!;
        const rad = ((ANG[d] - 90) * Math.PI) / 180;
        const tip = { x: S.x + Math.cos(rad) * s * 0.4, y: S.y + Math.sin(rad) * s * 0.4 };
        const m = mats[i];
        if (m) {
          const a = center(m), g = ghost(m);
          m.style.opacity = '0';
          await fling(g, [{ translate: '0 0', filter: 'brightness(1)' }, { translate: `${measuredLength(tip.x - a.x)} ${measuredLength(tip.y - a.y)}`, scale: 0.5, opacity: 0.3, filter: 'brightness(3) hue-rotate(160deg)' }], 320, { easing: motionEase('enter') });
        } else await wait(160);
        gate.querySelector(`b[data-d="${d}"]`)?.classList.add('is-on');
        void flash(tip, s * 0.4, themeColor('danger'), 260);
        particles(tip, { n: 18, colors: [themeColor('danger'), themeColor('text')], speed: 260, shape: 'spark', life: 0.45, size: 3 });
      }
      await wait(200);
      const hud = put(S, '<div class="fx-hud"></div>', `--s:${measuredLength(B * 1.1)};--c:var(--md-color-info)`);
      void fling(hud, [{ scale: 0.4, opacity: 0, rotate: '45deg' }, { scale: 1, opacity: 1, rotate: '0deg', offset: 0.45 }, { scale: 1.15, opacity: 0 }], 650);
      climax(S, [themeColor('info'), themeColor('info')]);
      await fling(gate, [{ scale: 1, opacity: 1 }, { scale: 1.6, opacity: 0 }], 260);
      if (cut) await playCutIn(cardEl, opts, kind);
      await heroReveal(cardEl, S, kind, opts, end);
      break;
    }
  }
  memeText(p, MEME.summon, cut ? 60 : 44);
  } finally {
    unCatch();
    for (const t of targets) t.style.opacity = '';
  }
});

// ---------------------------------------------------------------- splash quái ace

/**
 * Splash toàn màn hình cho quái mạnh (cấp ≥ 7 / Extra Deck): nền màu cơ chế, lá lớn giữa màn,
 * thanh tên + sao + ATK/DEF ở dưới. Tự gọi trong playSummonFx; gọi riêng được (ví dụ khi ace tấn công).
 */
export const playCutIn = top(async (cardEl: HTMLElement, opts: Pick<SummonFxOpts, 'card' | 'name'> = {}, kind: SummonKind | string = 'special'): Promise<void> => {
  if (!cfg.enabled || reduced()) return;
  const unCatch = skipCatcher();
  const k = (kind in KIND_COLOR ? kind : 'special') as SummonKind;
  const [c, c2] = KIND_COLOR[k];
  const cd = opts.card;
  const lv = cd?.level ?? cd?.rank ?? levelOf(cardEl);
  const stars = cd?.monsterType === 'link' ? `LINK-${cd.linkRating ?? '?'}` : cd?.monsterType === 'xyz' ? `HẠNG ${cd.rank ?? lv}` : lv ? '★'.repeat(Math.min(12, lv)) : '';
  const stats = cd?.atk != null ? `ATK ${cd.atk}${cd.monsterType === 'link' ? '' : ` / DEF ${cd.def ?? '?'}`}` : '';
  const hw = Math.round(Math.min(innerWidth * 0.62, innerHeight * 0.56 * (59 / 86), 360));
  const wrap = document.createElement('div');
  wrap.className = 'fx-splash';
  wrap.style.cssText = `--c:${c};--c2:${c2}`;
  wrap.innerHTML = `<div class="fx-splash-pat"></div><div class="fx-splash-art" style="--hw:${measuredLength(hw)};width:0;height:0"></div>
    <div class="fx-splash-plate"><span class="k">TRIỆU HỒI ${KIND_LABEL[k]}</span><span class="n"></span><span class="s">${stars}</span><span class="s">${stats}</span></div>`;
  wrap.querySelector('.n')!.textContent = nameOf(cardEl, opts);
  const art = wrap.querySelector<HTMLElement>('.fx-splash-art')!;
  art.append(bigCard(cardEl, cd));
  layer().append(wrap);
  const [pat, , plate] = Array.from(wrap.children) as HTMLElement[];
  const drift = playOnDocument(pat!, [{ translate: '0 0' }, { translate: '-80px 0' }], { duration: T(1800), iterations: Infinity });
  whiteout(240);
  void play(wrap, [{ opacity: 0 }, { opacity: 1 }], 140);
  void play(art, [{ scale: 1.4, filter: 'brightness(3)' }, { scale: 1, filter: 'brightness(1)', offset: 0.22 }, { scale: 1.07, filter: 'brightness(1)' }], 1600, { easing: motionEase('enter') });
  void play(plate!, [{ clipPath: 'inset(0 50%)', opacity: 0 }, { clipPath: 'inset(0 0)', opacity: 1 }], 320, { delay: 260 });
  particles({ x: innerWidth / 2, y: innerHeight * 0.42 }, { n: 60, colors: [c, themeColor('text')], speed: BIG() * 0.9, shape: 'star', life: 1, size: 4 });
  shake(0.7); deepFry();
  if (cfg.meme) { const r = art.getBoundingClientRect(); shades({ x: r.left, y: r.top - hw * 0.35 }, hw * 0.5); }
  await wait(1100);
  await play(wrap, [{ opacity: 1 }, { opacity: 0 }], 220);
  drift.cancel();
  wrap.remove();
  unCatch();
});

// ---------------------------------------------------------------- lật, kích hoạt

/**
 * Lật lá. `reveal()` được gọi ở giữa (lá đang nghiêng 90°): UI đổi lá úp sang lá ngửa.
 * Nếu reveal trả phần tử mới (đã thay vào DOM) thì nửa sau diễn trên phần tử đó. Trả về phần tử cuối.
 */
export const playFlipFx = top(async (cardEl: HTMLElement, opts: { reveal?: () => HTMLElement | void } = {}): Promise<HTMLElement> => {
  if (!cfg.enabled || reduced()) return opts.reveal?.() || cardEl;
  const a1 = playOnDocument(cardEl, [{ rotate: 'y 0deg', scale: 1 }, { rotate: 'y 90deg', scale: 1.25 }], { duration: T(200), easing: motionEase('exit'), fill: 'forwards' });
  live.add(a1);
  await a1.finished.catch(() => undefined);
  const next = opts.reveal?.() || cardEl;
  const a2 = play(next, [{ rotate: 'y -90deg', scale: 1.25, filter: 'brightness(2)' }, { rotate: 'y 0deg', scale: 1, filter: 'brightness(1)' }], 260, { easing: motionEase('enter'), fill: 'backwards' });
  a1.cancel(); live.delete(a1);
  const p = center(next);
  particles(p, { n: 14, colors: [themeColor('text'), themeColor('warning')], speed: 180, life: 0.45, shape: 'star' });
  await a2;
  void flash(p, unit(next) * 1.6, themeColor('text'), 260);
  return next;
});

export type ActivateType = 'spell' | 'quickplay' | 'trap' | 'counter' | 'monster';
const ACT_COLOR: Record<ActivateType, string> = { spell: themeColor('success'), quickplay: themeColor('success'), trap: themeColor('danger'), counter: themeColor('danger'), monster: themeColor('warning') };

/** Kích hoạt Phép/Bẫy hoặc hiệu ứng quái. Giữ nguyên màu bản in và đặt các tia bên ngoài lá. */
export const playActivateFx = top(async (cardEl: HTMLElement, opts: { type?: ActivateType } = {}): Promise<void> => {
  if (!cfg.enabled) return;
  const c = ACT_COLOR[opts.type ?? (/mc--trap/.test(cardEl.className) ? 'trap' : /mc--spell/.test(cardEl.className) ? 'spell' : 'monster')];
  const r = cardEl.getBoundingClientRect(), p = center(cardEl), u = unit(cardEl);
  if (reduced()) { await play(cardEl, [{ outline: `3px solid ${c}` }, { outline: `3px solid ${c}` }], 400, { fill: 'none', easing: motionEase('linear') }); return; }
  pace = 1.3;
  const K = 1.9, up = -u * 0.45;
  const lp = { x: p.x, y: p.y + up };
  const lift = play(cardEl, [
    { scale: 1, translate: '0 0', zIndex: 5 },
    { scale: K * 1.06, translate: `0 ${measuredLength(up)}`, zIndex: 5, offset: 0.2 },
    { scale: K, translate: `0 ${measuredLength(up)}`, zIndex: 5, offset: 0.3 },
    { scale: K, translate: `0 ${measuredLength(up)}`, zIndex: 5, offset: 0.78 },
    { scale: 1, translate: '0 0', zIndex: 5 }], 1000, { fill: 'none', easing: motionEase('enter') });
  const size = Math.hypot(r.width, r.height) * K * 1.6;
  const rays = put(lp, '<div class="fx-rays-s fx-rays-edge"></div>', `--s:${measuredLength(size)};--c:${c}`);
  void fling(rays, [{ opacity: 0, rotate: '0deg' }, { opacity: .8, rotate: '22deg', offset: .3 }, { scale: 1.1, opacity: 0, rotate: '48deg' }], 950);
  await wait(200);
  memeText(lp, MEME.activate);
  await lift;
});

// ---------------------------------------------------------------- chain

interface Badge { link: number; el: HTMLElement; s: number; card: HTMLElement; line?: HTMLElement }
let badges: Badge[] = [];
const ptOf = (el: HTMLElement): Pt => ({ x: parseFloat(getComputedStyle(el).left), y: parseFloat(getComputedStyle(el).top) });

/**
 * Thêm một link vào chain: huy hiệu số link đập xuống lá kèm nhãn "CHAIN n", xích chạy nối từ link trước.
 * `waiting: true` cho huy hiệu nhấp nháy (đang chờ đối phương phản hồi). Huy hiệu sống tới khi giải.
 */
export const playChainFx = top(async (cardEl: HTMLElement, link: number, opts: { waiting?: boolean } = {}): Promise<void> => {
  const p = center(cardEl), u = unit(cardEl);
  const s = Math.max(24, u * 0.7); // lá nhỏ trên điện thoại: huy hiệu không được che kín lá
  const prev = badges[badges.length - 1];
  const el = put(p, `<div class="fx-chain"><i></i><b>${link}</b></div>`, `--s:${measuredLength(s)}`);
  let line: HTMLElement | undefined;
  if (prev) {
    const q = ptOf(prev.el);
    const len = Math.hypot(p.x - q.x, p.y - q.y);
    line = put(q, '<div class="fx-link-line"></div>', `--len:${measuredLength(len)};rotate:${Math.atan2(p.y - q.y, p.x - q.x)}rad`);
    layer().insertBefore(line, badges[0]!.el); // xích nằm dưới mọi huy hiệu
  }
  badges.push({ link, el, s, card: cardEl, line });
  badges.forEach((b) => b.el.firstElementChild!.classList.toggle('is-waiting', !!opts.waiting && b.el === el));
  if (!cfg.enabled || reduced()) return;
  if (line) void play(line, [{ scale: '0 1' }, { scale: '1 1' }], 300, { easing: motionEase('enter') });
  // nhãn bên cạnh, quay vào trong màn hình
  const left = p.x > innerWidth * 0.62;
  const tag = put({ x: p.x + (left ? -1 : 1) * (s * 0.55 + 4), y: p.y }, `<div class="fx-chain-tag${left ? ' is-left' : ''}">CHAIN ${link}</div>`, `--fs:${measuredLength(Math.max(13, s * 0.4))}`);
  void fling(tag, [{ opacity: 0, translate: `${measuredLength(left ? 24 : -24)} 0` }, { opacity: 1, translate: '0 0', offset: 0.22 }, { opacity: 1, translate: '0 0', offset: 0.82 }, { opacity: 0, translate: '0 0' }], 1150);
  memeText(p, MEME.chain, 36);
  void play(cardEl, [{ translate: '0 0' }, { translate: `0 ${measuredLength(-u * 0.06)}`, offset: 0.55 }, { translate: '0 0' }], 420, { fill: 'none' });
  await play(el, [
    { scale: 3.2, opacity: 0, rotate: '-120deg' },
    { scale: 0.8, opacity: 1, rotate: '0deg', offset: 0.55, easing: motionEase('enter') },
    { scale: 1.1, opacity: 1, rotate: '0deg', offset: 0.78 },
    { scale: 1, opacity: 1, rotate: '0deg' },
  ], 440, { easing: motionEase('enter') });
  ring(p, s * 2.8, themeColor('warning'), 460);
  void flash(p, s * 2.2, themeColor('warning'), 280);
  particles(p, { n: 18, colors: [themeColor('warning'), themeColor('text'), themeColor('warning')], speed: 260, shape: 'spark', life: 0.4 });
});

/** Giải một link (gọi từ link cao nhất xuống): huy hiệu đập sáng, sóng chạy vào lá, rồi vỡ. */
export const playChainResolveFx = top(async (link: number): Promise<void> => {
  const i = badges.findIndex((b) => b.link === link);
  if (i < 0) return;
  const [b] = badges.splice(i, 1);
  if (!b) return;
  // xích của link sau (nối vào huy hiệu này) cũng biến mất
  const after = badges.find((x) => x.link === link + 1);
  const lines = [b.line, after?.line].filter((x): x is HTMLElement => !!x);
  if (after) after.line = undefined;
  if (!cfg.enabled || reduced()) { b.el.remove(); lines.forEach((l) => l.remove()); return; }
  const p = ptOf(b.el);
  await play(b.el, [{ scale: 1, filter: 'brightness(1)' }, { scale: 0.86, filter: 'brightness(1.2)', offset: 0.35 }, { scale: 1.4, filter: 'brightness(2.4)' }], 260, { easing: motionEase('exit') });
  if (b.card.isConnected) {
    const q = center(b.card), u = unit(b.card);
    ring(q, u * 2.4, themeColor('text'), 420);
    void play(b.card, [{ filter: 'brightness(1)' }, { filter: 'brightness(2.2)', offset: 0.3 }, { filter: 'brightness(1)' }], 420, { fill: 'none' });
  }
  particles(p, { n: 30, colors: [themeColor('warning'), themeColor('text'), themeColor('raised')], speed: 340, gravity: 600, life: 0.65, size: 3.5 });
  void flash(p, b.s * 2.6, themeColor('warning'), 300);
  for (const l of lines) void fling(l, [{ opacity: 1, scale: '1 1' }, { opacity: 0, scale: '1 0' }], 240);
  await fling(b.el, [{ scale: 1.4, opacity: 1 }, { scale: 2.1, opacity: 0 }], 220, { easing: motionEase('enter') });
});

export function clearChainFx(): void {
  for (const b of badges) { b.el.remove(); b.line?.remove(); }
  badges = [];
}

// ---------------------------------------------------------------- chiến đấu

function vignette(c: string, k: number, ms = 700): void {
  if (reduced()) return;
  const el = document.createElement('div');
  el.className = 'fx-vignette';
  el.style.setProperty('--c', c);
  layer().append(el);
  void fling(el, [{ opacity: 0 }, { opacity: k, offset: 0.15 }, { opacity: 0 }], ms, { easing: motionEase('enter') });
}

/**
 * Tấn công theo nhịp Master Duel: ngắm (vạch + tâm ngắm trên mục tiêu), quái nhấc lên quay mặt về mục tiêu,
 * lùi lấy đà, lao tới, khựng lại lúc va chạm (hit-stop), nổ va chạm + chém chữ X, mục tiêu bật lùi, quay về.
 * `target`: lá quái, hoặc khung LP / avatar khi tấn công trực tiếp; `null` thì lao về mép màn.
 * shortcut: vector tính theo toạ độ màn hình còn sân Trận đấu nghiêng 3D, nên quãng lao hơi lệch; đủ dùng.
 */
export const playAttackFx = top(async (attacker: HTMLElement, target: HTMLElement | null, opts: { direct?: boolean } = {}): Promise<void> => {
  if (!cfg.enabled) return;
  const a = center(attacker), u = unit(attacker);
  const b = target ? center(target) : { x: innerWidth / 2, y: a.y < innerHeight / 2 ? innerHeight * 0.9 : innerHeight * 0.08 };
  const direct = opts.direct ?? !target;
  pace = 1.3; // ~0,9 s cả cú: ngắm nhanh, lao dứt khoát
  const col = direct ? themeColor('danger') : themeColor('warning');
  if (reduced()) { if (target) await play(target, [{ outline: `3px solid ${col}` }, { outline: `3px solid ${col}` }], 300, { fill: 'none' }); return; }
  const vx = b.x - a.x, vy = b.y - a.y, dist = Math.hypot(vx, vy), ang = Math.atan2(vy, vx);
  const ux = vx / (dist || 1), uy = vy / (dist || 1);
  // quay đầu lá về phía mục tiêu, tối đa 35°
  const face = (ang * 180) / Math.PI - (vy < 0 ? -90 : 90);
  const tilt = Math.max(-35, Math.min(35, ((face + 540) % 360) - 180));

  // 1. ngắm
  void fling(put(a, '<div class="fx-aim"></div>', `--len:${measuredLength(dist)};--c:${col};rotate:${ang}rad`),
    [{ scale: '0 1', opacity: 1 }, { scale: '1 1', opacity: 1, offset: 0.4 }, { scale: '1 1', opacity: 0.8, offset: 0.8 }, { scale: '1 1', opacity: 0 }], 760);
  void fling(put(b, '<div class="fx-reticle"></div>', `--s:${measuredLength(Math.max(56, u * 1.9))};--c:${col}`),
    [{ scale: 2.4, opacity: 0, rotate: '-90deg' }, { scale: 1, opacity: 1, rotate: '0deg', offset: 0.35 }, { scale: 1, opacity: 1, rotate: '30deg', offset: 0.8 }, { scale: 0.5, opacity: 0, rotate: '60deg' }], 860);

  // 2. lao: nhấc + quay, lùi lấy đà, lao. Tách hai đoạn và chờ đoạn đầu xong (không dùng hẹn giờ)
  //    để va chạm luôn khớp đúng khung hình lá chạm mục tiêu, kể cả khi máy chậm làm lệch setTimeout.
  // dừng khi mép lá chạm mục tiêu (lá đứng: theo chiều cao khi lao dọc, chiều rộng khi lao ngang)
  const ar = attacker.getBoundingClientRect();
  const reach = Math.max(0, dist - (Math.abs(uy) * ar.height + Math.abs(ux) * ar.width) * 1.05);
  const at = `${measuredLength(ux * reach)} ${measuredLength(uy * reach)}`;
  const z = { zIndex: 20 };
  const go = playOnDocument(attacker, [
    { translate: '0 0', scale: 1, rotate: '0deg', ...z, easing: motionEase('enter') },
    { translate: `0 ${measuredLength(-u * 0.18)}`, scale: 1.3, rotate: `${tilt}deg`, ...z, offset: 0.48, easing: motionEase('enter') },
    { translate: `${measuredLength(-ux * u * 0.3)} ${measuredLength(-uy * u * 0.3 - u * 0.18)}`, scale: 1.34, rotate: `${tilt}deg`, ...z, offset: 0.8, easing: motionEase('enter') },
    { translate: at, scale: 1.22, rotate: `${tilt}deg`, ...z },
  ], { duration: T(575), fill: 'forwards' });
  live.add(go);
  await go.finished.catch(() => undefined);
  const back = play(attacker, [
    { translate: at, scale: 1.22, rotate: `${tilt}deg`, ...z },
    { translate: at, scale: 1.22, rotate: `${tilt}deg`, ...z, offset: 0.2, easing: motionEase('enter') },
    { translate: '0 0', scale: 1, rotate: '0deg', ...z },
  ], 575, { fill: 'none' });
  go.cancel(); live.delete(go);

  // 3. va chạm
  const B = BIG();
  void fling(put(b, '<div class="fx-impact"></div>', `--s:${measuredLength(Math.max(u * 3.4, B * 0.34))};--c:${col}`),
    [{ scale: 0.25, opacity: 1, rotate: '0deg' }, { scale: 1, opacity: 1, rotate: '12deg', offset: 0.35 }, { scale: 1.25, opacity: 0, rotate: '20deg' }], 380);
  const sw = Math.max(u * 4, B * 0.42);
  for (const [k, d] of [[45, 0], [-45, 70]] as const) {
    void fling(put(b, '<div class="fx-slash"></div>', `--w:${measuredLength(sw)};--c:${col};rotate:${(ang * 180) / Math.PI + k}deg`),
      [{ scale: '0 1', opacity: 1 }, { scale: '1 1', opacity: 1, offset: 0.4 }, { scale: '1.15 0.15', opacity: 0 }], 320, { delay: d });
  }
  ring(b, Math.max(u * 4.5, B * 0.5), themeColor('text'), 520);
  void flash(b, Math.max(u * 2.2, B * 0.22), col, 300);
  if (direct) { whiteout(200); vignette(themeColor('danger'), 0.8, 800); }
  bump(b, direct ? 0.045 : 0.03);
  particles(b, { n: 70, colors: [themeColor('text'), themeColor('warning'), col], speed: 680, shape: 'spark', life: 0.5, angle: ang, spread: 1.8 });
  particles(b, { n: 24, colors: [themeColor('warning'), themeColor('text')], speed: 260, life: 0.8, gravity: 700, size: 3 });
  if (target) void play(target, [
    { translate: '0 0', filter: 'brightness(3) saturate(0)' },
    { translate: `${measuredLength(ux * u * 0.22)} ${measuredLength(uy * u * 0.22)}`, filter: 'brightness(1.6) sepia(1) hue-rotate(-40deg) saturate(4)', offset: 0.25 },
    { translate: `${measuredLength(-ux * u * 0.04)} ${measuredLength(-uy * u * 0.04)}`, filter: 'brightness(1)', offset: 0.7 },
    { translate: '0 0' }], 420, { fill: 'none' });
  shake(direct ? 1.7 : 1.2);
  memeText(b, MEME.attack);
  await back;
});

/**
 * Sát thương / hồi LP. amount < 0 là mất LP. Có `valueEl` + `from` + `to` thì số chạy và đặt số cuối.
 * Số đập xuống khung LP, viền màn hình đỏ (xanh khi hồi) đậm theo lượng, mảnh vụn rơi khỏi khung.
 */
export const playDamageFx = top(async (lpEl: HTMLElement, amount: number, opts: { valueEl?: HTMLElement; from?: number; to?: number } = {}): Promise<void> => {
  const setFinal = () => { if (opts.valueEl && opts.to != null) opts.valueEl.textContent = String(opts.to); };
  if (!cfg.enabled) { setFinal(); return; }
  const heal = amount > 0;
  const r = lpEl.getBoundingClientRect(), p = center(lpEl);
  const mag = Math.min(1, Math.abs(amount) / 3000);
  const label = `${heal ? '+' : '−'}${Math.abs(amount)}`;
  const big = !heal && amount <= -2000 && cfg.meme;
  const fs = Math.round(Math.min(BIG() * 0.14, 46 + mag * 38));
  // số nổi phía trên khung (khung ở nửa trên màn thì nổi phía dưới)
  const above = p.y > innerHeight * 0.3;
  const tp = { x: Math.min(innerWidth - fs * 2, Math.max(fs * 2, p.x)), y: above ? r.top - fs * 0.7 : r.bottom + fs * 0.7 };
  const txt = put(tp, `<div class="fx-text ${heal ? 'fx-heal' : 'fx-dmg'}">${big ? `${label}<br><small style="font:var(--md-font-caption)">EMOTIONAL DAMAGE</small>` : label}</div>`, `--fs:${measuredLength(fs)};text-align:center`);
  if (reduced()) { setFinal(); await fling(txt, [{ opacity: 0 }, { opacity: 1, offset: 0.2 }, { opacity: 1, offset: 0.8 }, { opacity: 0 }], 900, { easing: motionEase('linear') }); return; }
  const col = heal ? themeColor('success') : themeColor('danger');
  const drift = -1; // số luôn bay lên
  void fling(txt, heal
    ? [{ scale: 0.6, opacity: 0, translate: `0 ${measuredLength(-drift * 16)}` }, { scale: 1.1, opacity: 1, translate: '0 0', offset: 0.2 }, { scale: 1, opacity: 1, translate: `0 ${measuredLength(drift * 18)}`, offset: 0.8 }, { scale: 1, opacity: 0, translate: `0 ${measuredLength(drift * 30)}` }]
    : [{ scale: 2.6, opacity: 0, translate: `0 ${measuredLength(drift * 30)}` }, { scale: 0.88, opacity: 1, translate: '0 0', offset: 0.14, easing: motionEase('enter') }, { scale: 1, opacity: 1, translate: '0 0', offset: 0.26 },
      { scale: 1, opacity: 1, translate: `0 ${measuredLength(drift * 16)}`, offset: 0.8 }, { scale: 1, opacity: 0, translate: `0 ${measuredLength(drift * 30)}` }], 1350);
  vignette(heal ? themeColor('success') : themeColor('danger'), heal ? 0.35 : 0.3 + mag * 0.55, heal ? 900 : 650 + mag * 300);
  void play(lpEl, [
    { translate: '0 0', scale: 1, filter: 'none' },
    { translate: heal ? '0 0' : `${measuredLength(-6 - mag * 6)} 0`, scale: heal ? 1.08 : 1.06, filter: `drop-shadow(0 0 12px ${col}) brightness(1.5)`, offset: 0.12 },
    { translate: heal ? '0 0' : `${measuredLength(5 + mag * 5)} 0`, scale: 1.03, offset: 0.26 },
    { translate: heal ? '0 0' : '-3px 0', scale: 1, offset: 0.42 },
    { translate: '0 0', scale: 1, filter: 'none' }], 760, { fill: 'none' });
  if (!heal) {
    void flash(p, Math.max(r.width, r.height) * 1.8, col, 320, 100);
    shake(0.5 + mag * 1.4);
    particles(tp, { n: 14 + Math.round(mag * 26), colors: [themeColor('danger'), themeColor('warning'), themeColor('text')], speed: 260, gravity: 900, life: 0.8, size: 3.5, angle: -Math.PI / 2, spread: 2.4 });
    if (cfg.meme && !big) memeText(p, MEME.damage, 34);
  } else {
    ring(p, Math.max(r.width, r.height) * 1.6, col, 600);
    particles(p, { n: 22, colors: [themeColor('success'), themeColor('text')], speed: 120, angle: -Math.PI / 2, spread: 1.4, life: 0.9, shape: 'star' });
  }
  if (opts.valueEl && opts.from != null && opts.to != null) {
    const { valueEl, from, to } = opts, dur = T(900), t0 = performance.now();
    if (skipping || !dur) { setFinal(); return; }
    void play(valueEl, [{ color: col, scale: 1.25 }, { color: col, scale: 1.1, offset: 0.7 }, { scale: 1 }], 900, { fill: 'none' });
    await new Promise<void>((res) => {
      const step = (now: number) => {
        const k = skipping ? 1 : Math.min(1, (now - t0) / dur);
        valueEl.textContent = String(Math.round(from + (to - from) * (1 - (1 - k) ** 3)));
        if (k < 1) requestAnimationFrame(step); else res();
      };
      requestAnimationFrame(step);
    });
  } else await wait(900);
});

/** Đường nứt toả từ một điểm lệch tâm, vẽ trên lá trước khi vỡ. */
function cracks(): string {
  const cx = 40 + Math.random() * 20, cy = 40 + Math.random() * 20;
  let d = '';
  for (let i = 0; i < 9; i++) {
    let a = (i / 9) * Math.PI * 2 + Math.random() * 0.4, x = cx, y = cy;
    d += `M${cx} ${cy}`;
    for (let k = 0; k < 4; k++) { a += (Math.random() - 0.5) * 0.7; x += Math.cos(a) * 18; y += Math.sin(a) * 18; d += `L${x.toFixed(1)} ${y.toFixed(1)}`; }
  }
  return `<svg class="fx-crack" viewBox="0 0 100 100" preserveAspectRatio="none"><path d="${d}"/></svg>`;
}

/** Mảnh tam giác từ lưới cols×rows có đỉnh trong bị xô lệch (trông như kính vỡ). */
function shardPolys(cols: number, rows: number): { poly: string; cx: number; cy: number }[] {
  const V: [number, number][][] = [];
  for (let j = 0; j <= rows; j++) {
    V.push([]);
    for (let i = 0; i <= cols; i++) {
      const edgeX = i === 0 || i === cols, edgeY = j === 0 || j === rows;
      V[j]!.push([(i / cols) * 100 + (edgeX ? 0 : (Math.random() - 0.5) * (60 / cols)), (j / rows) * 100 + (edgeY ? 0 : (Math.random() - 0.5) * (60 / rows))]);
    }
  }
  const out: { poly: string; cx: number; cy: number }[] = [];
  const tri = (...q: [number, number][]) => out.push({ poly: q.map(([x, y]) => `${x.toFixed(1)}% ${y.toFixed(1)}%`).join(','), cx: q.reduce((s, v) => s + v[0], 0) / 3, cy: q.reduce((s, v) => s + v[1], 0) / 3 });
  for (let j = 0; j < rows; j++) for (let i = 0; i < cols; i++) {
    const a = V[j]![i]!, b = V[j]![i + 1]!, c = V[j + 1]![i + 1]!, d = V[j + 1]![i]!;
    if ((i + j) % 2) { tri(a, b, d); tri(b, c, d); } else { tri(a, b, c); tri(a, c, d); }
  }
  return out;
}

/**
 * Phá huỷ: lá rung, nứt toả ra, rồi vỡ như kính (mảnh lật 3D, văng ra rồi rơi), khói tối + tàn lửa.
 * Lá gốc để opacity 0; UI vẽ lại (chuyển xuống Mộ) sau khi Promise xong.
 */
export const playDestroyFx = top(async (cardEl: HTMLElement): Promise<void> => {
  if (!cfg.enabled) { cardEl.style.opacity = '0'; return; }
  const p = center(cardEl), u = unit(cardEl), r = cardEl.getBoundingClientRect();
  if (reduced()) { await play(cardEl, [{ opacity: 1 }, { opacity: 0 }], 200, { fill: 'none' }); cardEl.style.opacity = '0'; return; }
  // Dựng sẵn mảnh (ẩn) ngay từ đầu: tạo hàng chục bản sao lá tốn một khung hình,
  // để nó rơi vào lúc lá đang rung thay vì đúng khoảnh khắc vỡ.
  const [cols, rows] = low() ? [2, 2] : matchMedia('(pointer: coarse)').matches ? [2, 3] : [3, 3];
  const shards = shardPolys(cols, rows).map(({ poly, cx, cy }) => {
    const g = ghost(cardEl);
    g.style.opacity = '0';
    (g.firstElementChild as HTMLElement).style.clipPath = `polygon(${poly})`;
    return { g, ox: (cx - 50) / 50, oy: (cy - 50) / 50 }; // -1..1 từ tâm lá
  });
  // 1. nứt
  const tf = getComputedStyle(cardEl).transform;
  const crack = put(p, cracks(), `--w:${measuredLength(cardEl.offsetWidth)};--h:${measuredLength(cardEl.offsetHeight)}`);
  (crack.firstElementChild as HTMLElement).style.transform = `translate(-50%,-50%) ${tf === 'none' ? '' : tf}`;
  // clip-path đặt trên phần tử con: anchor 0×0 mà cắt thì mất hết
  void play(crack.firstElementChild!, [{ opacity: 0, clipPath: 'circle(0% at 50% 50%)' }, { opacity: 1, clipPath: 'circle(80% at 50% 50%)' }], 220, { easing: motionEase('enter') });
  await play(cardEl, [
    { translate: '0 0', filter: 'brightness(1)' }, { translate: '-3px 1px', offset: 0.25 }, { translate: '3px -1px', offset: 0.5 },
    { translate: '-2px 0', filter: 'brightness(1.8)', offset: 0.75 }, { translate: '0 0', filter: 'brightness(3) saturate(0)' }], 260, { fill: 'none', easing: motionEase('linear') });
  crack.remove();
  // 2. vỡ. Không animate filter trên từng mảnh (mỗi mảnh phải vẽ lại mỗi khung); độ loé do flash phủ lên đảm nhận.
  cardEl.style.opacity = '0';
  const jobs = shards.map(({ g, ox, oy }) => {
    const dx = (ox * 1.1 + (Math.random() - 0.5) * 0.6) * u, dy = (oy * 1.1 + (Math.random() - 0.5) * 0.6) * u;
    const axis = `${(Math.random() - 0.5).toFixed(2)} ${(Math.random() - 0.5).toFixed(2)} 1`;
    const spin = (Math.random() - 0.5) * 540;
    return fling(g, [
      { translate: '0 0', rotate: `${axis} 0deg`, opacity: 1 },
      { translate: `${measuredLength(dx * 0.55)} ${measuredLength(dy * 0.55 - u * 0.1)}`, rotate: `${axis} ${spin * 0.3}deg`, opacity: 1, offset: 0.25, easing: motionEase('enter') },
      { translate: `${measuredLength(dx)} ${measuredLength(dy + u * 1.1)}`, rotate: `${axis} ${spin}deg`, opacity: 0 },
    ], 760 + Math.random() * 160, { easing: motionEase('enter') });
  });
  void flash(p, u * 2.6, themeColor('text'), 320);
  ring(p, u * 2.8, themeColor('warning'), 460);
  void fling(put(p, '<div class="fx-smoke"></div>', `--s:${measuredLength(Math.max(r.width, r.height) * 2.2)}`), [{ scale: 0.4, opacity: 0 }, { scale: 0.9, opacity: 0.85, offset: 0.25 }, { scale: 1.4, opacity: 0, translate: `0 ${measuredLength(-u * 0.4)}` }], 900);
  particles(p, { n: 40, colors: [themeColor('text'), themeColor('warning'), themeColor('warning')], speed: 360, gravity: 700, life: 0.7 });
  particles(p, { n: 16, colors: [themeColor('warning'), themeColor('warning')], speed: 70, life: 1.1, size: 2.5, angle: -Math.PI / 2, spread: 1.2, gravity: -60 });
  shake(0.8);
  memeText(p, MEME.destroy);
  await Promise.all(jobs);
});

/** Loại bỏ (banish): khe không gian tím mở sau lá, lá xoắn lại và bị hút vào, khe khép. Lá gốc để opacity 0. */
export const playBanishFx = top(async (cardEl: HTMLElement): Promise<void> => {
  if (!cfg.enabled) { cardEl.style.opacity = '0'; return; }
  const p = center(cardEl), u = unit(cardEl), r = cardEl.getBoundingClientRect();
  if (reduced()) { await play(cardEl, [{ opacity: 1 }, { opacity: 0 }], 200, { fill: 'none' }); cardEl.style.opacity = '0'; return; }
  const s = Math.max(r.width, r.height) * 1.9;
  const rift = put(p, '<div class="fx-rift"></div>', `--s:${measuredLength(s)}`);
  void fling(rift, [{ scale: '0 0.2', opacity: 0, rotate: '0deg' }, { scale: '1 1', opacity: 1, rotate: '40deg', offset: 0.3 }, { scale: '1 1', opacity: 1, rotate: '120deg', offset: 0.75 }, { scale: '0 0.1', opacity: 0, rotate: '160deg' }], 1050);
  const g = ghost(cardEl);
  cardEl.style.opacity = '0';
  particles(p, { n: 26, colors: [themeColor('opponent'), themeColor('opponent'), themeColor('text')], speed: 200, life: 0.6, size: 2.5, to: p });
  await wait(220);
  await fling(g, [
    { scale: 1, rotate: '0deg', opacity: 1, filter: 'brightness(1)' },
    { scale: 1.08, rotate: '-6deg', opacity: 1, filter: 'brightness(1.6) hue-rotate(40deg)', offset: 0.3 },
    { scale: 0.04, rotate: '200deg', opacity: 0.2, filter: 'brightness(3) hue-rotate(80deg)' },
  ], 620, { easing: motionEase('enter') });
  void flash(p, u * 1.8, themeColor('opponent'), 300);
  particles(p, { n: 20, colors: [themeColor('opponent'), themeColor('text')], speed: 260, shape: 'star', life: 0.45 });
  memeText(p, MEME.destroy);
  await wait(200);
});

/** Tháo nguyên liệu Xyz: quả cầu vàng bật ra khỏi lá, bay vòng rồi nổ tan. count = số nguyên liệu tháo. */
export const playDetachFx = top(async (hostEl: HTMLElement, opts: { count?: number } = {}): Promise<void> => {
  if (!cfg.enabled || reduced()) return;
  const p = center(hostEl), u = unit(hostEl), n = Math.max(1, opts.count ?? 1);
  void play(hostEl, [{ filter: 'brightness(1)' }, { filter: 'brightness(1.7)', offset: 0.3 }, { filter: 'brightness(1)' }], 500, { fill: 'none' });
  await Promise.all(Array.from({ length: n }, async (_, i) => {
    const side = i % 2 ? -1 : 1;
    const end = { x: p.x + side * u * 1.3, y: p.y - u * 0.9 - i * u * 0.2 };
    const o = put(p, '<div class="fx-orb"></div>', `--s:${measuredLength(u * 0.55)};--c:var(--md-color-warning)`);
    ring(p, u * 1.8, themeColor('warning'), 420, i * 120);
    await fling(o, [
      { translate: '0 0', scale: 0.4, opacity: 0 },
      { translate: `${measuredLength(side * u * 0.55)} ${measuredLength(u * 0.3)}`, scale: 1.1, opacity: 1, offset: 0.3 },
      { translate: `${measuredLength(end.x - p.x)} ${measuredLength(end.y - p.y)}`, scale: 1, opacity: 1 },
    ], 520, { delay: i * 120, whole: true, easing: motionEase('enter') });
    void flash(end, u * 1.1, themeColor('warning'), 260);
    particles(end, { n: 16, colors: [themeColor('warning'), themeColor('text'), themeColor('opponent')], speed: 220, shape: 'spark', life: 0.4 });
  }));
});

/**
 * Rút bài: mặt sau lá bay vòng cung từ Deck, lật giữa không trung rồi hiện lá thật trên tay.
 * UI thêm lá vào tay trước rồi gọi. `faceDown` (đối thủ rút): lá trên tay là mặt sau, chỉ bay không lật.
 * Nhiều lá lệch nhau 130 ms.
 */
export const playDrawFx = top(async (deckEl: HTMLElement, cards: HTMLElement | HTMLElement[], opts: { faceDown?: boolean } = {}): Promise<void> => {
  if (!cfg.enabled) return;
  const list = Array.isArray(cards) ? cards : [cards];
  const d = center(deckEl);
  if (reduced()) { await Promise.all(list.map((c) => play(c, [{ opacity: 0 }, { opacity: 1 }], 200, { fill: 'backwards' }))); return; }
  void play(deckEl, [{ scale: 1, filter: 'brightness(1)' }, { scale: 1.1, filter: 'brightness(1.6)', offset: 0.3 }, { scale: 1 }], 380 + list.length * 130, { fill: 'none' });
  const FLY = 440, FLIP = 220;
  await Promise.all(list.map(async (c, i) => {
    const t = center(c), r = c.getBoundingClientRect();
    const dx = t.x - d.x, dy = t.y - d.y;
    const lift = -Math.max(60, Math.abs(dy) * 0.35);
    const delay = i * 130;
    setTimeout(() => particles(d, { n: 8, colors: [themeColor('warning'), themeColor('text')], to: t, life: 0.42, size: 2 }), T(delay));
    if (opts.faceDown) {
      await play(c, [
        { translate: `${measuredLength(-dx)} ${measuredLength(-dy)}`, scale: 0.6, rotate: '-20deg', opacity: 0 },
        { translate: `${measuredLength(-dx * 0.5)} ${measuredLength(-dy * 0.5 + lift)}`, scale: 1.1, rotate: '-6deg', opacity: 1, offset: 0.55 },
        { translate: '0 0', scale: 1, rotate: '0deg', opacity: 1 },
      ], FLY, { delay, fill: 'backwards', easing: motionEase('enter') });
      return;
    }
    const back = put(d, '<div class="fx-back"></div>', `--w:${measuredLength(r.width)};--h:${measuredLength(r.height)}`);
    const inner = back.firstElementChild as HTMLElement;
    c.style.opacity = '0';
    void play(inner, [{ transform: 'translate(-50%,-50%) rotateY(0deg)' }, { transform: 'translate(-50%,-50%) rotateY(0deg)', offset: 0.65 }, { transform: 'translate(-50%,-50%) rotateY(90deg)' }], FLY, { delay, easing: motionEase('exit') });
    await fling(back, [
      { translate: '0 0', scale: 0.7, rotate: '-18deg', opacity: 0 },
      { translate: `${measuredLength(dx * 0.5)} ${measuredLength(dy * 0.5 + lift)}`, scale: 1.25, rotate: '-5deg', opacity: 1, offset: 0.55 },
      { translate: `${measuredLength(dx)} ${measuredLength(dy)}`, scale: 1, rotate: '0deg', opacity: 1 },
    ], FLY, { delay, easing: motionEase('enter') });
    c.style.opacity = '';
    particles(t, { n: 8, colors: [themeColor('text'), themeColor('warning')], speed: 120, shape: 'star', life: 0.4 });
    await play(c, [{ rotate: 'y -90deg', scale: 1.15 }, { rotate: 'y 0deg', scale: 1 }], FLIP, { easing: motionEase('enter'), fill: 'none' });
  }));
  if (cfg.meme) memeText(center(list[0]!), MEME.draw, 32);
});

// ---------------------------------------------------------------- lượt, pha, mở đầu, kết quả

function band(text: string, sub: string, c: string, c2: string, h: number, fs: number): HTMLElement {
  const el = document.createElement('div');
  el.className = 'fx-band';
  el.style.cssText = `--c:${c};--c2:${c2};--h:${measuredLength(h)}`;
  el.innerHTML = `<i class="fx-band-shine"></i><div class="fx-band-txt">${sub ? `<small>${sub}</small>` : ''}<b class="fx-text" style="--fs:${measuredLength(fs)};--c:var(--md-color-raised)">${text}</b></div>`;
  layer().append(el);
  return el;
}

/** Bắt đầu lượt: dải ngang màu phe quét vào từ phía của phe đó, chữ lớn, tia sáng chạy qua. */
export const playTurnFx = top(async (side: 'me' | 'opp', opts: { turn?: number; text?: string } = {}): Promise<void> => {
  if (!cfg.enabled) return;
  const [c, c2] = side === 'me' ? [themeColor('info'), themeColor('accent')] : [themeColor('raised'), themeColor('danger')];
  const el = band(opts.text ?? (side === 'me' ? 'Lượt của bạn' : 'Lượt đối thủ'), opts.turn ? `LƯỢT ${opts.turn}` : '', c, c2, Math.min(150, innerHeight * 0.19), Math.min(76, innerWidth * 0.1));
  const [shine, txt] = Array.from(el.children) as HTMLElement[];
  if (reduced()) { await fling(el, [{ opacity: 0 }, { opacity: 1, offset: 0.15 }, { opacity: 1, offset: 0.85 }, { opacity: 0 }], 900, { easing: motionEase('linear') }); return; }
  const dir = side === 'me' ? -1 : 1;
  void play(el, [{ clipPath: 'inset(50% 0)', opacity: 1 }, { clipPath: 'inset(0 0)', offset: 0.14 }, { clipPath: 'inset(0 0)', offset: 0.84 }, { clipPath: 'inset(50% 0)', opacity: 0.6 }], 1200, { easing: motionEase('linear') });
  void play(shine!, [{ translate: `${dir * 60}vw 0` }, { translate: `${-dir * 60}vw 0` }], 700, { delay: 180, easing: motionEase('enter') });
  await play(txt!, [
    { translate: `${dir * 45}vw 0`, opacity: 0, filter: 'blur(6px)' },
    { translate: '0 0', opacity: 1, filter: 'blur(0)', offset: 0.2 },
    { translate: `${measuredLength(-dir * 18)} 0`, opacity: 1, filter: 'blur(0)', offset: 0.8 },
    { translate: `${-dir * 45}vw 0`, opacity: 0, filter: 'blur(6px)' }], 1200, { easing: motionEase('enter') });
  el.remove();
});

/** Đổi pha: dải mảnh viền vàng. */
export const playPhaseFx = top(async (label: string): Promise<void> => {
  if (!cfg.enabled) return;
  const el = band(label, '', themeColor('field'), themeColor('info'), 74, Math.min(42, innerWidth * 0.08));
  el.classList.add('is-phase');
  if (!reduced()) void play(el.firstElementChild!, [{ translate: '-60vw 0' }, { translate: '60vw 0' }], 600, { delay: 100 });
  await fling(el, reduced() ? [{ opacity: 0 }, { opacity: 1 }, { opacity: 1 }, { opacity: 0 }] : [{ clipPath: 'inset(0 50%)', opacity: 1 }, { clipPath: 'inset(0 0)', offset: 0.22 }, { clipPath: 'inset(0 0)', offset: 0.8 }, { clipPath: 'inset(0 0)', opacity: 0 }], 800, { easing: motionEase('enter') });
});

/** Màn "DUEL!" mở đầu. */
export const playDuelStartFx = top(async (opts: { me?: string; opp?: string } = {}): Promise<void> => {
  if (!cfg.enabled) return;
  const wrap = document.createElement('div');
  wrap.className = 'fx-cutin';
  const half = (top: boolean, col: string, name: string) => `<div style="position:absolute;left:0;right:0;${top ? 'top:0' : 'bottom:0'};height:50%;background:linear-gradient(${top ? 180 : 0}deg,${col},transparent);display:grid;place-items:${top ? 'start end' : 'end start'};padding:6vh 6vw"><div class="fx-text" style="--fs:var(--md-font-size-title)">${name}</div></div>`;
  wrap.innerHTML = `<div class="fx-dim"></div>${half(true, themeColor('danger'), opts.opp ?? 'Đối thủ')}${half(false, themeColor('accent'), opts.me ?? 'Bạn')}
    <div class="fx-a" style="left:50%;top:50%"><div class="fx-text fx-duel-word" style="--c:var(--md-color-raised)">DUEL!</div></div>`;
  layer().append(wrap);
  const [dim, top, bottom, word] = Array.from(wrap.children) as HTMLElement[];
  if (reduced()) { await fling(wrap, [{ opacity: 0 }, { opacity: 1, offset: 0.2 }, { opacity: 1, offset: 0.8 }, { opacity: 0 }], 1200, { easing: motionEase('linear') }); return; }
  void play(dim!, [{ opacity: 0 }, { opacity: 1 }], 200);
  void play(top!, [{ translate: '60vw 0' }, { translate: '0 0' }], 360, { easing: motionEase('enter') });
  void play(bottom!, [{ translate: '-60vw 0' }, { translate: '0 0' }], 360, { easing: motionEase('enter') });
  await play(word!, [{ scale: 3.5, opacity: 0, rotate: '-8deg' }, { scale: 0.92, opacity: 1, rotate: '-4deg', offset: 0.75 }, { scale: 1, rotate: '-4deg' }], 380, { delay: 260, easing: motionEase('enter') });
  whiteout(); shake(1.4); deepFry();
  particles({ x: innerWidth / 2, y: innerHeight / 2 }, { n: 60, colors: [themeColor('warning'), themeColor('text'), themeColor('accent'), themeColor('danger')], speed: 520, shape: 'spark', life: 0.7 });
  await wait(620);
  await fling(wrap, [{ opacity: 1, scale: 1 }, { opacity: 0, scale: 1.08 }], 280);
});

/**
 * Kết quả trận. Promise trả về lớp phủ (đã nhận click) sau khi diễn xong; UI gắn nút vào rồi tự `remove()`.
 */
export const playResultFx = top(async (result: 'win' | 'lose' | 'draw'): Promise<HTMLElement> => {
  const word = cfg.meme
    ? { win: 'GÉT GÔ! THẮNG', lose: 'CÒN CÁI NỊT', draw: 'HOÀ… ỦA?' }[result]
    : { win: 'THẮNG!', lose: 'THUA', draw: 'HOÀ' }[result];
  const el = document.createElement('div');
  el.className = `fx-result is-${result}`;
  el.style.pointerEvents = 'auto';
  el.innerHTML = `${result === 'win' ? '<div class="fx-rays"></div>' : ''}<div class="fx-text fx-result-word">${word}</div>`;
  layer().append(el);
  if (!cfg.enabled || reduced()) { if (cfg.enabled) await play(el, [{ opacity: 0 }, { opacity: 1 }], 300); return el; }
  const txt = el.lastElementChild as HTMLElement;
  void play(el, [{ opacity: 0 }, { opacity: 1 }], 300);
  if (result === 'win') {
    playOnDocument(el.firstElementChild!, [{ rotate: '0deg' }, { rotate: '360deg' }], { duration: 14000, iterations: Infinity });
    await play(txt, [{ scale: 0, rotate: '-20deg' }, { scale: 1.2, rotate: '4deg', offset: 0.7 }, { scale: 1, rotate: '0deg' }], 600, { easing: motionEase('enter') });
    for (let i = 0; i < 4; i++) setTimeout(() => particles({ x: innerWidth * (0.2 + Math.random() * 0.6), y: innerHeight * (0.25 + Math.random() * 0.3) }, { n: 40, colors: [themeColor('warning'), themeColor('accent'), themeColor('danger'), themeColor('text')], speed: 380, gravity: 380, life: 1.2, shape: 'star', size: 4 }), T(i * 260));
    shake(1); deepFry();
  } else {
    void play(el, [{ backdropFilter: 'grayscale(0)' }, { backdropFilter: 'grayscale(1) blur(2px)' }], 900);
    await play(txt, [{ translate: `0 ${measuredLength(-innerHeight * 0.6)}`, rotate: '0deg' }, { translate: '0 0', rotate: '0deg', offset: 0.6, easing: motionEase('enter') }, { translate: '0 6px', rotate: result === 'lose' ? '-6deg' : '0deg' }], 900, { easing: motionEase('enter') });
    shake(result === 'lose' ? 1.6 : 0.6);
  }
  await wait(600);
  return el;
});
