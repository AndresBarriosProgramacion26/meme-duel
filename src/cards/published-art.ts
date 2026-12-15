import frames from './web-frames.json';
import { artId, waitingForArt } from './identity';

// Only for the real catalog. An authoring candidate must never become a game
// asset via an index lookup or a similar name.
export function publishedImage(id: string, base = '/'): string | undefined {
  if (waitingForArt(id)) return;
  const key = artId(id);
  if (!/^[a-z0-9-]+$/.test(key) || waitingForArt(key)) return;
  return Object.hasOwn(frames, key)
    ? `${base}cards/frames/${key}.jpg`
    : `${base}cards/${key}.webp`;
}
