import pictures from './web-pictures.json';
import frames from './web-frames.json';
import { artId, waitingForArt } from './identity';

const approved = new Set(pictures);
export const publishedIds = (): Iterable<string> => approved.values();

// Only for the real catalog. An authoring candidate must never become a game
// asset via an index lookup or a similar name.
export function publishedImage(id: string, base = '/'): string | undefined {
  if (waitingForArt(id)) return;
  const key = artId(id);
  if (!approved.has(key) || waitingForArt(key)) return;
  return Object.hasOwn(frames, key)
    ? `${base}cards/frames/${key}.jpg`
    : `${base}cards/${key}.webp`;
}
