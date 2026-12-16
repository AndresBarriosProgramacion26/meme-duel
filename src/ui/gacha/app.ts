import { bindAttribute, bindText, originalText } from '../../i18n/dom';
import { format, language, word } from '../../i18n/locale';
import { phrase } from '../../i18n/phrases';
import { motionEase, motionTime, playOnDocument } from '../../../design/tokens/runtime';
// Ứng dụng gacha (prototype): cửa hàng pack, bộ sưu tập, chế tạo, xem finish. Gắn vào 1 phần tử gốc.
import './gacha.css';
import { TAGS, fitCards } from '../card';
import type { GachaCard, Rarity } from './catalog';
import { RARITIES } from './catalog';
import { HELD } from '../../cards/identity';
import { printMatcher } from '../../cards/print-search';
import * as G from './gacha';
import { enableGyro, enableTilt, renderFinishCard } from './finish';
import { playOpening, renderPack } from './open';

const esc = (s: string) => s.replace(/[&<>"]/g, (ch) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[ch]!);
const RANK: Record<Rarity, number> = { N: 0, R: 1, SR: 2, UR: 3 };
const FRANK: Record<G.Finish, number> = { base: 0, glossy: 1, royal: 2, gold: 3, meme: 4 };
const TAG_NAMES: Record<string, string> = {
  ...Object.fromEntries(Object.entries(TAGS).map(([k, v]) => [k, v.label])),
  brainrot: 'Brainrot', meo: 'Mèo', 'sinh-vien': 'Sinh Viên', 'tong-tai': 'Tổng Tài', doraemon: 'Doraemon', 'phong-an': 'Phong Ấn',
};

function storage(): Storage | null {
  try { return localStorage; } catch { return null; }
}

/** `names`: tag hệ → tên (systemNames). Có thì cửa hàng có pack cho mọi hệ; không thì dùng danh sách PACKS cũ. */
export function mountGachaApp(root: HTMLElement, catalog: GachaCard[], names?: Map<string, string>): { refresh: () => void } {
  const byId = new Map(catalog.map((c) => [c.id, c]));
  const active = catalog.filter(c => !HELD.has(c.id));
  const PACKS = (names ? G.packsFor(catalog, names) : G.PACKS).filter(p => catalog.some(p.filter));
  const tagName = (t: string) => names?.get(t) ?? TAG_NAMES[t] ?? t;
  const sets = [...new Set(catalog.map((c) => c.set))];
  let s = G.load(storage());
  const persist = () => G.save(storage(), s);
  // lá nổi bật trên mặt gói: UR có ATK cao nhất của pool
  const featured = (p: G.PackDef) =>
    catalog.filter(p.filter).sort((a, b) => RANK[b.rarity] - RANK[a.rarity] || Number(!!b.image) - Number(!!a.image) || (b.atk ?? 0) - (a.atk ?? 0))[0];
  const bestFinish = (id: string): G.Finish =>
    (Object.keys(s.cards[id] ?? {}) as G.Finish[]).sort((a, b) => FRANK[b] - FRANK[a])[0] ?? 'base';

  root.innerHTML = `
    <header class="ga-bar">
      <h1 class="meme-title">Cửa hàng Meme</h1>
      <div class="ga-wallet" aria-live="polite"></div>
    </header>
    <main class="ga md-frame">
      <nav class="ga-tabs" aria-label="Các mục mở pack"></nav>
      <section data-tab="shop"></section>
      <section data-tab="coll" hidden></section>
      <section data-tab="craft" hidden></section>
      <section data-tab="finish" hidden></section>
    </main>`;
  enableTilt(root);
  const wallet = root.querySelector<HTMLElement>('.ga-wallet')!;
  const sec = (t: string) => root.querySelector<HTMLElement>(`[data-tab="${t}"]`)!;
  const TABS: [string, string][] = [['shop', 'Pack'], ['coll', 'Bộ sưu tập'], ['craft', 'Chế tạo'], ['finish', 'Finish']];
  let tab = 'shop';
  const tabs = root.querySelector<HTMLElement>('.ga-tabs')!;
  tabs.innerHTML = TABS.map(([k, l]) => `<button type="button" data-t="${k}">${l}</button>`).join('');
  tabs.addEventListener('click', (e) => {
    const t = (e.target as HTMLElement).closest<HTMLElement>('[data-t]')?.dataset.t;
    if (t) { tab = t; try { localStorage.setItem('meme-duel:gacha:tab', t); } catch { /* bỏ qua */ } render(); }
  });
  try { tab = localStorage.getItem('meme-duel:gacha:tab') ?? tab; } catch { /* bỏ qua */ }

  function toast(msg: string | (() => string)) {
    const el = document.createElement('div');
    el.className = 'ga-toast';
    if (typeof msg === 'string') el.textContent = msg;
    else bindText(el, msg);
    document.body.append(el);
    setTimeout(() => el.remove(), 2200);
  }

  function renderWallet() {
    const owned = active.filter((c) => G.copies(s, c.id) > 0).length;
    wallet.innerHTML = `
      <span class="ga-coin" title="Like: tiền mở pack, nhận qua chơi">👍 <b></b> <small>Like</small></span>
      <span class="ga-coin" title="Bụi Meme: phá lá thừa để có, dùng để tạo lá">✨ <b></b> <small>Bụi</small></span>
      <span class="ga-coin" title="Số lá khác nhau đã có, trừ lá tạm rút">📚 ${owned}/${active.length}</span>`;
    const [likes, dust] = wallet.querySelectorAll('b');
    bindText(likes!, () => s.likes.toLocaleString(language()));
    bindText(dust!, () => s.dust.toLocaleString(language()));
  }

  function render() {
    renderWallet();
    for (const b of tabs.querySelectorAll<HTMLElement>('button')) b.classList.toggle('is-on', b.dataset.t === tab), b.setAttribute('aria-pressed', String(b.dataset.t === tab));
    for (const [k] of TABS) sec(k).hidden = k !== tab;
    ({ shop: renderShop, coll: renderColl, craft: renderCraft, finish: renderShow } as Record<string, () => void>)[tab]?.();
  }

  // ───────── Cửa hàng ─────────
  function renderShop() {
    const el = sec('shop');
    const sinceUR = G.PITY_UR - s.pity.sinceUR;
    const sinceSR = G.PITY_SR - s.pity.sinceSR;
    const starter = s.starter || !PACKS.some(p => p.id.startsWith('he:')) ? '' : `
      <div class="ga-starter panel">
        <b class="meme-title" style="font-size:var(--md-font-size-title)">Chọn bộ khởi đầu</b>
        <p class="ga-note">Người mới nhận miễn phí 1 bộ 40 lá của 1 hệ (lá N, R, SR; không có UR) để xây bộ và vào trận ngay. Chỉ chọn được 1 lần.</p>
        <div class="btns"><select aria-label="Hệ khởi đầu">${PACKS.filter((p) => p.id.startsWith('he:')).map((p) => `<option value="${p.id.slice(3)}">${esc(p.name.replace(/^Hệ /, ''))}</option>`).join('')}</select>
        <button class="btn btn--primary btn--sm" data-starter>Nhận bộ này</button></div>
      </div>`;
    el.innerHTML = `${starter}
      <div class="ga-earn panel">
        <span>Nhận Like khi chơi (giả lập):</span>
        <button class="btn btn--sm" data-earn="win">Thắng trận +${G.EARN.win}</button>
        <button class="btn btn--sm" data-earn="loss">Thua trận +${G.EARN.loss}</button>
        <button class="btn btn--sm" data-earn="mission">Nhiệm vụ ngày +${G.EARN.mission} (${s.day.missions}/${G.EARN.missionsPerDay})</button>
        <span data-today></span>
      </div>
      <p class="ga-note">Mỗi pack ${G.PACK_PRICE} Like, ${G.PACK_SIZE} lá. Lá 8 chắc chắn từ R. Bảo hiểm: SR+ chắc chắn sau <b>${Math.max(1, sinceSR)}</b> pack nữa, UR chắc chắn sau <b>${Math.max(1, sinceUR)}</b> pack nữa (đếm chung mọi pack). <a href="#" data-act="rates">Xem tỉ lệ</a></p>
      <div class="ga-packs" data-g="all"></div>
      <div class="ga-filters" style="margin-top:var(--md-space-24)"><h2 style="margin:0">Theo hệ</h2>
        <input type="search" data-k="packq" placeholder="Tìm hệ…" aria-label="Tìm pack theo hệ" value="${esc(packQ)}"></div>
      <div class="ga-packs" data-g="he"></div>`;
    bindText(el.querySelector('[data-today]')!, () => format('Hôm nay từ trận: {0}/{1}{2}', s.day.duelLikes,
      G.EARN.duelCapPerDay, s.day.firstWin ? '' : ' · ' + format('thắng đầu ngày +{0}', G.EARN.firstWin)));
    const q = packQ.trim().toLowerCase();
    for (const p of PACKS.filter((x) => !q || x.id === 'all' || x.name.toLowerCase().includes(q))) {
      const pool = catalog.filter(p.filter);
      const own = pool.filter((c) => G.copies(s, c.id) > 0).length;
      const tile = document.createElement('div');
      tile.className = 'ga-pack panel';
      tile.append(renderPack(p, featured(p)));
      tile.insertAdjacentHTML('beforeend', `
        <p>${esc(p.blurb)}<br>${pool.length} lá · ${RARITIES.map((r) => `${pool.filter((c) => c.rarity === r).length} ${r}`).join(' · ')}</p>
        <div class="ga-own" style="--p:${(own / pool.length) * 100}%">Đã có ${own}/${pool.length}<i></i></div>
        <div class="btns"><button class="btn btn--primary btn--sm" data-open="${p.id}" ${s.likes < G.PACK_PRICE ? 'disabled' : ''}>Mở 1 · ${G.PACK_PRICE}</button>
        <button class="btn btn--sm" data-ten="${p.id}" ${s.likes < G.PACK_PRICE * 10 ? 'disabled' : ''}>Mở 10</button></div>`);
      el.querySelector(`[data-g="${p.id === 'all' ? 'all' : 'he'}"]`)!.append(tile);
    }
    const pq = el.querySelector<HTMLInputElement>('[data-k="packq"]')!;
    pq.addEventListener('input', () => { packQ = pq.value; renderShop(); const n = sec('shop').querySelector<HTMLInputElement>('[data-k="packq"]')!; n.focus(); n.setSelectionRange(n.value.length, n.value.length); });
  }
  let packQ = '';

  function returnToShop(p: G.PackDef, action: 'open' | 'ten') {
    render();
    const shop = sec('shop');
    const next = shop.querySelector<HTMLButtonElement>(`[data-${action}="${CSS.escape(p.id)}"]:enabled`)
      ?? shop.querySelector<HTMLInputElement>('[data-k="packq"]');
    next?.focus();
  }

  async function openOne(p: G.PackDef) {
    const pulls = G.openPack(s, p, catalog);
    if (!pulls) return toast('Không đủ Like. Đấu thêm vài trận nhé!');
    persist();
    renderWallet();
    const next = await playOpening(p, featured(p), pulls, () => s.likes >= G.PACK_PRICE);
    if (next === 'again') return openOne(p);
    returnToShop(p, 'open');
  }

  function openTen(p: G.PackDef) {
    const all: G.Pull[] = [];
    for (let i = 0; i < 10; i++) { const r = G.openPack(s, p, catalog); if (!r) break; all.push(...r); }
    persist();
    all.sort((a, b) => RANK[b.card.rarity] - RANK[a.card.rarity] || FRANK[b.finish] - FRANK[a.finish]);
    const ov = document.createElement('dialog');
    ov.className = 'ga-ten';
    ov.setAttribute('aria-labelledby', 'ga-ten-title');
    ov.innerHTML = `<div class="ga-filters"><h2 id="ga-ten-title" style="margin:0">10 × ${esc(p.name)}</h2>
      <span class="ga-note" style="margin:0">${RARITIES.slice().reverse().map((r) => `${all.filter((x) => x.card.rarity === r).length} ${r}`).join(' · ')} · ${all.filter((x) => x.isNew).length} lá mới</span>
      <button class="btn btn--primary" style="margin-left:auto">Xong</button></div><div class="ga-grid"></div>`;
    const grid = ov.querySelector('.ga-grid')!;
    all.forEach((x, i) => {
      const cell = document.createElement('div');
      cell.className = 'ga-cell';
      cell.append(renderFinishCard(x.card, x.finish, 'md'));
      if (x.isNew) cell.insertAdjacentHTML('beforeend', '<span class="ga-n"><b>MỚI</b></span>');
      playOnDocument(cell, [{ opacity: 0, transform: 'scale(.6)' }, { opacity: 1, transform: 'none' }], {
        duration: motionTime('reveal'), delay: Math.min(i, 40) * motionTime('press') / 4,
        easing: motionEase('enter'), fill: 'backwards',
      });
      grid.append(cell);
    });
    enableTilt(ov);
    ov.querySelector('button')!.addEventListener('click', () => ov.close());
    ov.addEventListener('close', () => { ov.remove(); returnToShop(p, 'ten'); }, { once: true });
    document.body.append(ov);
    ov.showModal();
    fitCards(ov);
  }

  function showRates() {
    const d = document.createElement('dialog');
    d.setAttribute('aria-labelledby', 'ga-rates-title');
    d.innerHTML = `<h2 id="ga-rates-title">Tỉ lệ mỗi ô</h2>
      <table class="ga-rates"><tr><th></th>${RARITIES.slice().reverse().map((r) => `<th>${r}</th>`).join('')}</tr>
      <tr><td>Lá 1–7</td>${(['UR', 'SR', 'R', 'N'] as Rarity[]).map((r) => `<td>${(G.SLOT_RATES.normal[r] * 100).toFixed(1)}%</td>`).join('')}</tr>
      <tr><td>Lá 8</td>${(['UR', 'SR', 'R', 'N'] as Rarity[]).map((r) => `<td>${(G.SLOT_RATES.last[r] * 100).toFixed(1)}%</td>`).join('')}</tr></table>
      <h3 style="margin-top:var(--md-space-12)">Finish</h3>
      <table class="ga-rates"><tr><th></th>${G.FINISHES.slice(1).map((f) => `<th>${G.FINISH_LABEL[f]}</th>`).join('')}</tr>
      ${RARITIES.map((r) => `<tr><td>${r}</td>${G.FINISHES.slice(1).map((f) => `<td>${G.FINISH_RATES[r][f] ? (G.FINISH_RATES[r][f]! * 100).toFixed(1) + '%' : '—'}</td>`).join('')}</tr>`).join('')}</table>
      <p class="ga-note" style="margin-top:var(--md-space-8)">Pack theo hệ không đủ bậc nào thì rơi xuống bậc thấp hơn gần nhất. Bảo hiểm: ${G.PITY_SR} pack không SR → lá 8 thành SR; ${G.PITY_UR} pack không UR → lá 8 thành UR.</p>
      <form method="dialog"><button class="btn">Đóng</button></form>`;
    document.body.append(d);
    d.addEventListener('close', () => d.remove());
    d.showModal();
  }

  sec('shop').addEventListener('click', (e) => {
    const t = e.target as HTMLElement;
    const open = t.closest<HTMLElement>('[data-open]')?.dataset.open;
    const ten = t.closest<HTMLElement>('[data-ten]')?.dataset.ten;
    const earn = t.closest<HTMLElement>('[data-earn]')?.dataset.earn;
    if (open) openOne(PACKS.find((p) => p.id === open)!);
    if (ten) openTen(PACKS.find((p) => p.id === ten)!);
    if (t.closest('[data-act="rates"]')) { e.preventDefault(); showRates(); }
    const tag = t.closest('[data-starter]') ? sec('shop').querySelector<HTMLSelectElement>('.ga-starter select')!.value : '';
    if (tag) {
      const name = PACKS.find((p) => p.id === 'he:' + tag)!.name;
      const deck = G.starterDeck(catalog, tag);
      const n = [...deck.values()].reduce((a, b) => a + b, 0);
      if (confirm(format('Nhận bộ khởi đầu {0}: {1} lá ({2} lá khác nhau)? Chỉ chọn được 1 lần.', phrase(name), n, deck.size)) && G.claimStarter(s, catalog, tag)) {
        persist();
        toast(`Đã nhận bộ ${name}. Xem ở Bộ sưu tập.`);
        render();
      }
    }
    if (earn) {
      const got = earn === 'mission' ? G.earnMission(s) : G.earnDuel(s, earn === 'win');
      persist();
      toast(got ? `+${got} Like` : 'Hôm nay đã chạm trần, mai quay lại nhé');
      render();
    }
  });

  // ───────── Bộ sưu tập ─────────
  const f = { q: '', rar: new Set<Rarity>(), tag: '', own: '', set: '' };
  function cardGrid(list: GachaCard[]): HTMLElement {
    const grid = document.createElement('div');
    grid.className = 'ga-grid';
    for (const c of list) {
      const n = G.copies(s, c.id);
      const held = HELD.has(c.id);
      const cell = document.createElement('div');
      cell.className = 'ga-cell' + (n ? '' : ' is-missing');
      cell.dataset.id = c.id;
      cell.tabIndex = 0;
      cell.setAttribute('role', 'button');
      bindAttribute(cell, 'aria-label', () => format('{0}, {1}, có {2} bản{3}', c.name, c.rarity, n, held ? ', ' + word('tạm rút') : ''));
      cell.append(renderFinishCard(c, n ? bestFinish(c.id) : 'base', 'md'));
      const fins = Object.keys(s.cards[c.id] ?? {}).filter((k) => k !== 'base').length;
      cell.insertAdjacentHTML('beforeend', `<span class="ga-n">${held ? 'Tạm rút · ' : ''}${n ? `<b>×${n}</b>` : 'chưa có'}${fins ? ` <span class="f">◆${fins}</span>` : ''}</span>`);
      grid.append(cell);
    }
    grid.addEventListener('click', (e) => { const id = (e.target as HTMLElement).closest<HTMLElement>('.ga-cell')?.dataset.id; if (id) detail(byId.get(id)!); });
    grid.addEventListener('keydown', (e) => { if (e.key === 'Enter') { const id = (e.target as HTMLElement).closest<HTMLElement>('.ga-cell')?.dataset.id; if (id) detail(byId.get(id)!); } });
    return grid;
  }

  function filtered(): GachaCard[] {
    const q = f.q.trim().toLowerCase();
    const match = printMatcher(q);
    // Only show archived entries to owners of a legacy copy.
    return catalog
      .filter((c) => (!HELD.has(c.id) || G.copies(s, c.id) > 0)
        && match(c.code, !q || c.name.toLowerCase().includes(q) || c.code.toLowerCase().includes(q))
        && (!f.rar.size || f.rar.has(c.rarity)) && (!f.tag || c.tags.includes(f.tag) || (f.tag === '-' && !c.tags.length))
        && (!f.set || c.set === f.set)
        && (!f.own || (f.own === 'have' ? G.copies(s, c.id) > 0
          : !HELD.has(c.id) && (f.own === 'miss' ? G.copies(s, c.id) === 0 : G.copies(s, c.id) > G.MAX_COPIES))))
      .sort((a, b) => Number(G.copies(s, b.id) > 0) - Number(G.copies(s, a.id) > 0) || RANK[b.rarity] - RANK[a.rarity] || a.code.localeCompare(b.code, 'vi', { numeric: true }));
  }

  function renderColl() {
    const el = sec('coll');
    const tags = [...new Set(catalog.flatMap((c) => c.tags))];
    el.innerHTML = `
      <div class="ga-filters">
        <input type="search" placeholder="Tìm tên / mã…" aria-label="Tìm lá" value="${esc(f.q)}">
        ${RARITIES.slice().reverse().map((r) => `<button class="chip ${f.rar.has(r) ? 'is-on' : ''}" data-r="${r}">${r}</button>`).join('')}
        <select data-k="tag" aria-label="Hệ"><option value="">Mọi hệ</option>${tags.map((t) => `<option value="${t}" ${f.tag === t ? 'selected' : ''}>${esc(tagName(t))}</option>`).join('')}<option value="-" ${f.tag === '-' ? 'selected' : ''}>Trung lập</option></select>
        <select data-k="set" aria-label="Đợt"><option value="">Mọi đợt</option>${sets.map((x) => `<option ${f.set === x ? 'selected' : ''}>${x}</option>`).join('')}</select>
        <select data-k="own" aria-label="Sở hữu"><option value="">Tất cả</option><option value="have" ${f.own === 'have' ? 'selected' : ''}>Đã có</option><option value="miss" ${f.own === 'miss' ? 'selected' : ''}>Chưa có</option><option value="extra" ${f.own === 'extra' ? 'selected' : ''}>Dư (>3)</option></select>
        <span style="margin-left:auto;display:flex;gap:var(--md-space-4)">
          <button class="btn btn--sm" data-act="export">Xuất bộ sưu tập</button>
          <label class="btn btn--sm">Nhập…<input type="file" accept="application/json,.json" hidden></label>
          <button class="btn btn--sm btn--ghost" data-act="reset">Chơi lại từ đầu</button>
        </span>
      </div>
      <p class="ga-note">Bộ sưu tập lưu trong trình duyệt này (localStorage). Đổi máy thì xuất ra file rồi nhập ở máy kia. Bấm lá để xem chi tiết. Lá tạm rút vẫn giữ nguyên số bản đã có và chỉ cho xem.</p>`;
    el.insertAdjacentHTML('beforeend', `<p class="ga-note" data-count></p><div data-grid></div>`);
    const draw = () => {
      const list = filtered();
      el.querySelector('[data-count]')!.textContent = `${list.length} lá`;
      const box = el.querySelector<HTMLElement>('[data-grid]')!;
      // shortcut: vẽ theo trang 120 lá (kho 1300+ lá, mỗi lá là cả khung DOM); đổi sang lưới ảo nếu sau này chậm
      box.replaceChildren(cardGrid(list.slice(0, page * PAGE)));
      if (list.length > page * PAGE) {
        const more = document.createElement('button');
        more.className = 'btn ga-more';
        more.textContent = `Xem thêm (${list.length - page * PAGE} lá)`;
        more.onclick = () => { page++; draw(); };
        box.append(more);
      }
    };
    page = 1;
    draw();
    const q = el.querySelector<HTMLInputElement>('input[type=search]')!;
    q.addEventListener('input', () => { f.q = q.value; page = 1; draw(); });
  }
  const PAGE = 120;
  let page = 1;

  sec('coll').addEventListener('click', (e) => {
    const t = e.target as HTMLElement;
    const r = t.closest<HTMLElement>('[data-r]')?.dataset.r as Rarity | undefined;
    if (r) { f.rar.has(r) ? f.rar.delete(r) : f.rar.add(r); renderColl(); }
    const act = t.closest<HTMLElement>('[data-act]')?.dataset.act;
    if (act === 'export') {
      const blob = new Blob([JSON.stringify(s, null, 1)], { type: 'application/json' });
      const a = Object.assign(document.createElement('a'), { href: URL.createObjectURL(blob), download: `meme-duel-bo-suu-tap-${G.today()}.json` });
      a.click();
      setTimeout(() => URL.revokeObjectURL(a.href), 1000);
    }
    if (act === 'reset' && confirm(word('Xoá toàn bộ bộ sưu tập trong trình duyệt này và bắt đầu lại với 1000 Like? Nên xuất file trước.'))) {
      s = G.fresh(); persist(); render();
    }
  });
  sec('coll').addEventListener('change', async (e) => {
    const t = e.target as HTMLInputElement | HTMLSelectElement;
    if (t instanceof HTMLInputElement && t.type === 'file' && t.files?.[0]) {
      try {
        const next = G.parseSave(await t.files[0].text());
        if (!confirm(format('Nhập bộ sưu tập {0} lá, {1} Like? Bộ hiện tại sẽ bị thay.', Object.keys(next.cards).length, next.likes))) return;
        s = next; persist(); render(); toast('Đã nhập bộ sưu tập');
      } catch (err) { toast(err instanceof SyntaxError ? 'File không phải JSON.' : (err as Error).message); }
      return;
    }
    const k = (t as HTMLElement).dataset.k as 'tag' | 'own' | 'set' | undefined;
    if (k) { f[k] = t.value; renderColl(); }
  });

  // ───────── Chi tiết lá (xem, phá, tạo) ─────────
  function detail(c: GachaCard, shown?: G.Finish) {
    const fin = shown ?? (G.copies(s, c.id) ? bestFinish(c.id) : 'base');
    const d = document.createElement('dialog');
    d.className = 'ga-detail';
    const own = s.cards[c.id] ?? {};
    const held = HELD.has(c.id);
    d.innerHTML = `<form method="dialog" class="x"><button class="btn btn--sm btn--ghost" aria-label="Đóng">✕</button></form>
      <div class="wrap"><div class="pic"></div><div class="side">
        <b class="meme-title" style="font-size:var(--md-font-size-title)">${esc(c.name)}</b>
        <div>${c.code} · <b>${c.rarity}</b> · đợt ${c.set}</div>
        <div class="ga-note" data-reason style="margin:0"></div>
        ${held ? '<p class="ga-note"><b>Tạm rút</b> · Đang đối chiếu nguồn meme. Bạn vẫn giữ bản cũ nhưng chưa thể tạo, phá hoặc dùng lá này trong ván mới.</p>'
          : c.meme ? `<div class="ga-note" style="margin:0">Meme gốc: ${esc(c.meme)}</div>` : ''}
        <div>Đang có: <b>${G.copies(s, c.id)}</b><span data-owned></span></div>
        <div class="fin">${G.FINISHES.filter((x) => own[x] || x === 'base').map((x) => `<button class="chip ${x === fin ? 'is-on' : ''}" data-show="${x}">${G.FINISH_LABEL[x]}</button>`).join('')}</div>
        ${held ? '' : `<div class="row">${G.FINISHES.filter((x) => own[x]).map((x) => `<button class="btn btn--sm btn--danger" data-dis="${x}">Phá 1 ${G.FINISH_LABEL[x]} → +${Math.round(G.DUST_FROM[c.rarity] * G.FINISH_DUST_MUL[x])} ✨</button>`).join('')}</div>
        <div class="row"><button class="btn btn--primary btn--sm" data-craft ${s.dust < G.DUST_COST[c.rarity] || G.copies(s, c.id) >= G.MAX_COPIES ? 'disabled' : ''}>Tạo 1 bản · ${G.DUST_COST[c.rarity]} ✨</button>
        <span class="ga-note" style="margin:0">Bạn có ${s.dust} ✨</span></div>`}
      </div></div>`;
    d.querySelector('.pic')!.append(renderFinishCard(c, fin, 'lg', false));
    originalText(d.querySelector('.side')!, c.text || c.flavor, c.pendulumText);
    bindText(d.querySelector('[data-reason]')!, () => {
      const translated = word(c.why);
      const why = translated === c.why ? c.why.split(', ').map(word).join(', ') : translated;
      return format('Vì sao {0}: {1}', c.rarity, why);
    });
    bindText(d.querySelector('[data-owned]')!, () => format('/{0} bản {1}', G.MAX_COPIES,
      G.FINISHES.filter(x => own[x]).map(x => '· ' + word(G.FINISH_LABEL[x]) + ' ×' + own[x]).join(' ')));
    for (const button of d.querySelectorAll<HTMLButtonElement>('[data-dis]')) {
      const x = button.dataset.dis as G.Finish;
      bindText(button, () => format('Phá 1 {0} → +{1} ✨', word(G.FINISH_LABEL[x]), Math.round(G.DUST_FROM[c.rarity] * G.FINISH_DUST_MUL[x])));
    }
    enableTilt(d);
    d.addEventListener('click', (e) => {
      const t = e.target as HTMLElement;
      const show = t.closest<HTMLElement>('[data-show]')?.dataset.show as G.Finish | undefined;
      const dis = t.closest<HTMLElement>('[data-dis]')?.dataset.dis as G.Finish | undefined;
      if (show) return again(show);
      if (dis && G.dismantle(s, c, dis)) { persist(); toast(`Đã phá, +${Math.round(G.DUST_FROM[c.rarity] * G.FINISH_DUST_MUL[dis])} ✨`); again(); }
      if (t.closest('[data-craft]')) { const got = G.craft(s, c); if (got) { persist(); toast(() => got === 'base' ? format('Đã tạo {0}', c.name) : format('Đã tạo {0} — ra {1}!', c.name, word(G.FINISH_LABEL[got]))); again(got); } }
    });
    function again(x?: G.Finish) { d.close(); detail(c, x); }
    d.addEventListener('close', () => { d.remove(); if (!document.querySelector('.ga-detail')) render(); });
    document.body.append(d);
    d.showModal();
    fitCards(d); // lá trong dialog chỉ đo được kích thước sau khi hiện
  }

  // ───────── Chế tạo ─────────
  function renderCraft() {
    const el = sec('craft');
    const extra = active.reduce((a, c) => a + Math.max(0, G.copies(s, c.id) - G.MAX_COPIES), 0);
    el.innerHTML = `<div class="ga-craft"><div class="panel">
      <h3>Bụi Meme ✨ ${s.dust}</h3>
      <p class="ga-note">Phá lá thừa để lấy Bụi, dùng Bụi tạo đúng lá bạn cần. Lá tạo ra cũng có thể trúng finish như mở pack.</p>
      <table class="ga-rates"><tr><th>Bậc</th><th>Phá được</th><th>Tạo tốn</th></tr>
      ${RARITIES.map((r) => `<tr><td><b>${r}</b></td><td>${G.DUST_FROM[r]}</td><td>${G.DUST_COST[r]}</td></tr>`).join('')}</table>
      <p class="ga-note" style="margin-top:var(--md-space-8)">Bản có finish phá được nhiều hơn: Bóng ×1,5 · Hoàng Gia ×3 · Vàng Kim ×5 · Khung Meme ×8.</p>
      <button class="btn btn--danger" data-act="extras" ${extra ? '' : 'disabled'}>Phá ${extra} bản dư quá 3 (giữ bản có finish)</button>
      </div><div><p class="ga-note">Lá còn thiếu (chưa đủ ${G.MAX_COPIES} bản). Bấm để tạo.</p></div></div>`;
    const list = active.filter((c) => G.copies(s, c.id) < G.MAX_COPIES)
      .sort((a, b) => Number(G.copies(s, b.id) > 0) - Number(G.copies(s, a.id) > 0) || RANK[b.rarity] - RANK[a.rarity]);
    el.querySelector('.ga-craft > div:last-child')!.append(cardGrid(list.slice(0, 120)));
  }
  sec('craft').addEventListener('click', (e) => {
    if ((e.target as HTMLElement).closest('[data-act="extras"]')) {
      const got = G.dismantleExtras(s, active); persist(); toast(`+${got} ✨`); render();
    }
  });

  // ───────── Xem finish ─────────
  const showcase = active.filter(c => RANK[c.rarity] >= 2);
  let showId = showcase.find(c => c.code === 'Q20')?.id ?? showcase[0]?.id;
  function renderShow() {
    const el = sec('finish');
    const c = byId.get(showId);
    if (!c) { el.textContent = 'Chưa có lá phù hợp để xem hiệu ứng.'; return; }
    el.innerHTML = `<div class="ga-filters">
      <select aria-label="Chọn lá">${showcase.map((x) => `<option value="${x.id}" ${x.id === showId ? 'selected' : ''}>${esc(x.name)} (${x.rarity})</option>`).join('')}</select>
      <button class="btn btn--sm" data-act="gyro">Nghiêng điện thoại (gyroscope)</button>
      <span class="ga-note" style="margin:0">Rê chuột / kéo ngón tay trên lá để nghiêng.</span></div>
      <div class="ga-show"></div>`;
    const DESC: Record<G.Finish, string> = {
      base: 'Giữ viền theo độ hiếm của lá.',
      glossy: 'Thêm một đường viền ánh ngọc trai.',
      royal: 'Viền lăng kính xanh tím, chỉ có ở SR và UR.',
      gold: 'Viền dát vàng đổi sắc khi nghiêng, chỉ có ở SR và UR.',
      meme: 'Viền cầu vồng nhiều màu, chỉ có ở UR với tỉ lệ khoảng 0,4%.',
    };
    for (const x of G.FINISHES) {
      const fig = document.createElement('figure');
      fig.append(renderFinishCard(c, x, 'lg', false));
      fig.insertAdjacentHTML('beforeend', `<figcaption><b>${G.FINISH_LABEL[x]}</b>${DESC[x]}</figcaption>`);
      el.querySelector('.ga-show')!.append(fig);
    }
    el.querySelector('select')!.addEventListener('change', (e) => { showId = (e.target as HTMLSelectElement).value; renderShow(); });
    el.querySelector('[data-act="gyro"]')!.addEventListener('click', async () => toast((await enableGyro()) ? 'Đã bật: nghiêng máy để xem' : 'Máy này không có hoặc không cho dùng gyroscope'));
  }

  render();
  return { refresh: render };
}
