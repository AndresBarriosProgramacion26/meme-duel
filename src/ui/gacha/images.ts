// The authoring resolver remains available to check legacy manifests offline.
import { publishedImage } from '../../cards/published-art';
import { artId, waitingForArt } from '../../cards/identity';
import type { GachaCard } from './catalog';

interface Entry { file: string | null; meme?: string | null; name?: string | null; code?: string | null }

export const slug = (s: string) =>
  s.normalize('NFD').replace(/\p{M}/gu, '').replace(/đ/gi, 'd').toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');

/** Trả id trong index ứng với lá, hoặc null. Hàm thuần để tự kiểm. */
export function makeResolver(index: Record<string, Entry>): (c: { id: string; name: string; code?: string }) => string | null {
  const byCode = new Map<string, string>();
  const bySlug = new Map<string, string | null>();
  for (const [id, v] of Object.entries(index)) {
    if (v.code) byCode.set(v.code, id);
    const k = slug(v.name ?? '');
    if (k) bySlug.set(k, bySlug.has(k) ? null : id); // null = tên rút gọn trùng nhiều lá
  }
  return (c) => {
    if (waitingForArt(c.id)) return null;
    const original = artId(c.id);
    if (original !== c.id && index[original]?.file) return original;
    if (c.code && byCode.has(c.code)) return byCode.get(c.code)!;
    // id của gacha là slug tên: chỉ tin khi tên trong index cũng rút gọn ra đúng id đó (tránh "Thì? :)" ăn ảnh "Thì?")
    if (index[c.id] && slug(index[c.id]!.name ?? '') === slug(c.name)) return c.id;
    return bySlug.get(slug(c.name)) ?? null;
  };
}

/** Keep every pull on the published picture, even if the authoring index changes. */
export function attachCardImages(catalog: GachaCard[], base = '/'): number {
  let n = 0;
  for (const c of catalog) {
    const url = publishedImage(c.id, base);
    if (url) { c.image = url; n++; }
    else delete c.image;
  }
  return n;
}
