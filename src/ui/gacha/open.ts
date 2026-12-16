import { measuredLength, motionEase, motionTime, playOnDocument, themeColor } from '../../../design/tokens/runtime';
import './open.css';
import { renderCard, fitCards } from '../card';
import type { GachaCard, Rarity } from './catalog';
import type { PackDef, Pull } from './gacha';
import { enableTilt, renderFinishCard } from './finish';
import { FINISH_LABEL } from './gacha';

const esc = (s: string) => s.replace(/[&<>"]/g, (ch) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[ch]!);
const wait = (ms: number) => new Promise((r) => setTimeout(r, ms));
const reduce = () => matchMedia('(prefers-reduced-motion: reduce)').matches;
const RANK: Record<Rarity, number> = { N: 0, R: 1, SR: 2, UR: 3 };

/** Gói bài: mặt tiền là lá nổi bật nhất của pack. Dùng ở màn chọn pack và màn mở. */
export function renderPack(pack: PackDef, featured?: GachaCard): HTMLElement {
  const el = document.createElement('div');
  el.className = 'gp';
  el.style.setProperty('--hue', String(pack.hue));
  el.innerHTML = `<div class="gp-body"><b class="gp-logo">MEME DUEL</b><div class="gp-face"></div><span class="gp-name">${esc(pack.name)}</span></div><div class="gp-top"></div><i class="gp-cut"></i>`;
  const face = el.querySelector('.gp-face')!;
  // có ảnh meme thì in ảnh lên gói như bìa booster; chưa có ảnh thì in cả lá nhỏ
  if (featured?.image) {
    face.innerHTML = `<div class="gp-art"><img src="${esc(featured.image)}" alt="" draggable="false" onerror="this.parentElement.remove()"><i></i></div>`;
  } else if (featured) face.append(renderCard(featured, { size: 'sm' }));
  return el;
}

/** Bắn hạt (kim tuyến / tia) từ tâm phần tử `at`, vẽ trong `layer`. Không có hạt khi giảm chuyển động. */
function sparks(layer: HTMLElement, at: HTMLElement, colors: string[], n: number, spread = 160) {
  if (reduce()) return;
  const lr = layer.getBoundingClientRect();
  const r = at.getBoundingClientRect();
  const x0 = r.left + r.width / 2 - lr.left;
  const y0 = r.top + r.height / 2 - lr.top;
  for (let i = 0; i < n; i++) {
    const p = document.createElement('i');
    p.className = 'go-spark';
    const size = 3 + Math.random() * 6;
    p.style.cssText = `left:${measuredLength(x0)};top:${measuredLength(y0)};width:${measuredLength(size)};height:${measuredLength(size * (Math.random() < 0.5 ? 1 : 2.4))};background:${colors[i % colors.length]}`;
    layer.append(p);
    const a = Math.random() * Math.PI * 2;
    const d = spread * (0.4 + Math.random() * 0.8);
    playOnDocument(p,
      [{ transform: 'translate(-50%,-50%) scale(1) rotate(0)', opacity: 1 },
        { transform: `translate(calc(-50% + ${measuredLength(Math.cos(a) * d)}), calc(-50% + ${measuredLength(Math.sin(a) * d + 40)})) scale(.4) rotate(${Math.random() * 720}deg)`, opacity: 0 }],
      { duration: motionTime('event'), easing: motionEase('enter'), fill: 'forwards' },
    ).finished.then(() => p.remove());
  }
}
const GOLD = [themeColor('text'), themeColor('warning'), themeColor('warning'), themeColor('text')];
const RAINBOW = [themeColor('danger'), themeColor('warning'), themeColor('success'), themeColor('info'), themeColor('opponent'), themeColor('text')];

export function renderBack(_rarity?: Rarity): HTMLElement {
  const el = document.createElement('div');
  el.className = 'cb';
  return el;
}

/**
 * Vỏ gói báo hiệu chung. Mỗi lá chỉ có mặt trước và độ hiếm sau khi người chơi lật.
 * Trả về khi người chơi bấm "Xong" hoặc "Mở tiếp" (giá trị: 'again' | 'done').
 */
export function playOpening(pack: PackDef, featured: GachaCard | undefined, pulls: Pull[], canAgain: () => boolean): Promise<'again' | 'done'> {
  return new Promise((resolve) => {
    const best = Math.max(...pulls.map((p) => RANK[p.card.rarity]));
    const root = document.createElement('dialog');
    root.className = 'go';
    root.setAttribute('aria-label', `Mở ${pack.name}`);
    root.innerHTML = `
      <div class="go-head"><b class="meme-title" style="font-size:var(--md-font-size-title)">${esc(pack.name)}</b><button class="btn btn--ghost" data-act="skip">Bỏ qua ⏭</button></div>
      <div class="go-stage"></div>
      <div class="go-foot"><p class="go-hint">Vuốt ngang mép trên gói hoặc bấm Mở pack.</p><button class="btn btn--primary" data-act="tear">Mở pack</button></div>
      <i class="go-flash"></i>`;
    document.body.append(root);
    root.showModal();
    const stage = root.querySelector<HTMLElement>('.go-stage')!;
    const foot = root.querySelector<HTMLElement>('.go-foot')!;
    const flash = (o = 0.9, ms = motionTime('event')) => playOnDocument(root.querySelector('.go-flash')!, [{ opacity: o }, { opacity: 0 }], { duration: ms, easing: motionEase('enter') });
    let skipped = false;

    // ── 1. Gói + hào quang (có 35% "nâng cấp" muộn để tạo hồi hộp) ──
    const gp = renderPack(pack, featured);
    stage.append(gp);
    playOnDocument(gp, [{ transform: 'translateY(var(--md-space-32)) scale(.9)', opacity: 0 }, { transform: 'none', opacity: 1 }], { duration: motionTime('event'), easing: motionEase('enter') });
    const aura = (lv: number) => {
      gp.classList.toggle('gp--aura-gold', lv === 2);
      gp.classList.toggle('gp--aura-rainbow', lv === 3);
    };
    const late = best >= 2 && Math.random() < 0.35;
    aura(late ? best - 1 : best);
    if (late) setTimeout(() => { if (!torn) { aura(best); flash(0.5, motionTime('reveal')); playOnDocument(gp, [{ transform: 'scale(1.08)' }, { transform: 'none' }], { duration: motionTime('reveal') }); } }, 2 * motionTime('event'));

    // ── 2. Xé: kéo ngang ≥55% bề rộng, hoặc bấm ──
    let torn = false;
    let startX: number | null = null;
    let moved = false;
    gp.addEventListener('pointerdown', (e) => { startX = e.clientX; moved = false; gp.setPointerCapture(e.pointerId); });
    gp.addEventListener('pointermove', (e) => {
      if (startX === null || torn) return;
      const p = Math.min(1, Math.abs(e.clientX - startX) / gp.offsetWidth);
      if (p > 0.05) moved = true;
      gp.style.setProperty('--tear', String(p));
      if (p > 0.55) tear();
    });
    gp.addEventListener('pointerup', () => { if (!moved) tear(); else if (!torn) gp.style.setProperty('--tear', '0'); startX = null; });

    async function tear() {
      if (torn) return;
      torn = true;
      gp.style.setProperty('--tear', '1');
      const top = gp.querySelector<HTMLElement>('.gp-top')!;
      playOnDocument(top, [{ transform: 'none' }, { transform: 'translate(60%, -160%) rotate(28deg)', opacity: 0 }], { duration: motionTime('event'), easing: motionEase('enter'), fill: 'forwards' });
      gp.classList.add('is-torn');
      flash(best === 3 ? 1 : 0.6);
      if (!skipped) sparks(root, top, best === 3 ? RAINBOW : best === 2 ? GOLD : [themeColor('text'), themeColor('text'), themeColor('info')], best >= 2 ? 40 : 18, 220);
      await wait(skipped ? 0 : motionTime('reveal'));
      playOnDocument(gp, [{ transform: 'none', opacity: 1 }, { transform: 'translateY(55%) scale(.9)', opacity: 0 }], { duration: motionTime('event'), easing: motionEase('exit'), fill: 'forwards' });
      await wait(skipped ? 0 : motionTime('exit'));
      deal();
    }

    // ── 3. Mọi lá úp dùng chung một lưng và cùng nhãn đọc màn hình ──
    const cells: HTMLElement[] = [];
    function deal() {
      gp.remove();
      const grid = document.createElement('div');
      grid.className = 'go-grid';
      stage.append(grid);
      pulls.forEach((_, i) => {
        const cell = document.createElement('div');
        cell.className = 'gf';
        cell.tabIndex = 0;
        cell.setAttribute('role', 'button');
        cell.setAttribute('aria-label', `Lá úp ${i + 1}. Bấm để lật`);
        const inner = document.createElement('div');
        inner.className = 'gf-in';
        const back = renderBack();
        back.classList.add('gf-back');
        inner.append(back);
        cell.append(inner);
        cell.addEventListener('click', () => flip(i));
        cell.addEventListener('keydown', (e) => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); flip(i); } });
        grid.append(cell);
        cells.push(cell);
      });
      // bay từ tâm gói ra vị trí
      const gr = grid.getBoundingClientRect();
      cells.forEach((c, i) => {
        const r = c.getBoundingClientRect();
        const dx = gr.left + gr.width / 2 - (r.left + r.width / 2);
        const dy = gr.top + gr.height / 2 - (r.top + r.height / 2);
        playOnDocument(c, [{ transform: `translate(${measuredLength(dx)}, ${measuredLength(dy)}) scale(.3) rotate(${(i - 3.5) * 8}deg)`, opacity: 0 }, { transform: 'none', opacity: 1 }],
          { duration: skipped ? 0 : motionTime('event'), delay: skipped ? 0 : i * motionTime('press'), easing: motionEase('enter'), fill: 'backwards' });
      });
      setFoot(`<p class="go-hint">Bấm từng lá để lật và xem độ hiếm.</p><button class="btn btn--primary" data-act="all">Lật tất cả</button>`);
      if (skipped) flipAll(true);
    }

    // ── 4. Lật ──
    const flipped = new Set<number>();
    let previews = Promise.resolve();
    let dismissPreview: (() => void) | undefined;
    let summarized = false;
    async function flip(i: number, fast = false) {
      if (flipped.has(i) || !root.open) return;
      flipped.add(i);
      const c = cells[i]!;
      const p = pulls[i]!;
      const front = document.createElement('div');
      front.className = 'gf-front';
      front.append(renderFinishCard(p.card, p.finish, 'md'));
      c.querySelector('.gf-in')!.append(front);
      if (p.isNew) c.insertAdjacentHTML('beforeend', '<b class="gf-new">MỚI</b>');
      c.classList.add('is-flipped');
      fitCards(c);
      c.setAttribute('aria-label', `${p.card.name}, ${p.card.rarity}`);
      // Hai lá có thể lật cùng lúc. Chỉ phóng to từng lá theo thứ tự bấm.
      const last = flipped.size === pulls.length;
      if (p.card.rarity === 'UR' && !fast) {
        const ready = wait(motionTime('event'));
        previews = previews.then(() => ready).then(() => {
          if (!skipped && root.open) return spotlight(p);
        });
        await previews;
      } else if (last && !fast) await previews;
      if (last) done();
    }

    /** UR: phóng to lá ra giữa màn, nền tia sáng, chạm để cất. Khoảnh khắc "ra hàng" của mỗi lần mở. */
    function spotlight(p: Pull): Promise<void> {
      return new Promise((res) => {
        const previous = document.activeElement as HTMLElement | null;
        const behind = [root.querySelector<HTMLElement>('.go-head')!, stage, foot];
        const ov = document.createElement('div');
        ov.className = 'go-spot';
        ov.tabIndex = 0;
        ov.setAttribute('role', 'button');
        ov.setAttribute('aria-label', `${p.card.name}, UR. Bấm để tiếp tục`);
        ov.innerHTML = `<i class="go-rays"></i><div class="go-spot-card"></div>
          <div class="go-spot-cap"><b class="gc-badge gc-badge--UR">UR</b> <b class="meme-title">${esc(p.card.name)}</b>${p.finish !== 'base' ? ` <span>· ${esc(FINISH_LABEL[p.finish])}</span>` : ''}${p.isNew ? ' <span class="go-spot-new">MỚI</span>' : ''}</div>
          <p class="go-hint">Chạm để tiếp tục</p>`;
        ov.querySelector('.go-spot-card')!.append(renderFinishCard(p.card, p.finish, 'lg', false));
        root.append(ov);
        fitCards(ov);
        enableTilt(ov);
        for (const el of behind) el.inert = true;
        ov.focus({ preventScroll: true });
        let closing = false;
        const remove = () => {
          if (dismissPreview !== remove) return;
          dismissPreview = undefined;
          clearTimeout(t);
          ov.remove();
          for (const el of behind) el.inert = false;
          if (!skipped && previous?.isConnected) previous.focus({ preventScroll: true });
          res();
        };
        dismissPreview = remove;
        const close = () => {
          if (closing) return;
          closing = true;
          clearTimeout(t);
          playOnDocument(ov, [{ opacity: 1 }, { opacity: 0 }], { duration: motionTime('exit'), fill: 'forwards' }).finished.then(remove, remove);
        };
        const t = setTimeout(close, 4500);
        ov.addEventListener('click', close, { once: true });
        ov.addEventListener('keydown', e => {
          if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); close(); }
        });
      });
    }
    async function flipAll(fast = false) {
      for (let i = 0; i < pulls.length; i++) {
        if (flipped.has(i)) continue;
        // UR vẫn diễn đủ khi bấm "Lật tất cả" — đó là khoảnh khắc đáng xem
        const ur = pulls[i]!.card.rarity === 'UR';
        const f = flip(i, fast);
        if (ur && !fast) await f;
        else if (!fast) await wait(motionTime('feedback'));
      }
    }

    // ── 5. Tổng kết ──
    function done() {
      if (summarized || !root.open) return;
      summarized = true;
      const n = pulls.filter((p) => p.isNew).length;
      setFoot(`<p class="go-hint">${n} lá mới · ${pulls.filter((p) => p.finish !== 'base').length} lá có finish</p>
        <button class="btn" data-act="done">Xong</button>${canAgain() ? '<button class="btn btn--primary" data-act="again">Mở tiếp</button>' : ''}`);
      root.querySelector<HTMLButtonElement>('[data-act="skip"]')!.disabled = true;
      foot.querySelector<HTMLButtonElement>('[data-act="done"]')!.focus({ preventScroll: true });
    }
    function setFoot(html: string) { foot.innerHTML = html; }

    function skip() {
      skipped = true;
      dismissPreview?.();
      if (!torn) void tear();
      else if (flipped.size === pulls.length) done();
      else if (cells.length) void flipAll(true);
    }

    function finish(choice: 'again' | 'done') {
      root.close();
      root.remove();
      resolve(choice);
    }

    root.addEventListener('click', (e) => {
      const act = (e.target as HTMLElement).closest<HTMLElement>('[data-act]')?.dataset.act;
      if (act === 'tear') void tear();
      if (act === 'all') void flipAll();
      if (act === 'skip') skip();
      if (act === 'done' || act === 'again') finish(act);
    });
    root.addEventListener('cancel', (event) => {
      event.preventDefault();
      if (summarized) finish('done');
      else skip();
    });
  });
}
