import { CARD_W, EFF_STEPS, SPEC } from './spec';

export const MIN_SCALE_X = 0.68;

// Mặt phóng to phải vừa chữ ngay khi mở, kể cả lúc 929 lá trong
// kho còn đang chờ đo lại sau khi đổi tiếng.
const details = new Map<HTMLElement, number>();
const pending = new Map<HTMLElement, number>();
const fitted = new WeakMap<HTMLElement, { width: number; generation: number }>();
const waiters: (() => void)[] = [];
let frame = 0;
let generation = 0;

const FULL_CARD = '.mc:not(.mc--back, .mc--sm)';
const BATCH_SIZE = 8;

export function scheduleCardFit(el: HTMLElement): void {
  const queue = el.classList?.contains('mc--lg') ? details : pending;
  if (!queue.has(el)) queue.set(el, 0);
  frame ||= requestAnimationFrame(flush);
}

/** Yêu cầu đo lại sau khi đổi cỡ hoặc hiện dialog. */
export function fitCards(root: ParentNode = document): void {
  if (root instanceof HTMLElement && root.matches(FULL_CARD)) scheduleCardFit(root);
  root.querySelectorAll<HTMLElement>(FULL_CARD).forEach(scheduleCardFit);
}

/** Đổi tiếng có thể đổi cả số dòng khi bề rộng lá vẫn như cũ. */
export function refitTranslations(): void {
  generation++;
  fitCards();
}

export async function whenCardsFit(root: ParentNode = document): Promise<void> {
  await document.fonts.ready;
  fitCards(root);
  if (details.size || pending.size) await new Promise<void>((resolve) => waiters.push(resolve));
}

