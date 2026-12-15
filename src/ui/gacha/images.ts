// Ảnh lá thật cho gacha: public/cards/_candidates/index.json (id lá → file ảnh đã chọn, do phiên card-images giữ).
// Tải lúc chạy (≈220 KB) thay vì nhúng vào bundle. Lỗi mạng thì giữ lá không ảnh (ô ảnh tạm của khung lá).
// Cách tra theo luật chung (scripts/images/check-lookup.mjs): theo mã lá nếu index có `code`, rồi theo id,
// cuối cùng theo tên rút gọn, và chỉ khi tên đó không trùng lá nào khác (trùng thì để nền mặc định).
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

/** Gắn `image` vào các lá (sửa tại chỗ). Trả số lá có ảnh. */
export async function attachCardImages(catalog: GachaCard[], base = '/'): Promise<number> {
  let idx: Record<string, Entry>;
  try {
    const r = await fetch(`${base}cards/_candidates/index.json`);
    if (!r.ok) return 0;
    idx = await r.json();
  } catch {
    return 0;
  }
  const resolve = makeResolver(idx);
  let n = 0;
  for (const c of catalog) {
    const id = resolve(c);
    const file = id ? idx[id]?.file : null;
    if (file) { c.image = `${base}cards/_candidates/${file}`; n++; }
  }
  return n;
}
