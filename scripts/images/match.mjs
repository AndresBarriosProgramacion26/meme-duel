// So khớp metadata để xếp hàng cho người duyệt. Kết quả không chứng minh nội dung pixel.
import { isIP } from 'node:net';

export const MIN_EDGE = 420, TARGET = 840;
const list = (value) => [value].flat().filter((x) => typeof x === 'string' && x.trim());
const words = (s) => String(s ?? '').normalize('NFKD').toLowerCase()
  .replace(/\p{M}/gu, '').replace(/đ/g, 'd').replace(/[^\p{L}\p{N}]+/gu, ' ').trim();
const codeKey = (s) => String(s ?? '').trim().normalize('NFKC').toUpperCase();
const phrase = (text, key) => key && (' ' + text + ' ').includes(' ' + key + ' ');
const clean = (s) => s.replace(/(?:\s*·?\s*ảnh)?\s*:?\s*https?:\/\/.*$/i, '')
  .replace(/(\s*\[[^\]]+\])+\s*$/, '').trim();
const http = new Set(['http:', 'https:']);

/** Giá trị gốc vẫn dành cho credits. Khóa so trùng bỏ mảnh URL và tham số theo dõi. */
export function sourceKey(raw) {
  if (typeof raw !== 'string') return null;
  let url;
  try { url = new URL(raw); } catch { return null; }
  const host = url.hostname.replace(/\.$/, '');
  if (!http.has(url.protocol) || url.username || url.password || !host.includes('.') ||
      isIP(host) || /(^|\.)(localhost|local|internal)$/.test(host)) return null;
  url.hash = '';
  for (const key of [...url.searchParams.keys()]) {
    if (/^(utm_.*|fbclid|gclid)$/i.test(key)) url.searchParams.delete(key);
  }
  url.searchParams.sort();
  return url.href;
}

function terms(c) {
  const labels = [c.view.name, ...list(c.alias), ...list(c.aliases), ...list(c.meme).map(clean)];
  return [...new Map(labels.filter(Boolean).map((x) => [words(x), x.trim()])).values()];
}

