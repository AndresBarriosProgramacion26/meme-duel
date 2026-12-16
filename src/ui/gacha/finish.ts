import './finish.css';
import { renderCard } from '../card';
import type { CardSize } from '../card';
import type { GachaCard } from './catalog';
import type { Finish } from './gacha';
import { FINISH_LABEL } from './gacha';

/** Vẽ lá kèm lớp finish. Phần tử gốc `.gc` có data-id; nghiêng theo chuột nhờ `enableTilt`. */
export function renderFinishCard(card: GachaCard, finish: Finish, size: CardSize = 'md', badge = true): HTMLElement {
  const el = document.createElement('div');
  el.className = `gc gc--${finish}`;
  el.dataset.id = card.id;
  el.dataset.finish = finish;
  el.dataset.rarity = card.rarity;
  el.title = `${card.name} · ${card.rarity}${finish !== 'base' ? ' · ' + FINISH_LABEL[finish] : ''}`;
  const inner = document.createElement('div');
  inner.className = 'gc-in';
  // field/hand/detail của khung lá mới; size cũ: sm ↔ field, md ↔ hand, lg ↔ detail
  if (size === 'lg') el.classList.add('gc--inspect');
  inner.append(renderCard(card, { inspect: size === 'lg', mode: size === 'sm' ? 'field' : size === 'lg' ? 'detail' : 'hand' }));
  el.append(inner);
  if (badge) el.insertAdjacentHTML('beforeend', `<b class="gc-badge gc-badge--${card.rarity}">${card.rarity}</b>`);
  return el;
}

const reduce = () => matchMedia('(prefers-reduced-motion: reduce)').matches;

function setVars(el: HTMLElement, px: number, py: number) {
  const max = 10;
  el.style.setProperty('--rx', String(((px - 50) / 50) * max));
  el.style.setProperty('--ry', String(((py - 50) / 50) * max));
}

/** Nghiêng + ánh foil theo chuột/ngón tay cho mọi `.gc` trong `root` (ủy quyền sự kiện, gọi 1 lần). */
export function enableTilt(root: HTMLElement): void {
  root.addEventListener('pointermove', (e) => {
    const el = (e.target as HTMLElement).closest<HTMLElement>('.gc');
    if (!el || el.classList.contains('gc--base') || el.classList.contains('gc--inspect') || reduce()) return;
    const r = el.getBoundingClientRect();
    el.classList.add('is-active');
    setVars(el, ((e.clientX - r.left) / r.width) * 100, ((e.clientY - r.top) / r.height) * 100);
  });
  root.addEventListener('pointerout', (e) => {
    const el = (e.target as HTMLElement).closest<HTMLElement>('.gc');
    if (!el || el.contains(e.relatedTarget as Node)) return;
    el.classList.remove('is-active');
    setVars(el, 50, 50);
  });
}

/** Gyroscope (điện thoại): nghiêng máy = nghiêng mọi lá có finish đang hiện. iOS cần người dùng bấm cho phép. */
export async function enableGyro(): Promise<boolean> {
  if (typeof DeviceOrientationEvent === 'undefined' || reduce()) return false;
  const DOE = DeviceOrientationEvent as unknown as { requestPermission?: () => Promise<string> };
  if (DOE.requestPermission && (await DOE.requestPermission().catch(() => 'denied')) !== 'granted') return false;
  addEventListener('deviceorientation', (e) => {
    if (reduce()) return;
    const px = 50 + Math.max(-1, Math.min(1, (e.gamma ?? 0) / 30)) * 50;
    const py = 50 + Math.max(-1, Math.min(1, ((e.beta ?? 45) - 45) / 30)) * 50;
    for (const el of document.querySelectorAll<HTMLElement>('.gc:not(.gc--base, .gc--inspect)')) {
      el.classList.add('is-active');
      setVars(el, px, py);
    }
  });
  return true;
}
