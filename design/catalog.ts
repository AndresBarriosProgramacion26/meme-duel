/// <reference types="vite/client" />
// Trang Kho bài: mọi lá + mọi hệ, đọc thẳng từ docs/ lúc build (thêm file expansion mới là trang tự cập nhật).
import { HELD } from '../src/cards/identity';
import { fold, printMatcher } from '../src/cards/print-search';
import { mountNav, h } from './shared';
import { bindText, originalText } from '../src/i18n/dom';
import { language, onLanguageChange, word } from '../src/i18n/locale';
import { phrase } from '../src/i18n/phrases';
import './catalog.css';
import { fitCards, renderCard, kindLabel, isExtraDeck } from '../src/ui/card';
import { RARITIES } from '../src/ui/gacha/catalog';
import { printRarity } from '../src/ui/card/rarity';
import { parseCatalog, type CatCard, type CatSystem } from './data/catalog-md';
import { loadCardImages, withImage } from './data/card-images';

mountNav();

// ---- nạp dữ liệu ----
const mdFiles = import.meta.glob<string>(['../docs/card-list-v1.md', '../docs/cards/expansion-*.md'], {
  query: '?raw',
  import: 'default',
  eager: true,
});
const files = Object.entries(mdFiles)
  .map(([path, md]) => ({ file: path.replace('../', ''), md }))
  // card-list-v1 trước, rồi expansion theo số: bản sau đè bản trước khi trùng tên
  .sort((a, b) => (a.file.includes('card-list') ? -1 : b.file.includes('card-list') ? 1 : a.file.localeCompare(b.file, 'en', { numeric: true })));
const { systems, cards: allPrints, problems, overridden } = parseCatalog(files);
const cards = allPrints.filter(c => !HELD.has(c.id));

const sysByKey = new Map(systems.map((s) => [s.key, s]));
const rarity = (c: CatCard) => printRarity(c.id);
const REPO = 'https://github.com/JameSteven404/meme-duel/blob/main/';
const shortFile = (f: string) => f.replace(/^docs\/(cards\/)?/, '').replace(/\.md$/, '');

// ---- trạng thái lọc (giữ trong URL để chia sẻ được) ----
const params = new URLSearchParams(location.search);
const filter = { q: params.get('q') ?? '', sys: params.get('he') ?? '', kind: params.get('loai') ?? '', rar: params.get('hiem') ?? '' };
const $ = <T extends HTMLElement = HTMLElement>(id: string) => document.getElementById(id) as T;

function saveUrl(): void {
  const p = new URLSearchParams();
  if (filter.q) p.set('q', filter.q);
  if (filter.sys) p.set('he', filter.sys);
  if (filter.kind) p.set('loai', filter.kind);
  if (filter.rar) p.set('hiem', filter.rar);
  history.replaceState(null, '', `${location.pathname}${p.size ? `?${p}` : ''}`);
}

