import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, mkdtempSync, readFileSync, readdirSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import test from 'node:test';
import { applyApproved } from './apply-approved.mjs';
import { buildIndex, pick } from './build-index.mjs';
import { fetchCandidates, sniff } from './fetch.mjs';
import { download, encode } from './image-source.mjs';
import { catalog, rankCandidate, sourceKey } from './match.mjs';

// WebP màu đặc từ lavfi. Kiểm thử ngoại tuyến, không dùng ảnh thật hay dữ liệu trong public/cards.
const ORANGE = Buffer.from('UklGRkAAAABXRUJQVlA4TDQAAAAvR8PRAAdQ0/5H/wMCkqT//8mI/mf85z//+c9//vOf//znP//5z3/+85///Oc///nP/zcB', 'base64'); // 840×840
const BLUE = Buffer.from('UklGRiwAAABXRUJQVlA4TCAAAAAv/8F/AAeQWcD+BwQCyf7eMxTR/4z//Oc///nPf/7zfw==', 'base64'); // 512×512
const BANNER = Buffer.from('UklGRjoAAABXRUJQVlA4TC0AAAAvr0RwAAfQ//5H/wMCkqT//8OI/mf85z//+c9//vOf//znP//5z3/+85//6wYA', 'base64'); // 1200×450
const SMALL = Buffer.from('UklGRiQAAABXRUJQVlA4TBcAAAAvT8ALAAfQq3a3pf8BICH8f69F9D/1AgA=', 'base64');
const sha = (b) => createHash('sha256').update(b).digest('hex');
const cat = {
  code: 'MM-01', meme: 'Huh Cat [S7]', system: 'Hội AE', aliases: ['Confused Cat'], exclude: ['doge'],
  view: { id: 'meo-ha', name: 'Mèo “Hả?”', kind: 'monster', tags: [] },
};
const dog = { code: 'MM-010', alias: 'Shibe', view: { id: 'cau-vang', name: 'Cậu Vàng' } };
const photo = {
  url: 'https://img.example.org/12345.png', page: 'https://example.org/memes/huh-cat',
  title: 'Huh Cat reaction', seen: true, width: 840, height: 840,
  author: 'A', license: 'CC BY', license_url: 'https://example.org/license', context: 'https://example.org/origin',
};
const work = (...candidates) => [{ id: 'meo-ha', code: 'MM-01', candidates }];

function setup(t, cards = [cat]) {
  const root = mkdtempSync(join(tmpdir(), 'meme-duel-fetch-'));
  t.after(() => rmSync(root, { recursive: true, force: true }));
  const rawDir = join(root, 'raw'), out = join(root, 'cards'), candidatesDir = join(out, '_candidates');
  const cardsPath = join(root, 'cards.json'), researchDir = join(root, 'research');
  mkdirSync(researchDir);
  const json = (path, obj) => { writeFileSync(path, JSON.stringify(obj)); return path; };
  json(cardsPath, cards);
  const received = [];
  const run = (options = {}) => fetchCandidates({
    rawDir, candidatesDir, cardsPath, researchDir,
    request: async (url) => { received.push(url); return new Response(ORANGE); },
    ...options,
  });
  return {
    received, run, out, rawDir, candidatesDir,
    init: () => mkdirSync(candidatesDir, { recursive: true }),
    research: (rows, name = 'out-base.json') => json(join(researchDir, name), rows),
    put: (name, obj) => json(join(root, name), obj),
    read: (name) => JSON.parse(readFileSync(join(root, name), 'utf8')),
    apply: (batch) => applyApproved([json(join(root, 'batch.json'), batch)], { out, candidatesDir }),
  };
}

