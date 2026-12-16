// Lập kế hoạch ngoại tuyến. Chỉ --download mới tải các URL được cung cấp vào hàng duyệt.
// node scripts/images/fetch.mjs cards.json research-dir [raw-dir] [manifest-name] [tag] [--download] [--replace] [--json]
import { existsSync, mkdirSync, readdirSync, renameSync, unlinkSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';
import { buildIndex } from './build-index.mjs';
import { catalog, rankCandidate, sourceKey, TARGET } from './match.mjs';
import { history, readJSON, sha } from './candidate-history.mjs';
import { download, encode, sniff } from './image-source.mjs';

export { sniff };
const OUT = resolve(import.meta.dirname, '../../public/cards/_candidates');
const ART_IDS = readJSON(resolve(import.meta.dirname, '../../src/cards/art-ids.json'));
const rounds = (name) => Number(/^out(\d*)-/.exec(name)[1] || 1);

function research(dir, book) {
  const selected = new Map(), issues = [];
  const sources = readdirSync(dir).filter((name) => /^out\d*-.*\.json$/.test(name))
    .sort((a, b) => rounds(b) - rounds(a) || b.localeCompare(a));
  for (const name of sources) {
    const rows = readJSON(join(dir, name));
    if (!Array.isArray(rows)) throw new Error('Cần mảng kết quả trong ' + name);
    for (const row of rows) {
      const hit = book.match(row);
      if (!hit.id) {
        issues.push({ file: name, query: row.id ?? row.code ?? row.name ?? row.alias ?? row.query, ...hit });
        // Nếu đợt mới mâu thuẫn, giữ lại để duyệt thay vì chọn dữ liệu cũ.
        for (const id of hit.ids) if (!selected.has(id)) selected.set(id, { error: hit.error });
      } else if (!selected.has(hit.id)) selected.set(hit.id, row);
    }
  }
  return { selected, issues };
}

function queue(card, row, past, replace) {
  const { id, assetId, code, view, queries } = card;
  const job = { id, assetId, code, name: view.name, queries, candidates: [], failed: [], status: 'pending-review' };
  if (card.conflict) return { ...job, skip: card.conflict };
  if ((past.official.has(assetId) || past.official.has(id)) && !replace) return { ...job, status: 'official', skip: 'already-credited-or-official' };
  if (!row) return { ...job, status: 'needs-research', skip: 'no-research' };
  if (row.error || row.skip) return { ...job, skip: row.error || row.skip };
  if (!Array.isArray(row.candidates)) return { ...job, status: 'needs-research', skip: 'no-candidates' };
  const items = row.candidates.map((c) => rankCandidate(card, c));
  const urls = new Set();
  for (const item of items) {
    const c = item.candidate, dup = past.check(c);
    if (dup) {
      item.blockers.push(dup.error);
      item.dupOf = dup.dupOf;
      item.score -= 100;
    }
    if (past.pages.has(sourceKey(c.page))) {
      item.score -= 15;
      item.warnings.push('reused-page');
    }
  }
  const pages = new Set();
  for (const item of items.sort((a, b) => b.score - a.score)) {
    const { candidate: c, ...audit } = item;
    const key = sourceKey(c.url), page = sourceKey(c.page);
    if (urls.has(key)) {
      item.blockers.push('duplicate-url');
      audit.score -= 100;
    }
    if (item.blockers.length) {
      job.failed.push({ url: c.url, error: item.blockers[0], ...audit });
      continue;
    }
    urls.add(key);
    if (page && pages.has(page)) {
      audit.score -= 15;
      audit.warnings.push('same-page');
    }
    pages.add(page);
    job.candidates.push({ ...c, ...audit, status: 'pending-review' });
  }
  job.candidates.sort((a, b) => b.score - a.score);
  if (job.candidates.length) job.status = 'ready-to-fetch';
  else job.skip = 'no-eligible-candidates';
  return job;
}

function preventCrossMatches(jobs) {
  const owners = new Map();
  for (const job of jobs) for (const c of job.candidates) {
    const key = sourceKey(c.url);
    owners.set(key, owners.has(key) ? null : job.id);
  }
  for (const job of jobs) {
    if (!job.candidates.length) continue;
    job.candidates = job.candidates.filter((c) => {
      if (owners.get(sourceKey(c.url))) return true;
      job.failed.push({ url: c.url, error: 'ambiguous-owner' });
      return false;
    });
    if (!job.candidates.length) {
      job.status = 'pending-review';
      job.skip = 'ambiguous-owner';
    }
  }
}

function saveCandidate(job, item, image, raw, past, options) {
  const { candidatesDir: dir, rawDir, tag } = options;
  const { bytes, finalUrl } = raw;
  const { webp, ...info } = image;
  const metadata = { url: item.url, finalUrl, rawBytes: bytes.length, bytes: webp.length, sha256: sha(bytes), webpSha256: sha(webp) };
  const duplicate = past.check(metadata);
  if (duplicate) throw Object.assign(new Error(duplicate.error), duplicate);
  let name, file, n = 0;
  do {
    name = job.assetId + '-' + tag + (++n);
    file = name + '.webp';
  } while (past.used.has(file) || existsSync(join(rawDir, name + '.' + sniff(bytes))));
  const rawPath = join(rawDir, name + '.' + sniff(bytes));
  writeFileSync(rawPath, bytes, { flag: 'wx' });
  try { writeFileSync(join(dir, file), webp, { flag: 'wx' }); }
  catch (e) { unlinkSync(rawPath); throw e; }
  const { page, context, note, license, author, license_url, title, pageTitle, alt, score, matched, warnings } = item;
  const c = {
    file, ...metadata, ...info,
    page: page ?? null, context: context ?? null, note: String(note ?? ''), seen: item.seen === true,
    license: license ?? null, author: author ?? null, license_url: license_url ?? null,
    lowRes: Math.min(info.width, info.height, info.previewWidth, info.previewHeight) < TARGET,
    title, pageTitle, alt, status: 'pending-review', score, matched, warnings, dupOf: null,
  };
  past.used.add(file);
  past.record(job.assetId, c);
  return c;
}

async function fetchJob(card, job, past, options) {
  const choices = job.candidates;
  job.candidates = [];
  job.status = 'pending-review';
  for (const item of choices) {
    if (job.candidates.length === 3) break;
    try {
      const raw = await download(item.url, options.request);
      const dup = past.check({ url: item.url, finalUrl: raw.finalUrl, rawBytes: raw.bytes.length, sha256: sha(raw.bytes) });
      if (dup) throw Object.assign(new Error(dup.error), dup);
      if (raw.finalUrl !== item.url) {
        const rerank = rankCandidate(card, { ...item, url: raw.finalUrl });
        if (rerank.blockers.length) throw new Error('redirect-' + rerank.blockers[0]);
      }
      const image = encode(raw.bytes);
      const measured = rankCandidate(card, { ...item, width: image.previewWidth, height: image.previewHeight });
      const sourceWarnings = item.warnings.filter((s) => s === 'same-page' || s === 'reused-page');
      const verified = { ...item, warnings: [...measured.warnings, ...sourceWarnings], score: measured.score - 15 * sourceWarnings.length };
      job.candidates.push(saveCandidate(job, verified, image, raw, past, options));
    } catch (e) {
      job.failed.push({ url: item.url, error: String(e.message).split(/\r?\n/)[0], dupOf: e.dupOf });
    }
  }
  if (!job.candidates.length) job.skip = 'no-usable-image';
  else job.candidates.sort((a, b) => b.score - a.score);
}

function merge(manifest, prior, card, row, job) {
  const i = manifest.cards.findIndex((c) => c.id === job.assetId);
  const previous = manifest.cards[i];
  const candidates = new Map();
  for (const c of [...(previous?.candidates ?? []), ...(prior?.candidates ?? []), ...job.candidates]) {
    candidates.set(c.file, c);
  }
  const entry = {
    ...prior, ...previous,
    id: job.assetId, code: job.code || prior?.code, name: job.name, view: card.view,
    meme: card.meme ?? prior?.meme, system: card.system === 'Hội AE' ? 'Hội Anh Em' : card.system ?? prior?.system,
    file: card.file ?? prior?.file, origin: row.origin ?? prior?.origin ?? null,
    candidates: [...candidates.values()], skip: null, failed: job.failed,
  };
  if (i >= 0) manifest.cards[i] = entry;
  else manifest.cards.push(entry);
}

/** Không có --download thì không mở mạng, không ghi tệp hay tạo thư mục. */
export async function fetchCandidates({
  cardsPath, researchDir, rawDir, candidatesDir = OUT, manName = 'manifest.json', tag = '',
  download: fetchImages = false, replace = false, request,
}) {
  if (typeof fetchImages !== 'boolean' || typeof replace !== 'boolean') throw new Error('Cờ download và replace phải là boolean.');
  if (!cardsPath || !researchDir || (fetchImages && !rawDir)) throw new Error('Cần cards.json, research-dir và raw-dir khi tải.');
  if (!/^[a-z0-9]*$/.test(tag)) throw new Error('tag chỉ gồm a-z0-9');
  if (!/^manifest[\w.-]*\.json$/.test(manName)) throw new Error('Tên manifest phải dạng manifest*.json');
  const dir = resolve(candidatesDir), manPath = join(dir, manName);
  if (fetchImages && [dir, resolve(dir, '..')].includes(resolve(rawDir))) throw new Error('Cần thư mục riêng cho ảnh gốc.');
  const past = history(dir, fetchImages);
  const book = catalog(readJSON(cardsPath), past, ART_IDS), { selected, issues } = research(researchDir, book);
  const jobs = book.cards.map((card) => queue(card, selected.get(card.id), past, replace));
  preventCrossMatches(jobs);
  const report = { mode: fetchImages ? 'download' : 'plan', issues, cards: jobs, installed: 0 };
  if (!fetchImages || !jobs.some((job) => job.candidates.length)) return report;

  for (const job of jobs) {
    const current = past.latest.get(job.assetId)?.name;
    if (job.candidates.length && current && current > manName) {
      throw new Error('Chọn manifest xếp sau ' + current + ' để hiện ảnh mới của ' + job.id);
    }
  }
  const manifest = existsSync(manPath) ? readJSON(manPath) : { cards: [] };
  mkdirSync(dir, { recursive: true });
  mkdirSync(rawDir, { recursive: true });
  const options = { candidatesDir: dir, rawDir, tag, request };
  for (const [i, job] of jobs.entries()) {
    if (!job.candidates.length) continue;
    await fetchJob(book.cards[i], job, past, options);
    if (job.candidates.length) {
      merge(manifest, past.latest.get(job.assetId)?.row, book.cards[i], selected.get(job.id), job);
      report.installed += job.candidates.length;
    }
  }
  if (report.installed) {
    const temp = manPath + '.' + process.pid + '.tmp';
    writeFileSync(temp, JSON.stringify(manifest, null, 1), { flag: 'wx' });
    renameSync(temp, manPath);
    buildIndex(dir);
  }
  return report;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const args = process.argv.slice(2), paths = [];
  const flags = new Set(['--download', '--replace', '--json']);
  for (const arg of args) {
    if (!arg.startsWith('--')) paths.push(arg);
    else if (!flags.has(arg)) throw new Error('Tham số lạ: ' + arg);
  }
  if (paths.length > 5) throw new Error('Thừa tham số.');
  const [cardsPath, researchDir, rawDir, manName, tag] = paths;
  const result = await fetchCandidates({
    cardsPath, researchDir, rawDir, manName, tag, download: args.includes('--download'), replace: args.includes('--replace'),
  });
  if (args.includes('--json')) console.log(JSON.stringify(result, null, 2));
  else {
    for (const issue of result.issues) console.warn(issue.file, issue.query, issue.error);
    for (const job of result.cards) {
      const reasons = [...new Set(job.failed.flatMap((c) => c.blockers ?? [c.error]))];
      console.log(job.code, job.id, job.status, job.candidates.length, job.skip ?? '', reasons.join(', '));
    }
    console.log(result.mode === 'plan' ? 'Chỉ kiểm tra ngoại tuyến. Thêm --download để tạo ứng viên.'
      : 'Đã thêm ' + result.installed + ' ảnh chờ duyệt. Chưa gắn ảnh chính thức.');
  }
}