// ---- tìm kiếm ----
const keyOf = (s: string) => s.trim().toUpperCase().replace(/^#/, '').replaceAll('-', '');
const byCode = new Map(cards.map(c => [keyOf(c.code), c.code]));
const plain = (c: CatCard) => [c.code, c.name, c.meme, c.text, c.pendulumText, c.flavor].filter(Boolean).join(' ').toLowerCase();
const exactHay = new Map<CatCard, string>();
const foldHay = new Map<CatCard, string>();
function indexCards(): void {
  for (const c of cards) {
    const localized = language() === 'vi' ? '' : [kindLabel(c), c.text, c.pendulumText, c.flavor]
      .map(s => s ? phrase(s) : '').join(' ').toLowerCase();
    const words = [plain(c), localized].join(' ');
    exactHay.set(c, words);
    foldHay.set(c, fold(words));
  }
}
indexCards();
const escapeRe = (s: string) => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
const hasDiacritic = (s: string) => fold(s) !== s.toLowerCase();

/** Khớp cả cụm, tính từ đầu một từ. Gõ có dấu → so có dấu ("hỏi" không ra "hồi"); gõ không dấu → so không dấu. */
function queryRe(q: string) {
  const code = byCode.get(keyOf(q));
  const folded = !hasDiacritic(q);
  const needle = (folded ? fold(q) : q.toLowerCase()).trim().replace(/\s+/g, ' ');
  const start = /[\p{Script=Han}\p{Script=Hiragana}\p{Script=Katakana}\p{Script=Hangul}]/u.test(needle) ? '' : '(^|[^\\p{L}\\p{N}])';
  return { re: new RegExp(start + escapeRe(needle), 'u'), folded, match: code ? (candidate: string) => candidate === code : printMatcher(q) };
}
let currentQuery: ReturnType<typeof queryRe> | null = null;

function matches(c: CatCard): boolean {
  if (filter.sys && c.system !== filter.sys) return false;
  if (filter.rar && rarity(c) !== filter.rar) return false;
  if (filter.kind === 'extra' && !isExtraDeck(c)) return false;
  if (filter.kind === 'main-monster' && (c.kind !== 'monster' || isExtraDeck(c))) return false;
  if ((filter.kind === 'spell' || filter.kind === 'trap') && c.kind !== filter.kind) return false;
  if (currentQuery) {
    const { re, folded, match } = currentQuery;
    if (!match(c.code, re.test((folded ? foldHay : exactHay).get(c)!))) return false;
  }
  return true;
}

// ---- phần đầu ----
const extraCount = (list: CatCard[]) => list.filter(isExtraDeck).length;
$('stats').innerHTML = `
  <div class="stat"><b>${cards.length}</b> lá</div>
  <div class="stat"><b>${systems.filter((s) => s.key !== 'trung-lap').length}</b> hệ</div>
  <div class="stat"><b>${cards.length - extraCount(cards)}</b> bộ chính · <b>${extraCount(cards)}</b> Extra</div>
  <div class="stat"><b>${files.length}</b> file nguồn</div>`;

// ---- lưới hệ ----
function sysCard(s: CatSystem): HTMLElement {
  const list = cards.filter((c) => c.system === s.key);
  const ex = extraCount(list);
  const el = h<HTMLButtonElement>(`<button type="button" class="sys" aria-pressed="false">
      <span class="sys-name"></span>
      <span class="sys-summon"></span>
      <span class="sys-play"></span>
      <span class="sys-foot"><b>${list.length - ex}</b> chính · <b>${ex}</b> Extra <i></i></span>
    </button>`);
  el.dataset.key = s.key;
  el.querySelector('.sys-name')!.textContent = s.name;
  el.querySelector('.sys-summon')!.textContent = s.summon ?? '';
  el.querySelector('.sys-play')!.textContent = s.playstyle ?? '';
  el.querySelector('.sys-foot i')!.textContent = shortFile(s.file);
  el.onclick = () => {
    filter.sys = filter.sys === s.key ? '' : s.key;
    sync();
    $('cards-h').scrollIntoView({ behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'auto' : 'smooth' });
  };
  return el;
}
$('systems').replaceChildren(...systems.map(sysCard));

// ---- bộ lọc ----
const fSys = $<HTMLSelectElement>('f-sys');
for (const s of systems) fSys.append(new Option(s.name, s.key));
const fRar = $<HTMLSelectElement>('f-rar');
for (const r of RARITIES) fRar.append(new Option(r, r));

// ---- lưới lá: vẽ một lần, lọc bằng hidden (nhanh hơn vẽ lại 800 lá) ----
const cardEls = new Map<CatCard, HTMLElement>();
const grid = $('cards');
for (const c of cards) {
  const r = rarity(c);
  const item = h<HTMLElement>(`<article class="cat-card"><button type="button" class="cat-card-action">${r ? `<span class="rar rar--${r}">${r}</span>` : ''}</button></article>`);
  const action = item.querySelector('button')!;
  const face = renderCard(c, { size: 'md' });
  face.setAttribute('aria-hidden', 'true');
  const name = document.createElement('span');
  name.className = 'cat-card-name';
  name.textContent = c.name;
  item.prepend(face);
  action.prepend(name);
  action.title = kindLabel(c);
  action.onclick = () => openDetail(c);
  cardEls.set(c, item);
  grid.append(item);
}

function sync(): void {
  $<HTMLInputElement>('q').value = filter.q;
  fSys.value = filter.sys;
  $<HTMLSelectElement>('f-kind').value = filter.kind;
  fRar.value = filter.rar;
  currentQuery = filter.q.trim() ? queryRe(filter.q) : null;
  let shown = 0;
  for (const [c, el] of cardEls) {
    const ok = matches(c);
    // Một lá ẩn lúc đổi tiếng chưa thể đo chữ. Đo lại khi vừa bỏ lọc.
    if (ok && el.hidden) fitCards(el);
    el.hidden = !ok;
    if (ok) shown++;
  }
  $('count').textContent = `Hiện ${shown} / ${cards.length} lá`;
  $('empty').hidden = shown > 0;
  document.querySelectorAll<HTMLElement>('.sys').forEach((b) => b.setAttribute('aria-pressed', String(b.dataset.key === filter.sys)));
  saveUrl();
}

onLanguageChange(() => {
  indexCards();
  if (filter.q) sync();
});

let qTimer = 0;
$<HTMLInputElement>('q').oninput = (e) => {
  clearTimeout(qTimer);
  qTimer = window.setTimeout(() => ((filter.q = (e.target as HTMLInputElement).value), sync()), 120);
};
fSys.onchange = () => ((filter.sys = fSys.value), sync());
$<HTMLSelectElement>('f-kind').onchange = (e) => ((filter.kind = (e.target as HTMLSelectElement).value), sync());
fRar.onchange = () => ((filter.rar = fRar.value), sync());
const reset = () => ((filter.q = filter.sys = filter.kind = filter.rar = ''), sync());
$('reset').onclick = reset;
$('reset2').onclick = reset;

// ---- chi tiết ----
const dlg = $<HTMLDialogElement>('detail');
function openDetail(c: CatCard): void {
  const s = sysByKey.get(c.system);
  const r = rarity(c);
  $('d-card').replaceChildren(renderCard(c, { size: 'lg', inspect: true }));
  $('d-name').textContent = c.name;
  const stats =
    c.kind !== 'monster' ? '' : c.monsterType === 'link' ? `ATK ${c.atk} · LINK-${c.linkRating}` : `${c.monsterType === 'xyz' ? 'Hạng' : 'Sao'} ${c.rank ?? c.level} · ATK ${c.atk ?? '?'} / DEF ${c.def ?? '?'}`;
  const parts = [kindLabel(c), stats, s ? `Hệ ${s.name}` : '', `#${c.code} · ${shortFile(c.file)}`, r ? `Độ hiếm ${r}` : ''].filter(Boolean);
  $('d-meta').replaceChildren(
    ...parts.map((p) => {
      const sp = document.createElement('span');
      sp.textContent = p;
      return sp;
    }),
  );
  $('d-pend').hidden = !c.pendulumText;
  bindText($('d-pend'), () => c.pendulumText
    ? `${word('Pendulum')} (${word('Scale')} ${c.pendulumScale}): ${word(c.pendulumText)}` : '');
  $('d-text').textContent = c.text ?? c.flavor ?? '';
  originalText($('d-text').parentElement!, c.text || c.flavor, c.pendulumText);
  $('d-meme').hidden = !c.meme;
  bindText($('d-meme'), () => c.meme ? `${word('Meme gốc')}: ${c.meme}` : '');
  $('d-src').innerHTML = `Nguồn: <a target="_blank" rel="noopener"></a>`;
  const a = $('d-src').querySelector('a')!;
  a.href = REPO + c.file;
  a.textContent = c.file;
  dlg.showModal();
  dlg.querySelector('.d-body')!.scrollTop = 0;
}
dlg.querySelector<HTMLButtonElement>('[data-close]')!.onclick = () => dlg.close();
dlg.addEventListener('click', (e) => e.target === dlg && dlg.close()); // bấm ra ngoài để đóng

// ---- báo dòng không đọc được ----
if (problems.length) {
  const box = $<HTMLDetailsElement>('problems');
  box.hidden = false;
  box.querySelector('summary')!.textContent = `${problems.length} dòng trong file bài không đọc được (để soát lại markdown)`;
  box.querySelector('ul')!.replaceChildren(
    ...problems.map((p) => {
      const li = h(`<li><code></code> <span></span><br><small></small></li>`);
      li.querySelector('code')!.textContent = `${p.file}${p.line ? `:${p.line}` : ''}`;
      li.querySelector('span')!.textContent = p.why;
      li.querySelector('small')!.textContent = p.text;
      return li;
    }),
  );
}

sync();

// ảnh: vẽ ngay bằng nền chờ, bảng ảnh tải xong thì vẽ lại riêng các lá vừa có ảnh
void loadCardImages().then((map) => {
  for (const [c, el] of cardEls) {
    const n = withImage(c, map);
    if (n.image === c.image && n.meme === c.meme) continue;
    c.image = n.image;
    c.meme = n.meme;
    const face = renderCard(c, { size: 'md' });
    face.setAttribute('aria-hidden', 'true');
    el.querySelector('.mc')!.replaceWith(face);
  }
});
Object.assign(window, { __catalog: { cards: cards.length, systems: systems.length, problems, overridden } });