test('mã đầy đủ, tên tiếng Việt, alias và cụm meme có chỉ mục duy nhất', () => {
  const { match, cards } = catalog([cat, dog]);
  for (const row of [{ code: 'mm-01' }, { name: 'Meo Ha' }, { alias: 'Confused CAT' }, { query: 'huh cat' }]) {
    assert.equal(match(row).id, 'meo-ha');
  }
  assert.equal(match({ code: 'MM-010' }).id, 'cau-vang');
  for (const row of [{ code: 'MM-0' }, { name: 'Meo' }, { id: 'meo-ha', code: 'MM-010' }, { id: 'bogus', name: 'Meo Ha' }]) {
    assert.equal(match(row).error, 'unknown-or-conflicting-card');
  }
  assert.ok(cards[0].queries.includes('"Huh Cat" meme'));
  assert.ok(!cards[0].queries.join('').includes('[S7]'));
  assert.equal(match({ query: '"Huh Cat" meme' }).id, 'meo-ha');
  assert.equal(match({ query: 'Shibe', code: cat.code }).error, 'unknown-or-conflicting-card');
  assert.ok(rankCandidate(cards[0], { ...photo, title: 'Shibe' }).blockers.includes('conflicting-title'));
  const tied = catalog([cat, { ...dog, aliases: ['Confused Cat'] }]);
  assert.equal(tied.match({ alias: 'confused cat' }).error, 'ambiguous-card');
  assert.equal(tied.match({ alias: 'confused cat', code: 'mm-01' }).id, 'meo-ha');
  assert.throws(() => catalog([cat, cat]), /trùng/);
  assert.throws(() => catalog([{ view: { id: '../bad', name: 'bad' } }]), /id/);
});

test('không lấy ghi chú, từ con, tham số URL hoặc query làm bằng chứng', () => {
  const [card] = catalog([cat]).cards;
  const weak = { ...photo, page: 'https://example.org/cat?h=huh-cat', title: 'Huh Catalogue', note: 'Huh Cat', query: 'Huh Cat' };
  const testRank = (extra) => rankCandidate(card, { ...weak, ...extra });
  assert.ok(testRank({}).blockers.includes('no-exact-phrase'));
  assert.ok(testRank({ title: 'Huh Cat and DOGE' }).blockers.includes('negative-keyword'));
  assert.ok(testRank({ title: 'Huh Cat', note: 'audit-reject: sai' }).blockers.includes('rejected'));
  assert.ok(testRank({ ...photo, code: 'MM-010' }).blockers.includes('wrong-card'));
  assert.ok(testRank({ ...photo, error: 'broken' }).blockers.includes('image-error'));
  assert.ok(testRank({ ...photo, width: 300 }).blockers.includes('too-small'));
  assert.ok(testRank({ ...photo, width: 580 }).score < testRank(photo).score);
  assert.ok(testRank({ ...photo, url: 'https://i.ytimg.com/vi/id/hqdefault.jpg', seen: false }).blockers.includes('ambiguous-thumbnail'));
  assert.ok(testRank({ ...photo, url: 'https://example.org/thumb/xyz', seen: true }).warnings.includes('thumbnail'));
  assert.deepEqual(testRank({ ...photo, title: 'Mèo Hả' }).blockers, []);
});

test('mặc định không mở mạng, không tạo thư mục, chọn vòng 10 trước vòng 2', async (t) => {
  const f = setup(t);
  f.research([{ id: 'meo-ha', skip: 'old' }], 'out2-older.json');
  f.research([{ alias: 'Huh Cat', candidates: [
    { ...photo, url: 'https://img.example.org/b', title: '', seen: false, width: 500 }, photo,
    { ...photo, url: photo.url + '?utm_source=chat#id' },
  ] }], 'out10-latest.json');
  const result = await f.run();
  assert.equal(result.mode, 'plan');
  const [job] = result.cards;
  assert.equal(job.status, 'ready-to-fetch');
  assert.deepEqual(job.candidates.map((c) => c.url), [photo.url, 'https://img.example.org/b']);
  assert.equal(job.failed[0].error, 'duplicate-url');
  assert.equal(f.received.length, 0);
  assert.ok(!existsSync(f.rawDir) && !existsSync(f.out));
  f.research([{ id: 'meo-ha', code: 'ZZ-01', candidates: [photo] }], 'out12-new.json');
  const blocked = await f.run({ download: true });
  assert.equal(blocked.issues[0].error, 'unknown-or-conflicting-card');
  assert.equal(blocked.cards[0].status, 'pending-review');
  assert.equal(f.received.length, 0);
});