/** Tên và alias phải khớp toàn cụm. Không đoán lá từ mã gần giống hoặc từ khóa đơn. */
export function catalog(input, past, artIds = {}) {
  const rows = Array.isArray(input) ? input : input?.cards;
  if (!Array.isArray(rows)) throw new Error('Cần danh sách lá bài.');
  const byId = new Map(), byCode = new Map(), byTerm = new Map();
  const add = (map, key, id) => {
    if (!key) return;
    if (!map.has(key)) map.set(key, new Set());
    map.get(key).add(id);
  };
  const cards = rows.map((row) => {
    const view = row.view ?? row.original ?? row;
    const { id, name } = view;
    if (typeof id !== 'string' || !/^[a-z0-9][a-z0-9-]*$/.test(id) || byId.has(id) ||
        typeof name !== 'string' || !name.trim()) throw new Error('Lá thiếu tên, id sai hoặc trùng: ' + id);
    // Kho web và các đợt duyệt dùng tên ảnh cũ khi lá đổi id.
    const alias = Object.hasOwn(artIds, id) ? artIds[id] : undefined;
    const assetId = alias ?? view.art ?? id;
    if (typeof assetId !== 'string' || !/^[a-z0-9][a-z0-9-]*$/.test(assetId) || byId.has(assetId) ||
        (alias && view.art && alias !== view.art)) throw new Error('ID ảnh không hợp lệ hoặc trùng: ' + assetId);
    const card = { ...row, view, id, assetId, code: codeKey(row.code ?? view.code) };
    const credit = past?.credits.get(assetId);
    if (id !== assetId && credit?.code && codeKey(credit.code) !== card.code) {
      card.conflict = 'conflicting-credit';
    }
    // Chỉ lấy cụm từ cũ khi khớp cả id, mã và tên.
    const known = [credit, past?.latest.get(assetId)?.row].find((x) =>
      x?.meme && card.code && codeKey(x.code) === card.code && words(x.name) === words(name));
    card.meme ??= known?.meme;
    card.labels = terms(card);
    byId.set(id, new Set([id]));
    byId.set(assetId, byId.get(id));
    add(byCode, card.code, id);
    for (const label of card.labels) add(byTerm, words(label), id);
    return card;
  });
  for (const card of cards) {
    card.distinct = card.labels.map(words).filter((t) => t.length >= 4 && byTerm.get(t)?.size === 1);
    card.foreignTitle = (title) => {
      const owners = byTerm.get(words(title));
      return owners?.size === 1 && !owners.has(card.id);
    };
    card.queries = [...new Set(card.labels.filter((x) => card.distinct.includes(words(x)))
      .map((x) => '"' + x.replace(/"/g, '').trim() + '" meme'))];
  }
  function match(row) {
    const selectors = [], empty = new Set();
    if (row.id) selectors.push(byId.get(row.id) ?? empty);
    if (row.code) selectors.push(byCode.get(codeKey(row.code)) ?? empty);
    for (const label of [row.name, row.alias]) if (label) selectors.push(byTerm.get(words(label)) ?? empty);
    if (row.query) {
      const key = String(row.query).trim().replace(/^"(.+)"\s+meme$/i, '$1');
      const matches = new Set([...(byCode.get(codeKey(key)) ?? []), ...(byTerm.get(words(key)) ?? [])]);
      if (matches.size || !selectors.length) selectors.push(matches);
    }
    const matches = [...(selectors[0] ?? [])].filter((id) => selectors.every((s) => s.has(id)));
    return matches.length === 1 ? { id: matches[0] } : {
      error: matches.length ? 'ambiguous-card' : 'unknown-or-conflicting-card',
      ids: [...new Set(selectors.flatMap((s) => [...s]))],
    };
  }
  return { cards, match };
}

function pathWords(value) {
  if (!value) return '';
  const { pathname } = new URL(value);
  try { return words(decodeURIComponent(pathname)); } catch { return ''; }
}

function thumbnail(url) {
  const { hostname, pathname } = new URL(url);
  return /(^|\.)(ytimg\.com|pinimg\.com|ggpht\.com|gstatic\.com|bing\.net)$/.test(hostname)
    || /(^|[._/-])(thumb(nail)?s?|preview|hqdefault|mqdefault|maxresdefault|avatar|favicon)([._/-]|$)/i.test(pathname);
}

/** Chấm điểm trên bằng chứng của nguồn, không dùng truy vấn, id hay ghi chú tự khai làm bằng chứng. */
export function rankCandidate(card, input) {
  const c = input ?? {}, url = sourceKey(c.url), page = sourceKey(c.page), context = sourceKey(c.context);
  const blockers = [], warnings = [];
  const titles = [c.title, c.pageTitle, c.alt].map(words);
  const paths = [url, page, context].map(pathWords);
  const matches = (texts) => card.distinct.filter((key) => texts.some((s) => phrase(s, key)));
  const titleHits = matches(titles), pathHits = matches(paths);
  const matched = [...new Set([...titleHits, ...pathHits])];
  const text = [...titles, ...paths, words(c.note)];
  const excludes = [...list(card.exclude), ...list(card.negativeKeywords)].map(words);
  const wrong = excludes.filter((t) => text.some((s) => phrase(s, t)));
  const thumbnailUrl = url && thumbnail(url);
  const source = [page, context].some((p) => p && p !== url);
  const edge = Math.min(Number(c.width ?? Infinity), Number(c.height ?? Infinity));

  if (!url || (c.page && !page) || (c.context && (typeof c.context !== 'string' || (/^[\w+.-]+:/i.test(c.context.trim()) && !context))) ||
      (c.license_url && !sourceKey(c.license_url))) blockers.push('invalid-url');
  if (c.error || c.failed || c.available === false) blockers.push('image-error');
  if ((c.id && c.id !== card.id && c.id !== card.assetId) || (c.code && codeKey(c.code) !== card.code)) blockers.push('wrong-card');
  if (/^\s*audit-reject/i.test(c.note) || c.rejected === true) blockers.push('rejected');
  if (wrong.length || /\b(wrong meme|sai meme|khong dung meme|nham nhan vat|anh minh hoa|anh thay the)\b/.test(words(c.note))) {
    blockers.push('negative-keyword');
  }
  if (titles.some(card.foreignTitle)) blockers.push('conflicting-title');
  if (!source) blockers.push('missing-source');
  if (!matched.length) blockers.push('no-exact-phrase');
  if (thumbnailUrl && (!matched.length || !source || c.seen !== true || (!titleHits.length && !matches(paths.slice(1)).length))) {
    blockers.push('ambiguous-thumbnail');
  }
  if (Number.isNaN(edge)) blockers.push('invalid-dimensions');
  else if (edge < MIN_EDGE) blockers.push('too-small');
  else if (edge < TARGET) warnings.push('low-resolution');
  if (c.seen !== true) warnings.push('unseen');
  if (thumbnailUrl) warnings.push('thumbnail');
  const score = (titleHits.length ? 42 : 0) + (pathHits.length ? 34 : 0) + (c.seen === true ? 14 : 0)
    + (source ? 10 : 0) + (Number.isFinite(edge) && edge >= TARGET ? 10 : 0)
    - warnings.length * 6 - blockers.length * 100;
  return { candidate: c, score, matched, wrong, warnings, blockers };
}
