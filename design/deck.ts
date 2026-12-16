import { mountNav, h } from './shared';
import { originalText } from '../src/i18n/dom';
import { onLanguageChange, word } from '../src/i18n/locale';
import { phrase } from '../src/i18n/phrases';
import { fold } from '../src/cards/print-search';
import './screens.css';
import { renderCard, TAGS, isExtraDeck, frameOf, kindLabel, type CardView } from '../src/ui/card';
import { parseCatalog } from './data/catalog-md';
import { attachImages } from './data/card-images';
import { HELD } from '../src/cards/identity';
import { ownedCopies, deckLimit, MAX_COPIES } from '../src/ui/gacha/owned';

mountNav();

// Kho thật (như trang Kho bài) thay cho lá mẫu, để id lá khớp bộ sưu tập gacha (id = slug tên).
const mdFiles = import.meta.glob<string>(['../docs/card-list-v1.md', '../docs/cards/expansion-*.md'], { query: '?raw', import: 'default', eager: true });
const CARDS: CardView[] = parseCatalog(
  Object.entries(mdFiles)
    .map(([path, md]) => ({ file: path.replace('../', ''), md }))
    .sort((a, b) => (a.file.includes('card-list') ? -1 : b.file.includes('card-list') ? 1 : a.file.localeCompare(b.file, 'en', { numeric: true }))),
).cards;
// Giữ số bản đã có khi lá tạm rút. Chỉ cho chọn lại khi lá được mở.
const owned = ownedCopies();
const limit = (c: CardView) => deckLimit(owned, c.id);
/** Vẽ tối đa chừng này lá trong thư viện; kho 1300+ lá vẽ hết sẽ chậm. */
const LIB_MAX = 240;
const MAIN = { min: 40, max: 60 };
const EXTRA_MAX = 15;

const deck = new Map<string, number>();
const filter = { q: '', tags: new Set<string>(), kind: '', summon: '', own: true };

const KINDS: [string, string][] = [['monster', 'Quái'], ['spell', 'Phép'], ['trap', 'Bẫy'], ['extra', 'Extra Deck']];
const FRAME_COLOR: Record<string, string> = {
  normal: 'var(--md-color-warning)', effect: 'var(--md-color-danger)', fusion: 'var(--md-color-opponent)', ritual: 'var(--md-color-info)', synchro: 'var(--md-color-text)',
  xyz: 'var(--md-color-raised)', link: 'var(--md-color-info)', spell: 'var(--md-color-subtle)', trap: 'var(--md-color-danger)',
};
const $ = (id: string) => document.getElementById(id)!;

function matches(c: CardView): boolean {
  if ((filter.own || HELD.has(c.id)) && owned(c.id) === 0) return false;
  if (filter.q) {
    const kind = kindLabel(c);
    const terms = [c.name, c.code, kind, phrase(kind), c.text, word(c.text ?? '')].join(' ');
    if (!fold(terms).includes(fold(filter.q.trim()))) return false;
  }
  if (filter.tags.size && !c.tags.some((t) => filter.tags.has(t))) return false;
  if (filter.kind === 'extra' ? !isExtraDeck(c) : filter.kind && c.kind !== filter.kind) return false;
  if (filter.summon === 'pendulum') return !!c.pendulum;
  if (filter.summon === 'tuner') return !!c.tuner;
  if (filter.summon && c.monsterType !== filter.summon) return false;
  return true;
}

const total = (extra: boolean) => CARDS.filter((c) => isExtraDeck(c) === extra).reduce((n, c) => n + (deck.get(c.id) ?? 0), 0);

function add(c: CardView, d: number): void {
  const cur = deck.get(c.id) ?? 0;
  // nói rõ vì sao không thêm được, thay vì im lặng
  if (d > 0 && HELD.has(c.id)) return note(`“${c.name}” đang tạm rút. Hãy chọn lá khác.`, true);
  if (d > 0 && cur >= MAX_COPIES) return note(`"${c.name}" đã đủ ${MAX_COPIES} bản.`, true);
  if (d > 0 && cur >= limit(c))
    return note(limit(c) ? `Bạn chỉ có ${limit(c)} bản "${c.name}". Mở pack hoặc tạo bằng Bụi để có thêm.` : `Bạn chưa có "${c.name}". Mở pack hoặc tạo bằng Bụi ở Cửa hàng.`, true);
  if (d > 0 && isExtraDeck(c) && total(true) >= EXTRA_MAX) return note(`Extra Deck đã đủ ${EXTRA_MAX} lá.`, true);
  if (d > 0 && !isExtraDeck(c) && total(false) >= MAIN.max) return note(`Bộ chính đã đủ ${MAIN.max} lá.`, true);
  if (d < 0 && cur === 0) return;
  deck.set(c.id, cur + d);
  render();
  // giữ focus ở lá vừa bấm sau khi vẽ lại (cho người dùng bàn phím)
  document.querySelector<HTMLElement>(`.lib-item[data-id="${c.id}"]`)?.focus({ preventScroll: true });
}

