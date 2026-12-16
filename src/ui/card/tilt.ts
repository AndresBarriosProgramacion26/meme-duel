/** Input and timing shared by the card reader and the offline finish viewer.
 * A tap is still a tap. Only suppress the synthetic click after an actual drag. */
export function watchTilt(card: HTMLElement, paint: (seconds: number, x: number, y: number) => void,
  animate: () => boolean, reset: () => void = () => {}) {
  const motion = matchMedia('(prefers-reduced-motion: reduce)');
  card.classList.add('mc-inspect');
  let x = 0, y = 0, tx = 0, ty = 0;
  let down: { id: number; x: number; y: number; radius: number } | null = null;
  let dragged = false, suppressClick = false;
  let visible = false, raf = 0, lastTick = 0, lastPaint = -Infinity;
  let fixed = false;
  const reduced = () => fixed || motion.matches;
  function request() {
    if (visible && !raf) raf = requestAnimationFrame(tick);
  }
  function refresh() {
    lastPaint = -Infinity;
    request();
  }
  function tick(time: number) {
    raf = 0;
    if (!visible || !card.isConnected) return;
    const frozen = reduced();
    const weight = frozen ? 1 : 1 - Math.exp(-Math.min(time - lastTick, 56) * (down ? .024 : .014));
    lastTick = time;
    const moving = x !== tx || y !== ty;
    if (moving) {
      x += (tx - x) * weight;
      y += (ty - y) * weight;
      if (Math.hypot(tx - x, ty - y) < .002) { x = tx; y = ty; }
    }
    // A reduced-motion toggle can arrive between two capped idle frames.
    // Always draw its rest pose before suspending the frame loop.
    if (frozen || moving || time - lastPaint >= 1000 / 24 - 1) {
      paint(frozen ? .72 : time / 1000, x, y);
      lastPaint = time;
    }
    if (x !== tx || y !== ty || (animate() && !frozen)) request();
  }
  function rest() {
    tx = ty = 0;
    request();
  }
  function release(cancelled = false) {
    if (!down) return;
    const id = down.id;
    suppressClick = dragged && !cancelled;
    down = null;
    card.classList.remove('mc-held');
    window.removeEventListener('blur', abort);
    if (card.hasPointerCapture(id)) card.releasePointerCapture(id);
    rest();
  }
  function abort() { release(true); }
  function setView(dx: number, dy: number) {
    const radius = Math.max(1, Math.hypot(dx, dy));
    tx = dx / radius; ty = dy / radius;
    request();
  }
  function point(e: PointerEvent) {
    if (!down || e.pointerId !== down.id) return;
    const dx = e.clientX - down.x, dy = e.clientY - down.y;
    if (dx * dx + dy * dy > 49) dragged = true;
    if (!dragged) return;
    setView(dx / down.radius, dy / down.radius);
    e.preventDefault();
  }
  card.addEventListener('pointerdown', e => {
    if (e.button !== 0 || down || !e.isPrimary) return;
    suppressClick = dragged = false;
    down = { id: e.pointerId, x: e.clientX, y: e.clientY, radius: Math.max(32, card.offsetWidth * .49) };
    card.setPointerCapture(e.pointerId);
    card.classList.add('mc-held');
    window.addEventListener('blur', abort);
  });
  card.addEventListener('pointermove', point);
  card.addEventListener('pointerup', e => {
    if (down?.id !== e.pointerId) return;
    point(e); release();
  });
  for (const name of ['pointercancel', 'lostpointercapture'] as const) {
    card.addEventListener(name, e => { if (down?.id === e.pointerId) abort(); });
  }
  card.addEventListener('click', e => {
    if (!suppressClick || !e.detail) return;
    suppressClick = false;
    e.preventDefault(); e.stopImmediatePropagation();
  }, true);
  card.addEventListener('keydown', e => {
    if (e.key === 'Escape' && down) {
      release(); e.preventDefault(); e.stopPropagation();
    }
    if (down || !['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown'].includes(e.key)) return;
    e.preventDefault(); e.stopPropagation();
    setView(Number(e.key === 'ArrowRight') - Number(e.key === 'ArrowLeft'),
      Number(e.key === 'ArrowDown') - Number(e.key === 'ArrowUp'));
  });
  card.addEventListener('keyup', e => { if (!down && e.key.startsWith('Arrow')) rest(); });
  card.addEventListener('blur', rest);

  const size = new ResizeObserver(refresh);
  const observer = new IntersectionObserver(entries => {
    visible = entries[entries.length - 1].isIntersecting;
    if (visible) {
      size.observe(card);
      motion.addEventListener('change', refresh);
      refresh();
    } else {
      abort();
      size.disconnect();
      motion.removeEventListener('change', refresh);
      cancelAnimationFrame(raf);
      raf = 0;
      x = tx = y = ty = 0;
      reset();
      if (!card.isConnected) observer.disconnect();
    }
  });
  observer.observe(card);
  return {
    refresh,
    pause(on: boolean) {
      fixed = on;
      refresh();
    },
    dispose() {
      abort();
      observer.disconnect();
      size.disconnect();
      motion.removeEventListener('change', refresh);
      cancelAnimationFrame(raf);
      visible = false;
    },
  };
}