test('cùng URL cho hai lá, truy vấn thiếu bằng chứng và nguồn không rõ đều chờ đối chiếu', async (t) => {
  const f = setup(t, [cat, dog]);
  f.research([...work(photo), { code: dog.code, candidates: [{ ...photo, title: 'Shibe', page: 'https://example.org/dog' }] }]);
  const report = await f.run({ download: true });
  assert.deepEqual(report.cards.map((c) => c.skip), ['ambiguous-owner', 'ambiguous-owner']);
  f.research(work({ ...photo, page: null, context: null }, { ...photo, title: 'Cat', page: 'https://example.org/memes/cat' }));
  const next = await f.run({ download: true });
  assert.deepEqual(next.cards[0].failed.map((c) => c.error), ['missing-source', 'no-exact-phrase']);
  assert.equal(next.cards[1].status, 'needs-research');
  assert.equal(f.received.length, 0);
});

test('URL, chuyển hướng, mã HTTP, kích thước phản hồi, chữ ký ảnh và khung lỗi', async () => {
  for (const s of ['file:///a', 'http://127.0.0.1/x', 'https://a:b@example.org/', 'http://localhost']) assert.equal(sourceKey(s), null);
  const fake = (status, headers, body = ORANGE) => () => new Response(body, { status, headers });
  await assert.rejects(download(photo.url, fake(302, { location: 'file:///a' })), /invalid-url/);
  await assert.rejects(download(photo.url, fake(404)), /HTTP 404/);
  await assert.rejects(download(photo.url, fake(200, { 'content-length': '99999999' })), /invalid-response/);
  await assert.rejects(download(photo.url, fake(200, { 'content-type': 'text/html' })), /invalid-response/);
  await assert.rejects(download(photo.url, fake(200, { 'content-type': 'image/png' }, 'not an image')), /invalid-image/);
  assert.equal(sniff(Buffer.from('<svg></svg>')), null);
  assert.equal(sniff(ORANGE), 'webp');
  assert.throws(() => encode(Buffer.from('RIFF    WEBPbad')));
  assert.throws(() => encode(SMALL), /too-small/);
  assert.throws(() => encode(BANNER), /too-small/); // cạnh gốc 450, sau thu còn 315
});

test('chỉ nhận ảnh thật đủ lớn, loại cả ảnh trùng nội dung và ảnh phản hồi khác dự kiến', async (t) => {
  const f = setup(t);
  const files = [SMALL, BANNER, ORANGE, ORANGE, BLUE];
  f.research(work(...files.map((_, i) => ({ ...photo, url: photo.url + '?id=' + i }))));
  const request = async (url) => new Response(files[Number(new URL(url).searchParams.get('id'))]);
  const result = await f.run({ download: true, request });
  const [job] = result.cards;
  assert.equal(result.installed, 2);
  assert.deepEqual(job.failed.map((x) => x.error), ['too-small', 'too-small', 'duplicate-image']);
  assert.deepEqual(job.candidates.map((c) => [c.width, c.previewWidth, c.lowRes]), [[840, 840, false], [512, 512, true]]);
  assert.equal(job.candidates[0].sha256, sha(ORANGE));
  assert.ok(job.candidates.every((c) => c.status === 'pending-review'));
  assert.equal(readdirSync(f.rawDir).length, 2);
  assert.equal(f.read('cards/_candidates/index.json')['meo-ha'].file, null);
  assert.equal(f.read('cards/_candidates/review-index.json')[0].c.length, 2);
  assert.ok(!existsSync(join(f.out, 'meo-ha.webp')) && !existsSync(join(f.out, 'credits.json')));
});

test('lịch sử loại còn hiệu lực sau đổi tên, đổi URL, dọn tệp hoặc đổi manifest', async (t) => {
  const f = setup(t);
  f.init();
  const old = { ...photo, file: 'meo-ha-1.webp', sha256: sha(ORANGE) };
  f.put('cards/rejected.json', { 'meo-ha': [old.file] });
  f.put('cards/_candidates/manifest.json', { cards: [{ id: 'meo-ha', code: cat.code, candidates: [old] }] });
  f.research(work(photo, { ...photo, url: 'https://cdn.example.org/other' }));
  const first = await f.run({ download: true });
  assert.equal(first.installed, 0);
  assert.deepEqual(first.cards[0].failed.map((x) => x.error), ['rejected', 'rejected']);
  assert.deepEqual(f.received, ['https://cdn.example.org/other']);
  const second = await f.run({ download: true, request: async () => new Response(BLUE), manName: 'manifest.zz-new.json' });
  assert.equal(second.cards[0].candidates[0].file, 'meo-ha-2.webp');
  const saved = f.read('cards/_candidates/manifest.zz-new.json');
  assert.deepEqual(saved.cards[0].candidates[0], old);
  assert.deepEqual(f.read('cards/rejected.json'), { 'meo-ha': [old.file] });
  assert.equal(f.read('cards/_candidates/index.json')['meo-ha'].file, null);
  await assert.rejects(f.run({ download: true, manName: '../manifest.json' }), /manifest/);
});