let noteOverride = false;
function note(msg: string, bad = false): void {
  noteOverride = true;
  const el = $('deck-msg');
  el.textContent = msg;
  el.className = `deck-msg ${bad ? 'is-bad' : 'is-ok'}`;
}

function deckStatus(): void {
  if (noteOverride) return void (noteOverride = false);
  const m = total(false);
  const x = total(true);
  const el = $('deck-msg');
  const [text, bad] =
    m < MAIN.min ? [`Bộ chính còn thiếu ${MAIN.min - m} lá (tối thiểu ${MAIN.min}).`, true]
    : m > MAIN.max || x > EXTRA_MAX ? ['Bộ vượt giới hạn.', true]
    : [`Bộ hợp lệ ✓ ${m} lá chính, ${x} lá Extra.`, false];
  el.textContent = text;
  el.className = `deck-msg ${bad ? 'is-bad' : 'is-ok'}`;
}

function preview(c: CardView): void {
  const box = $('preview');
  if (box.dataset.id === c.id) return;
  box.dataset.id = c.id;
  const info = h(`<div class="preview-info"><b></b><small>${kindLabel(c)}</small><p></p></div>`);
  info.querySelector('b')!.textContent = c.name;
  const status = HELD.has(c.id) ? `Tạm rút · Đang có ${owned(c.id)} bản. Chưa thể thêm vào bộ. ` : '';
  if (status) info.insertBefore(document.createTextNode(status), info.querySelector('p'));
  info.querySelector('p')!.textContent = [c.pendulumText, c.text || c.flavor].filter(Boolean).join('\n\n');
  originalText(info, c.text || c.flavor, c.pendulumText);
  box.replaceChildren(renderCard(c, { size: 'lg', inspect: true }), info);
}

function meter(el: HTMLElement, label: string, n: number, min: number, max: number): void {
  const ok = n >= min && n <= max;
  el.innerHTML = `
    <div class="meter-top"><span>${label}</span><b class="${ok ? 'is-ok' : 'is-bad'}">${n} / ${min ? `${min}–` : '0–'}${max}</b></div>
    <div class="meter-bar"><i class="${ok ? '' : 'is-bad'}" style="width:${(n / max) * 100}%"></i>${min ? `<em style="left:${(min / max) * 100}%"></em>` : ''}</div>`;
}

function libItem(c: CardView): HTMLElement {
  const n = deck.get(c.id) ?? 0;
  const lim = limit(c);
  const held = HELD.has(c.id);
  const item = h(`<div class="lib-item" tabindex="0" role="button" data-id="${c.id}">
      <div class="lib-ctrl">
        <button type="button" class="lib-btn" data-d="-1" aria-label="Bớt 1" ${n === 0 ? 'disabled' : ''}>−</button>
        <span class="lib-count ${n >= lim && lim ? 'is-full' : ''}">${held ? 'Tạm rút' : lim ? `${n}/${lim}` : '🔒 chưa có'}</span>
        <button type="button" class="lib-btn" data-d="1" aria-label="Thêm 1" ${n >= lim ? 'disabled' : ''}>+</button>
      </div>
    </div>`);
  item.setAttribute('aria-label', held ? `${c.name} đang tạm rút. Bạn có ${owned(c.id)} bản.`
    : lim ? `${c.name}: ${n}/${lim} bản trong bộ (đang có ${owned(c.id)}). Enter để thêm, Delete để bớt.` : `${c.name}: chưa sở hữu.`);
  // lá chưa có: làm xám từ ô bọc bên ngoài, không đụng CSS của khung lá
  const wrap = document.createElement('div');
  if (!lim) wrap.style.filter = 'grayscale(1) brightness(.5)';
  wrap.append(renderCard(c, { size: 'md' }));
  item.prepend(wrap);
  item.onclick = (e) => {
    const btn = (e.target as HTMLElement).closest<HTMLButtonElement>('.lib-btn');
    add(c, btn ? Number(btn.dataset.d) : 1);
  };
  item.oncontextmenu = (e) => (e.preventDefault(), add(c, -1));
  item.onkeydown = (e) => {
    if (e.target !== item) return;
    if (e.key === 'Enter' || e.key === '+') (e.preventDefault(), add(c, 1));
    if (e.key === 'Delete' || e.key === 'Backspace' || e.key === '-') (e.preventDefault(), add(c, -1));
  };
  item.onmouseenter = item.onfocus = () => preview(c);
  return item;
}

function resetFilters(): void {
  filter.q = '';
  filter.tags.clear();
  filter.kind = '';
  filter.summon = '';
  ($('q') as HTMLInputElement).value = '';
  ($('f-summon') as HTMLSelectElement).value = '';
  document.querySelectorAll('.filters .chip').forEach((x) => x.classList.remove('is-on'));
  render();
}

