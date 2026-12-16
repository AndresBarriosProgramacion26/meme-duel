import { publishedImage } from '../../cards/published-art';
import { paintFoil, type Stock } from './foil';
import { printRarity } from './rarity';
import { watchTilt } from './tilt';

type Coating = { background: CanvasRenderingContext2D; subject: CanvasRenderingContext2D; matte: HTMLImageElement };

/** A reviewed 600px square print and a 256px alpha map share the same cover crop,
 * including the shallower Pendulum frame. Never draw over a custom crop. */
function prepareCoating(card: HTMLElement, image: HTMLImageElement, matte: HTMLImageElement): Coating | undefined {
  const media = image.closest<HTMLElement>('.mc-art-media.is-loaded:not(.art-adjust-viewport)');
  if (!media || !card.contains(media) || !image.naturalHeight || image.naturalHeight !== image.naturalWidth) return;
  function layer(name: string) {
    const canvas = document.createElement('canvas');
    canvas.className = 'mc-foil mc-foil--' + name;
    canvas.setAttribute('aria-hidden', 'true');
    canvas.width = 420;
    canvas.height = 420;
    return canvas.getContext('2d');
  }
  const background = layer('background'), subject = layer('subject');
  if (!background || !subject) return;
  media.append(background.canvas, subject.canvas);
  return { background, subject, matte };
}

/** Only a large print in the detail reader opts in. The board, hand, creator
 * viewport and face-down cards retain their own gestures. */
export function inspectPrint(card: HTMLElement, grade: Stock, image?: HTMLImageElement) {
  if (typeof IntersectionObserver === 'undefined' || typeof ResizeObserver === 'undefined') return;
  const id = card.dataset.id ?? '';
  const approved = image && (grade === 'SR' || grade === 'UR') && grade === printRarity(id)
    ? publishedImage(id, import.meta.env.BASE_URL) : undefined;
  const matches = () => image && approved && image.naturalWidth > 0 &&
    (image.currentSrc || image.src) === new URL(approved, document.baseURI).href;
  let coating: Coating | undefined;
  let pending = false;
  let active = false;
  let side = 0;
  card.tabIndex = 0;
  function requestMask() {
    if (pending || coating || !active || !matches()) return;
    pending = true;
    const matte = new Image();
    matte.onload = () => {
      if (matches() && card.isConnected && active && image) coating = prepareCoating(card, image, matte);
      pending = !!coating;
      controller.refresh();
    };
    // Missing assets may occur in a local, unbuilt preview. Keep its static print.
    matte.src = import.meta.env.BASE_URL + 'foil/' + encodeURIComponent(id) + '.png';
  }
  function reset() {
    active = false;
    side = 0;
    card.style.removeProperty('transform');
    card.style.removeProperty('--tilt-deg');
    card.style.removeProperty('--gleam');
    if (coating) {
      coating.background.canvas.remove();
      coating.subject.canvas.remove();
      coating = undefined;
      pending = false;
    }
  }
  const controller = watchTilt(card, (t, x, y) => {
    if (!active) { active = true; requestMask(); }
    if (x || y) {
      if (!side) side = Math.max(1, card.offsetWidth);
      const amount = Math.hypot(x, y);
      const scale = 1 - .12 * amount;
      card.style.transform = 'perspective(' + 2.36 * side + 'px) scale(' + scale
        + ') rotateY(' + (x * 42) + 'deg) rotateX(' + (-y * 30) + 'deg) rotateZ(' + (-x * 1.25) + 'deg)';
    } else {
      side = 0;
      card.style.removeProperty('transform');
    }
    if (grade === 'N') return;
    const gloss = .51 + .28 * Math.cos(t * .94 + x * 3.8 + y * 4.2);
    card.style.setProperty('--tilt-deg', (x * 18 - y * 12 + 5 * Math.sin(t * .8)).toFixed(2) + 'deg');
    card.style.setProperty('--gleam', gloss.toFixed(3));
    if (coating && (grade === 'SR' || grade === 'UR')) {
      paintFoil(coating.background, coating.subject, coating.matte, grade, t, x, y);
    }
  }, () => grade !== 'N', reset);
  if (approved && image) image.addEventListener('load', requestMask, { once: true });
  return controller;
}
