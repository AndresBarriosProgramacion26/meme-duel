/// <reference types="vite/client" />
// Ảnh lá bài cho các trang design: ảnh chính thức public/cards/<id>.webp nếu có, không thì ảnh ứng viên tốt nhất
// theo public/cards/_candidates/index.json (do scripts/images/build-index.mjs sinh từ manifest*.json, cùng quy tắc:
// gộp theo tên file, file sau đè, lấy ứng viên đầu tiên không "audit-reject"). File ~216 KB, tải lúc chạy, không nhúng bundle.
import { artId, waitingForArt } from '../../src/cards/identity';
import type { CardView } from '../../src/ui/card';

interface IndexEntry { file: string | null; meme?: string | null; name?: string }
export interface CardImage { src: string; meme?: string }

const BASE = import.meta.env.BASE_URL;
const OFFICIAL = new Set(
  Object.keys(import.meta.glob('../../public/cards/*.webp')).map((p) => p.split('/').pop()!.replace(/\.webp$/, '')),
);

const slug = (s: string) =>
  s.normalize('NFD').replace(/\p{M}/gu, '').replace(/đ/gi, 'd').toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');

let cache: Promise<Map<string, CardImage>> | null = null;

/** Bảng id (và slug tên) → ảnh. Tải một lần, các lần gọi sau dùng lại. Chỉ mục hỏng/thiếu thì chỉ còn ảnh chính thức. */
export function loadCardImages(): Promise<Map<string, CardImage>> {
  cache ??= (async () => {
    const index: Record<string, IndexEntry> = await fetch(`${BASE}cards/_candidates/index.json`)
      .then((r) => (r.ok ? r.json() : {}))
      .catch(() => ({}));
    const out = new Map<string, CardImage>();
    // tra theo tên chỉ khi slug tên là duy nhất ("Thì?" và "Thì? :)" cùng slug "thi" → không tra theo tên)
    const slugCount = new Map<string, number>();
    for (const e of Object.values(index)) if (e.name) slugCount.set(slug(e.name), (slugCount.get(slug(e.name)) ?? 0) + 1);
    for (const [id, e] of Object.entries(index)) {
      const src = OFFICIAL.has(id) ? `${BASE}cards/${id}.webp` : e.file ? `${BASE}cards/_candidates/${e.file}` : '';
      const img: CardImage = { src, meme: e.meme ?? undefined };
      out.set(id, img);
      if (e.name && slugCount.get(slug(e.name)) === 1) out.set(`name:${slug(e.name)}`, img);
    }
    for (const id of OFFICIAL) if (!out.has(id)) out.set(id, { src: `${BASE}cards/${id}.webp` });
    return out;
  })();
  return cache;
}

/** Gắn ảnh + tên meme vào lá (theo id, không có thì theo tên). Trả lá mới, không sửa lá gốc. */
export function withImage<T extends CardView>(c: T, map: Map<string, CardImage>): T {
  if (waitingForArt(c.id)) return c;
  const hit = map.get(c.id) ?? map.get(artId(c.id)) ?? map.get(`name:${slug(c.name)}`);
  if (!hit) return c;
  return { ...c, image: c.image ?? (hit.src || undefined), meme: c.meme ?? hit.meme };
}

/** Trang dùng lá mẫu: vẽ ngay, khi bảng ảnh tải xong thì gắn ảnh vào chính các lá đó rồi gọi `redraw`. */
export function attachImages(cards: CardView[], redraw: () => void): void {
  void loadCardImages().then((map) => {
    for (const c of cards) {
      const n = withImage(c, map);
      c.image = n.image;
      c.meme = n.meme;
    }
    redraw();
  });
}