function render(): void {
  const shown = CARDS.filter(matches);
  const none = filter.own && !CARDS.some((c) => owned(c.id) > 0);
  const empty = none
    ? h(`<p class="lib-empty">Bạn chưa có lá nào. <a class="btn btn--sm btn--primary" href="./gacha/">Mở pack ở Cửa hàng</a> (người mới được tặng bộ khởi đầu 40 lá).</p>`)
    : h(`<p class="lib-empty">Không có lá nào khớp bộ lọc. <button type="button" class="btn btn--sm">Bỏ lọc</button></p>`);
  empty.querySelector('button')?.addEventListener('click', resetFilters);
  const more = shown.length > LIB_MAX ? [h(`<p class="lib-empty">Còn ${shown.length - LIB_MAX} lá nữa: gõ tên hoặc lọc hệ để thu hẹp.</p>`)] : [];
  $('lib').replaceChildren(...(shown.length ? [...shown.slice(0, LIB_MAX).map(libItem), ...more] : [empty]));

  meter($('m-main'), 'Bộ chính', total(false), MAIN.min, MAIN.max);
  meter($('m-extra'), 'Extra Deck', total(true), 0, EXTRA_MAX);
  deckStatus();

  const list = $('list');
  list.replaceChildren();
  for (const [title, extra] of [['Bộ chính', false], ['Extra Deck', true]] as const) {
    const group = h<HTMLUListElement>(`<ul aria-label="${title}"></ul>`);
    list.append(h(`<h2>${title}</h2>`), group);
    for (const c of CARDS.filter((x) => isExtraDeck(x) === extra && (deck.get(x.id) ?? 0) > 0)) {
      const li = h(`<li><i style="background:${FRAME_COLOR[frameOf(c)]}"></i><span tabindex="0"></span><b>×${deck.get(c.id)}</b>
        <button type="button" class="row-btn">−</button><button type="button" class="row-btn">+</button></li>`);
      const name = li.querySelector('span')!;
      name.translate = false;
      name.textContent = c.name;
      name.onmouseenter = name.onfocus = () => preview(c);
      const [minus, plus] = li.querySelectorAll('button');
      minus!.setAttribute('aria-label', `Bớt 1 ${c.name}`);
      plus!.setAttribute('aria-label', `Thêm 1 ${c.name}`);
      minus!.onclick = () => add(c, -1);
      plus!.onclick = () => add(c, 1);
      group.append(li);
    }
  }
}

// ---- bộ lọc ----
const ownChip = h<HTMLButtonElement>(`<button class="chip is-on" aria-pressed="true">Chỉ lá đã có</button>`);
ownChip.onclick = () => {
  filter.own = !filter.own;
  ownChip.classList.toggle('is-on', filter.own);
  ownChip.setAttribute('aria-pressed', String(filter.own));
  render();
};
$('q').after(h(`<div class="chips"></div>`));
($('q').nextElementSibling as HTMLElement).append(ownChip, h(`<a class="chip" href="./gacha/">Cửa hàng ›</a>`));
const fTag = $('f-tag');
for (const [t, { label, color }] of Object.entries(TAGS)) {
  const chip = h<HTMLButtonElement>(`<button class="chip" style="--chip:${color}" aria-pressed="false">${label}</button>`);
  chip.onclick = () => {
    filter.tags.has(t) ? filter.tags.delete(t) : filter.tags.add(t);
    chip.classList.toggle('is-on');
    chip.setAttribute('aria-pressed', String(filter.tags.has(t)));
    render();
  };
  fTag.append(chip);
}
const fKind = $('f-kind');
for (const [k, label] of KINDS) {
  const chip = h<HTMLButtonElement>(`<button class="chip" aria-pressed="false">${label}</button>`);
  chip.onclick = () => {
    filter.kind = filter.kind === k ? '' : k;
    fKind.querySelectorAll('.chip').forEach((x) => {
      const on = x === chip && filter.kind === k;
      x.classList.toggle('is-on', on);
      x.setAttribute('aria-pressed', String(on));
    });
    render();
  };
  fKind.append(chip);
}
($('q') as HTMLInputElement).oninput = (e) => ((filter.q = (e.target as HTMLInputElement).value), render());
($('f-summon') as HTMLSelectElement).onchange = (e) => ((filter.summon = (e.target as HTMLSelectElement).value), render());
$('clear').onclick = () => {
  if (confirm(word('Xoá hết lá trong bộ này?'))) (deck.clear(), render());
};
$('save').onclick = () =>
  total(false) >= MAIN.min ? note('Đã lưu bộ (mockup).') : note(`Chưa lưu được: bộ chính chưa đủ ${MAIN.min} lá.`, true);

onLanguageChange(() => { if (filter.q) render(); });
render();
attachImages(CARDS, render);
