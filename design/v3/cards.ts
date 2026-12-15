/// <reference types="vite/client" />
import { publishedImage } from '../../src/cards/published-art';
import { byId } from '../data/sample-cards';
import { ATTRIBUTES, MONSTER_TYPES, SPELL_SUB, TRAP_SUB, renderCard, type CardView, type RenderOpts } from '../../src/ui/card';

const imageIds: Record<string, string> = {
  'ai-hoi-trap': 'ai-hoi',
  'cot-song': 'cot-song-cua-team',
  'hoi-dong-kah': 'hoi-dong-khong-ai-hoi',
  'sau-bay': '6-7',
  'thi-cuoi': 'thi-mat-cuoi',
  'phong-chat-khoa': 'phong-chat-bi-khoa',
};

// Các bản mẫu cũng cần tôn trọng vùng ảnh đã duyệt và mã chờ ảnh.
export function sample(id: string): CardView {
  return { ...byId(id), image: publishedImage(imageIds[id] ?? id, import.meta.env.BASE_URL) };
}

export function face(card: CardView, options: RenderOpts = {}): HTMLElement {
  const element = renderCard(card, options);
  element.setAttribute('aria-hidden', 'true');
  return element;
}

export function cardType(card: CardView): string {
  if (card.kind === 'spell') return 'Phép · ' + (SPELL_SUB[card.subtype ?? 'normal'] ?? '');
  if (card.kind === 'trap') return 'Bẫy · ' + (TRAP_SUB[card.subtype ?? 'normal'] ?? '');
  const type = MONSTER_TYPES[card.monsterType ?? 'effect'];
  const attribute = ATTRIBUTES[card.attribute ?? '']?.label;
  const rank = card.rank ? 'Hạng ' + card.rank : card.level ? 'Cấp ' + card.level : '';
  return [type, attribute, rank].filter(Boolean).join(' · ');
}

export function cardStats(card: CardView): string {
  if (card.kind !== 'monster') return '';
  const right = card.linkRating ? 'LINK ' + card.linkRating : 'DEF ' + (card.def ?? 0);
  return 'ATK ' + (card.atk ?? 0) + '  /  ' + right;
}

export function cardDetails(card: CardView): HTMLElement {
  const content = document.createElement('div');
  content.className = 'card-reading';
  const picture = face(card, { mode: 'detail' });
  const title = document.createElement('h2');
  title.textContent = card.name;
  const type = document.createElement('p');
  type.className = 'reading-type';
  type.textContent = cardType(card);
  const stats = document.createElement('p');
  stats.className = 'reading-stats number';
  stats.textContent = cardStats(card);
  stats.hidden = card.kind !== 'monster';
  const copy = [card.pendulumText && 'Pendulum · ' + card.pendulumText, card.text ?? card.flavor]
    .filter(Boolean).map(line => {
      const p = document.createElement('p');
      p.className = 'effect-copy';
      p.textContent = line ?? '';
      return p;
    });
  content.append(picture, title, type, stats, ...copy);
  return content;
}

export function openCard(dialog: HTMLDialogElement, card: CardView): void {
  const body = dialog.querySelector('[data-card-detail]');
  const details = cardDetails(card);
  details.querySelector('h2')!.id = 'viewed-card-title';
  body?.replaceChildren(details);
  body?.querySelector('img')?.setAttribute('loading', 'eager');
  if (!dialog.open) dialog.showModal();
}

export function readingTile(card: CardView, dialog: HTMLDialogElement) {
  const preview = document.createElement('div');
  preview.className = 'wall-preview';
  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'wall-card';
  button.setAttribute('aria-haspopup', 'dialog');
  const name = document.createElement('span');
  name.className = 'wall-name';
  name.textContent = card.name;
  button.append(name);
  button.addEventListener('click', () => openCard(dialog, card));
  preview.append(face(card), button);
  return { preview, button };
}