test('gắn thủ công nhiều đợt, credit và ảnh chính thức không đổi khi xin ảnh thay thế', async (t) => {
  const f = setup(t);
  f.research(work(photo));
  const first = await f.run({ download: true, tag: 'p' });
  const [candidate] = first.cards[0].candidates;
  assert.equal(candidate.file, 'meo-ha-p1.webp');
  const approval = { id: 'meo-ha', file: candidate.file };
  assert.equal(f.apply({ approved: [approval] }).installed, 1);
  const credit = f.read('cards/credits.json')['meo-ha'];
  assert.equal(credit.author, photo.author);
  assert.equal(credit.license_url, photo.license_url);
  assert.equal(credit.context, photo.context);
  const original = readFileSync(join(f.out, 'meo-ha.webp'));
  f.research(work(photo, { ...photo, url: 'https://img.example.org/second' }));
  const blocked = await f.run({ download: true });
  assert.equal(blocked.cards[0].status, 'official');
  assert.equal(f.received.length, 1);
  const second = await f.run({ download: true, replace: true, request: async () => new Response(BLUE) });
  assert.equal(second.cards[0].failed[0].error, 'duplicate-url');
  assert.equal(second.installed, 1);
  assert.deepEqual(f.read('cards/credits.json')['meo-ha'], credit);
  assert.deepEqual(readFileSync(join(f.out, 'meo-ha.webp')), original);
  assert.equal(buildIndex(f.candidatesDir)['meo-ha'].file, '../meo-ha.webp');
  const replace = { id: 'meo-ha', file: second.cards[0].candidates[0].file };
  assert.equal(f.apply({ approved: [replace] }).installed, 0);
  assert.equal(f.apply({ approved: [{ ...replace, replaceIfSha256: sha(original) }] }).installed, 1);
  assert.equal(f.read('cards/credits.json')['meo-ha'].url, 'https://img.example.org/second');
});

test('chỉ mục giữ hành vi cũ nhưng không chọn ứng viên mới trước khi duyệt', () => {
  const pending = { file: 'wait.webp', status: 'pending-review' };
  assert.equal(pick([pending]), null);
  assert.equal(pick([pending, { file: 'no.webp', note: 'audit-reject' }, { file: 'old.webp' }]), 'old.webp');
});

test('tên meme từ credits cần khớp đủ id, tên và mã hiện tại, kể cả khi xin thay ảnh', async (t) => {
  const f = setup(t, { cards: [{ ...cat.view, code: cat.code }] });
  f.init();
  const credit = { name: cat.view.name, code: cat.code, meme: cat.meme, url: photo.url };
  f.put('cards/credits.json', { 'meo-ha': credit });
  f.research(work({ ...photo, url: 'https://other.example.org/new' }));
  const hit = await f.run({ replace: true });
  assert.equal(hit.cards[0].status, 'ready-to-fetch');
  assert.ok(hit.cards[0].queries.includes('"Huh Cat" meme'));
  for (const change of [{ code: dog.code }, { name: dog.view.name }]) {
    f.put('cards/credits.json', { 'meo-ha': { ...credit, ...change } });
    const miss = await f.run({ replace: true });
    assert.equal(miss.cards[0].status, 'pending-review');
    assert.ok(!miss.cards[0].queries.includes('"Huh Cat" meme'));
  }
});