if (typeof document !== 'undefined' && document.fonts) {
  const sample = 'ATK DEF LINK Ắ Ễ Ộ Ự Đ';
  void document.fonts.load('750 16px "Meme Card Serif"', sample).catch(() => {});
  void document.fonts.load('italic 450 16px "Meme Card Serif"', sample).catch(() => {});
  document.fonts.addEventListener('loadingdone', ({ fontfaces }) => {
    if (!fontfaces.some((font) => font.family.replace(/["']/g, '') === 'Meme Card Serif')) return;
    generation++;
    fitCards();
  });
}

function cssNumber(el: HTMLElement, property: keyof CSSStyleDeclaration): number {
  return parseFloat(String(getComputedStyle(el)[property])) || 0;
}

/** Đo hộp dòng cả khi lá xoay, có khoảng thở dành cho mực vượt đỉnh chữ hoa. */
export function textOverflows(p: HTMLElement): boolean {
  const pane = p.parentElement;
  if (!pane?.classList.contains('mc-copy')) return false;
  const css = getComputedStyle(pane);
  const available = parseFloat(css.height) - parseFloat(css.paddingTop);
  return cssNumber(p, 'height') > available + 0.05 || p.scrollWidth > p.clientWidth + 1;
}

interface Line {
  el: HTMLElement;
  available: number;
  title: boolean;
}
interface Copy {
  el: HTMLElement;
  presets: readonly number[];
  step: number;
  extra: number;
  size: number;
}
interface Layout {
  lines: Line[];
  copy: Copy[];
}

function prepare(card: HTMLElement, unit: number): Layout {
  const lines: Line[] = [];
  const selectors: [string, number][] = [
    ['.mc-name span', SPEC.nameText.right - SPEC.nameText.left],
    ['.mc-type', SPEC.textIn.right - SPEC.textIn.left],
    ['.mc-setno span', SPEC.setno.right - SPEC.setno.left],
    ['.mc-id', SPEC.foot.idLimit - SPEC.foot.left],
  ];
  for (const [selector, mm] of selectors) {
    const el = card.querySelector<HTMLElement>(selector);
    if (!el) continue;
    el.style.removeProperty('--font-k');
    el.style.removeProperty('--sx');
    el.classList.remove('is-2line');
    lines.push({ el, available: Math.max(0.1, (mm - 0.10) * unit), title: selector === '.mc-name span' });
  }
  const copy: Copy[] = [];
  for (const el of card.querySelectorAll<HTMLElement>('.mc-copy p')) {
    const pend = el.parentElement!.classList.contains('mc-copy--pend');
    const presets = pend ? [1.5, 1.43, 1.36, 1.28] : EFF_STEPS;
    // Bắt đầu ở cỡ gần nhất cho đoạn đặc biệt dài để tránh nhiều lượt layout.
    const length = el.textContent!.length;
    const step = pend ? Number(length > 210) : Number(length > 300) + Number(length > 395);
    el.style.removeProperty('--stretch');
    el.style.removeProperty('--lh');
    delete el.dataset.fit;
    el.style.setProperty('--fs', String(presets[step]));
    copy.push({ el, presets, step, extra: 0, size: presets[step]! });
  }
  return { lines, copy };
}

function applyLine(el: HTMLElement, widthRatio: number, fontFactor: number): void {
  el.style.setProperty('--sx', Math.min(1, Math.max(MIN_SCALE_X, widthRatio)).toFixed(4));
  el.style.setProperty('--font-k', fontFactor.toFixed(4));
}

function fitLines(lines: Line[]): void {
  const measured = lines.map((line) => ({ ...line, ratio: line.available / Math.max(0.1, cssNumber(line.el, 'width')) }));
  const wrapped: { el: HTMLElement; ratio: number }[] = [];
  for (const { el, ratio, title } of measured) {
    if (title && ratio < MIN_SCALE_X) {
      el.classList.add('is-2line');
      const ratioForTwo = 1.87 * ratio / 0.64;
      applyLine(el, ratioForTwo, 0.64);
      wrapped.push({ el, ratio });
    } else {
      applyLine(el, ratio, Math.min(1, ratio / MIN_SCALE_X));
    }
  }
  // Tên gồm những cụm dài có thể cần ba dòng ngay cả khi tổng bề rộng vừa hai dòng.
  const tooTall = wrapped.filter(({ el }) => cssNumber(el, 'height') > 1.94 * cssNumber(el, 'fontSize'));
  for (const { el, ratio } of tooTall) applyLine(el, 1.75 * ratio / 0.55, 0.55);
  const tooTallAgain = tooTall.filter(({ el }) => cssNumber(el, 'height') > 1.94 * cssNumber(el, 'fontSize'));
  for (const { el, ratio } of tooTallAgain) {
    el.classList.remove('is-2line');
    applyLine(el, ratio, Math.min(1, ratio / MIN_SCALE_X));
  }
}

function shrink(copy: Copy): void {
  if (copy.step + 1 < copy.presets.length) {
    copy.size = copy.presets[++copy.step]!;
  } else {
    copy.extra++;
    const stretch = copy.extra === 1 ? '82%' : '74%';
    copy.el.style.setProperty('--stretch', stretch);
    copy.el.style.setProperty('--lh', '1.16');
    copy.el.dataset.fit = copy.extra <= 2 ? 'condensed' : 'below-min';
    if (copy.extra > 2) copy.size = Math.max(0.45, Math.floor(copy.size * 90) / 100);
  }
  copy.el.style.setProperty('--fs', String(copy.size));
}

function fitCopy(copies: Copy[]): void {
  let current = copies;
  while (current.length) {
    current = current.filter((copy) => copy.size > 0.45 && textOverflows(copy.el));
    current.forEach(shrink);
  }
}

type Ready = { el: HTMLElement; width: number };

function collect(queue: Map<HTMLElement, number>, ready: Ready[]): void {
  for (const [el, tries] of queue) {
    if (!el.isConnected || !el.offsetWidth) {
      if (tries >= 30 || el.closest('.cat-card[hidden]')) queue.delete(el);
      else queue.set(el, tries + 1);
      continue;
    }
    queue.delete(el);
    const width = cssNumber(el, 'width');
    const previous = fitted.get(el);
    if (previous?.generation === generation && previous.width === width) continue;
    ready.push({ el, width });
    if (ready.length === BATCH_SIZE) break;
  }
}

function flush(): void {
  frame = 0;
  const ready: Ready[] = [];
  collect(details, ready);
  if (ready.length < BATCH_SIZE) collect(pending, ready);
  const layouts = ready.map(({ el, width }) => prepare(el, width / CARD_W));
  fitLines(layouts.flatMap((layout) => layout.lines));
  fitCopy(layouts.flatMap((layout) => layout.copy));
  for (const { el, width } of ready) fitted.set(el, { width, generation });

  if (details.size || pending.size) frame = requestAnimationFrame(flush);
  else waiters.splice(0).forEach((resolve) => resolve());
}
