// Đọc các đợt đã có. Không đổi quyết định cũ, kể cả khi ảnh bị dọn nhưng còn trong manifest.
import { createHash } from 'node:crypto';
import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { sourceKey } from './match.mjs';

export const readJSON = (file) => JSON.parse(readFileSync(file, 'utf8').replace(/^\uFEFF/, ''));
export const sha = (bytes) => createHash('sha256').update(bytes).digest('hex');
const files = (dir) => existsSync(dir) ? readdirSync(dir) : [];

function readMap(file) {
  if (!existsSync(file)) return new Map();
  const data = readJSON(file);
  if (!data || Array.isArray(data) || typeof data !== 'object') throw new Error('Dữ liệu hỏng: ' + file);
  return new Map(Object.entries(data));
}

export function history(dir, hashFiles) {
  const root = dirname(dir), candidates = files(dir);
  const credits = readMap(join(root, 'credits.json')), rejected = readMap(join(root, 'rejected.json'));
  const used = new Set(candidates), latest = new Map(), official = new Set(credits.keys());
  const media = new Map(), hashes = new Map(), pages = new Set(), rejects = new Set();

  const owner = new Map(), sizes = new Map();
  for (const hint of readMap(join(dir, 'review-hints.json')).values()) if (hint?.file) used.add(hint.file);
  for (const [id, names] of rejected) {
    if (!Array.isArray(names) || names.some((n) => typeof n !== 'string')) throw new Error('Lịch sử loại hỏng: ' + id);
    for (const file of names) {
      used.add(file);
      rejects.add(file);
    }
  }
  function record(id, c) {
    const reason = rejects.has(c.file) || /^\s*audit-reject/i.test(c.note) ? 'rejected' : 'duplicate';
    const item = { id, reason };
    for (const key of [c.url, c.finalUrl].map(sourceKey).filter(Boolean)) {
      if (reason === 'rejected' || !media.has(key)) media.set(key, item);
    }
    for (const key of [c.sha256, c.webpSha256].filter(Boolean)) {
      if (reason === 'rejected' || !hashes.has(key)) hashes.set(key, item);
    }
    const page = sourceKey(c.page);
    if (page) pages.add(page);
  }
  for (const [id, credit] of credits) record(id, credit);
  for (const name of candidates.filter((f) => /^manifest.*\.json$/.test(f)).sort()) {
    const data = readJSON(join(dir, name));
    if (!Array.isArray(data?.cards)) throw new Error('Manifest thiếu cards: ' + name);
    for (const row of data.cards) {
      latest.set(row.id, { name, row });
      for (const c of row.candidates ?? []) {
        if (c.file) {
          used.add(c.file);
          owner.set(c.file, row.id);
        }
        record(row.id, c);
      }
    }
  }
  for (const folder of [root, dir]) {
    for (const file of files(folder).filter((f) => /^[a-z0-9-]+\.webp$/.test(f))) {
      const id = folder === root ? file.slice(0, -5) : null;
      if (id) official.add(id);
      if (hashFiles) {
        const path = join(folder, file), size = statSync(path).size;
        if (!sizes.has(size)) sizes.set(size, []);
        sizes.get(size).push({ path, file, id: id ?? owner.get(file) });
      }
    }
  }
  function check(c) {
    if (c.file && rejects.has(c.file)) return { error: 'rejected' };
    // Chỉ đọc nội dung tệp cũ cùng số byte. Hai tệp khác độ dài không thể trùng nguyên bản.
    if (c.sha256 || c.webpSha256) for (const size of [c.rawBytes, c.bytes]) {
      for (const old of sizes.get(size) ?? []) {
        record(old.id, { file: old.file, webpSha256: sha(readFileSync(old.path)) });
      }
      sizes.delete(size);
    }
    const image = hashes.get(c.sha256) ?? hashes.get(c.webpSha256);
    const match = image ?? media.get(sourceKey(c.url)) ?? media.get(sourceKey(c.finalUrl));
    if (!match) return null;
    return { error: match.reason === 'rejected' ? 'rejected' : image ? 'duplicate-image' : 'duplicate-url', dupOf: match.id };
  }
  return { used, official, latest, credits, pages, check, record };
}