test('tệp lỗi không ghi đè ứng viên hợp lệ ở đợt trước và không tái sử dụng tên sau khi dọn', async (t) => {
  const f = setup(t);
  f.init();
  const old = { file: 'meo-ha-1.webp', url: 'https://example.org/meme/1', note: 'lượt cũ' };
  const prior = { cards: [{ id: 'meo-ha', code: cat.code, candidates: [old] }] };
  f.put('cards/_candidates/manifest.zz-2.json', prior);
  f.research(work(photo));
  await assert.rejects(f.run({ download: true }), /manifest.zz-2/);
  assert.equal(f.received.length, 0);
  const result = await f.run({ download: true, manName: 'manifest.zz-2.json', request: async () => new Response('<html>') });
  assert.equal(result.installed, 0);
  assert.deepEqual(f.read('cards/_candidates/manifest.zz-2.json'), prior);
  const next = await f.run({ download: true, manName: 'manifest.zz-2.json' });
  assert.equal(next.cards[0].candidates[0].file, 'meo-ha-2.webp');
  assert.deepEqual(f.read('cards/_candidates/manifest.zz-2.json').cards[0].candidates[0], old);
});

test('ảnh cũ thiếu hash vẫn đối chiếu nội dung và giữ chỗ tên của gợi ý đã dọn', async (t) => {
  const f = setup(t);
  f.init();
  f.put('cards/_candidates/review-hints.json', { 'meo-ha': { file: 'meo-ha-1.webp', confidence: 'high' } });
  writeFileSync(join(f.out, 'old.webp'), ORANGE);
  f.research(work(photo));
  const same = await f.run({ download: true });
  assert.equal(same.cards[0].failed[0].error, 'duplicate-image');
  assert.equal(same.cards[0].failed[0].dupOf, 'old');
  const next = await f.run({ download: true, request: async () => new Response(BLUE) });
  assert.equal(next.cards[0].candidates[0].file, 'meo-ha-2.webp');
  assert.ok(next.cards[0].candidates[0].warnings.includes('low-resolution'));
});

test('không biến URL tham khảo thành truy vấn, vẫn giữ chú thích nguồn cũ', () => {
  const [card] = catalog([{ ...cat, meme: 'Huh Cat [S7] · ảnh: https://example.org/001' }]).cards;
  assert.ok(card.queries.includes('"Huh Cat" meme'));
  assert.ok(card.queries.every((term) => !term.includes('http')));
  const note = { ...photo, context: 'Frame 0:01.8 có phụ đề' };
  assert.deepEqual(rankCandidate(card, note).blockers, []);
  assert.ok(rankCandidate(card, { ...note, page: null }).blockers.includes('missing-source'));
  assert.ok(rankCandidate(card, { ...note, context: 'file:///x' }).blockers.includes('invalid-url'));
});

test('đổi id lá vẫn đi qua đúng tên ảnh cũ, credit cũ và bước duyệt thay thế', async (t) => {
  const id = 'chay-ve-nhat-do-trong-5-phut', assetId = 'chet-mat-het-do';
  const card = { code: 'MN21', aliases: ['Huh Cat'], view: { id, name: 'Chạy Về Nhặt Đồ Trong 5 Phút' } };
  const f = setup(t, [card]);
  f.init();
  f.put('cards/credits.json', { [assetId]: { code: card.code, name: 'Tên cũ' } });
  writeFileSync(join(f.out, assetId + '.webp'), BLUE);
  f.research([{ id: assetId, code: card.code, candidates: [photo] }]);
  assert.equal((await f.run()).cards[0].status, 'official');
  const job = (await f.run({ download: true, replace: true })).cards[0];
  assert.deepEqual([job.id, job.assetId], [id, assetId]);
  const file = job.candidates[0].file;
  assert.equal(file, assetId + '-1.webp');
  assert.equal(f.read('cards/_candidates/manifest.json').cards[0].id, assetId);
  assert.equal(f.apply({ approved: [{ id: assetId, file, replaceIfSha256: sha(BLUE) }] }).installed, 1);
  assert.equal(f.read('cards/credits.json')[assetId].url, photo.url);
  assert.ok(!existsSync(join(f.out, id + '.webp')));
  f.put('cards/credits.json', { [assetId]: { code: 'another-code' } });
  assert.equal((await f.run({ replace: true })).cards[0].skip, 'conflicting-credit');
  assert.throws(() => catalog([{ ...card.view, art: '../wrong' }]), /ID ảnh/);
});
