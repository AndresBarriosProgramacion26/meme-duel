import type { Action } from '../src/engine';
import { measuredLength } from './tokens/runtime';

export interface DropPlan {
  targets: Map<HTMLElement, Action[]>;
  valid: () => boolean;
  start: () => void;
  drop: (target: HTMLElement, actions: Action[]) => void;
}

interface Gesture {
  id: number;
  source: HTMLElement;
  x: number;
  y: number;
  plan: DropPlan;
  ghost?: HTMLElement;
  hover?: HTMLElement;
}

// Chuột và cảm ứng giữ thao tác bấm cũ tới khi đã di chuyển đủ xa.
// Thả lá mở cùng menu hành động, không gửi lệnh thẳng tới máy luật.
export function mountCardDrag(stage: HTMLElement, prepare: (uid: number, source: HTMLElement) => DropPlan | undefined) {
  let motion: Gesture | undefined;
  let blockClick = false;
  let unblock = 0;

  function hit(plan: DropPlan, x: number, y: number) {
    // Dùng phần tử thật dưới con trỏ để tính cả phối cảnh, quái nằm ngang
    // và hộp thoại đang che sân.
    const under = document.elementFromPoint(x, y);
    if (under) for (const el of plan.targets.keys()) if (el.contains(under)) return el;
  }

  function cancel() {
    const current = motion;
    motion = undefined;
    if (!current) return;
    if (current.ghost) {
      current.ghost.remove();
      stage.classList.remove('is-dragging');
      for (const el of current.plan.targets.keys()) el.classList.remove('drop-allowed', 'drop-over');
      current.source.classList.remove('is-drag-source');
      // Một số trình duyệt cảm ứng phát thêm click sau pointerup.
      blockClick = true;
      unblock = window.setTimeout(() => { blockClick = false; }, 450);
    }
    if (current.source.hasPointerCapture(current.id)) current.source.releasePointerCapture(current.id);
  }

  document.addEventListener('pointerdown', e => {
    if (motion) { cancel(); return; }
    blockClick = false;
    clearTimeout(unblock);
    if (!e.isPrimary || e.button !== 0 || stage.inert) return;
    const el = e.target instanceof Element ? e.target.closest<HTMLElement>('.mc.is-playable[data-uid]') : null;
    if (!el || !stage.contains(el) || !el.closest('#board, #hand-me')) return;
    const plan = prepare(Number(el.dataset.uid), el);
    if (!plan?.targets.size) return;
    motion = { source: el, id: e.pointerId, x: e.clientX, y: e.clientY, plan };
  }, true);

  document.addEventListener('pointermove', e => {
    const m = motion;
    if (!m || e.pointerId !== m.id) return;
    if (!m.plan.valid() || !m.source.isConnected) return cancel();
    if (!m.ghost) {
      if (Math.hypot(e.clientX - m.x, e.clientY - m.y) < (e.pointerType === 'mouse' ? 6 : 10)) return;
      try { m.source.setPointerCapture(e.pointerId); } catch { cancel(); return; }
      m.plan.start();
      const ghost = m.source.cloneNode(true) as HTMLElement;
      ghost.classList.add('drag-card');
      ghost.classList.remove('mc--def', 'is-new', 'is-selected', 'is-playable');
      ghost.inert = true;
      ghost.setAttribute('aria-hidden', 'true');
      ghost.querySelectorAll('button').forEach(el => el.remove());
      delete ghost.dataset.uid;
      m.ghost = ghost;
      document.body.append(ghost);
      m.source.classList.add('is-drag-source');
      stage.classList.add('is-dragging');
      for (const el of m.plan.targets.keys()) el.classList.add('drop-allowed');
    }
    e.preventDefault();
    m.ghost.style.setProperty('--drag-x', measuredLength(e.clientX));
    m.ghost.style.setProperty('--drag-y', measuredLength(e.clientY));
    const hovered = hit(m.plan, e.clientX, e.clientY);
    if (hovered === m.hover) return;
    m.hover?.classList.remove('drop-over');
    m.hover = hovered;
    m.hover?.classList.add('drop-over');
  }, { passive: false });

  // Khi thả nhanh, Chromium có thể coi lần chạm kế tiếp là lệnh dừng
  // cuộn quán tính và nuốt cú bấm xác nhận. Chỉ chặn cử chỉ cuộn trong
  // lúc thực sự kéo lá, giữ cuộn mặc định ở hộp chọn và bảng đọc bài.
  for (const area of stage.querySelectorAll<HTMLElement>('#board, #hand-me')) {
    area.addEventListener('touchmove', e => {
      if (motion?.ghost && e.cancelable) e.preventDefault();
    }, { passive: false });
  }

  document.addEventListener('pointerup', e => {
    const m = motion;
    if (!m || e.pointerId !== m.id) return;
    if (!m.ghost) return cancel();
    e.preventDefault();
    const target = hit(m.plan, e.clientX, e.clientY);
    cancel();
    if (target && m.plan.valid()) m.plan.drop(target, m.plan.targets.get(target)!);
  }, true);
  document.addEventListener('click', e => {
    if (!blockClick || e.detail === 0) return;
    blockClick = false;
    e.preventDefault();
    e.stopImmediatePropagation();
  }, true);
  document.addEventListener('pointercancel', e => { if (motion?.id === e.pointerId) cancel(); });
  document.addEventListener('lostpointercapture', e => {
    if (motion?.id === e.pointerId && e.target === motion.source) cancel();
  });
  document.addEventListener('keydown', e => { if (e.key === 'Escape') cancel(); });
  document.addEventListener('visibilitychange', () => { if (document.hidden) cancel(); });
  window.addEventListener('blur', cancel);
  window.addEventListener('resize', cancel);
  return cancel;
}
