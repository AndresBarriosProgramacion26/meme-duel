import { artId, waitingForArt, RENAMED_IDS, HELD, PENDING_ART } from '../../src/cards/identity';
import { printMatcher } from '../../src/cards/print-search';
import { publishedImage } from '../../src/cards/published-art';
import { attachCardImages, makeResolver } from '../../src/ui/gacha/images';
import titles from '../../src/cards/meme-titles.json';
import spec from '../../arena/data/illustrations.json';
import { loadCardImages, withImage } from '../../design/data/card-images';
import manifest from '../../public/cards/_candidates/index.json';
import { expect, it } from 'vitest';
import { parseCatalog } from '../../design/data/catalog-md';
import { buildCatalog } from '../../src/ui/gacha/catalog';
import { printRarity } from '../../src/ui/card/rarity';
import baseScores from '../../docs/balance/scores-v1.md?raw';
import expansionScores from '../../docs/balance/scores-expansion.md?raw';
import { claimStarter, craft, dismantle, dismantleExtras, fresh, openPack, PACKS, packsFor, parseSave, starterDeck } from '../../src/ui/gacha/gacha';
import { deckLimit, ownedCopies } from '../../src/ui/gacha/owned';
import { createGame, DeckError } from '../../src/engine/setup';
import { CARD_DB, DECKS } from '../../src/game/decks';

const source = import.meta.glob<string>(['../../docs/card-list-v1.md','../../docs/cards/expansion-*.md'], { query: '?raw', import: 'default', eager: true });
const files = Object.entries(source).map(([file, md]) => ({ file, set: file, md }));
const library = parseCatalog(files).cards;
const packs = buildCatalog(files);

it('độ hiếm công khai theo cùng bảng điểm với gói bài và Rust', () => {
  const scored = buildCatalog(files, [baseScores, expansionScores]);
  for (const {id, rarity} of scored) expect(printRarity(id), id).toBe(HELD.has(id) ? 'N' : rarity);
});

it('đồng nhất từng ID giữa kho, bộ sưu tập, bộ mẫu và engine', () => {
  const ids = Object.keys(CARD_DB).sort();
  expect(library.map(c => c.id).sort()).toEqual(ids);
  expect(packs.map(c => c.id).sort()).toEqual(ids);
  expect(new Map(library.map(c=>[c.id,c.code]))).toEqual(new Map(packs.map(c=>[c.id,c.code])));
  const found = new Set(packs.map(c => c.id));
  for (const { list } of DECKS) expect([...list.main, ...list.extra].every(id => found.has(id))).toBe(true);
});

it('dùng cùng tên đã đối chiếu nhưng vẫn mua và chơi bằng ID từ trước', () => {
  const catalog = new Map(library.map(c => [c.id, c.name]));
  const shop = new Map(packs.map(c => [c.id, c.name]));
  for (const [id, title] of Object.entries(titles)) {
    expect(title).toBe(title.trim());
    expect(title).not.toMatch(/[\t\r\n]/);
    expect(CARD_DB[id]?.name, id).toBe(title);
    expect(catalog.get(id), id).toBe(title);
    expect(shop.get(id), id).toBe(title);
  }
  const byCode = (code: string) => packs.find(c => c.code === code)!;
  expect(byCode('RL24').id).not.toBe(byCode('Q20').id);
  expect(byCode('BR-14').id).not.toBe(byCode('BR-10').id);
  expect(byCode('CE1-MM-E1').name).toBe('Chonky Cat');
});

it('giữ các lá chờ đối chứng trong lịch sử, ngừng phát qua gói và bộ mẫu', () => {
  const held = packs.filter(c => HELD.has(c.id));
  expect(held.map(c => c.code).sort()).toEqual(['BR-12', 'BR-13', 'N22', 'N4']);
  for (const { list } of DECKS) {
    expect([...list.main, ...list.extra].some(id => HELD.has(id))).toBe(false);
  }
  const save = fresh();
  const before = JSON.stringify(save);
  const pull = openPack(save, { id: 'hold', name: 'hold', hue: 0, blurb: '', filter: c => HELD.has(c.id) },
    packs, () => .5);
  expect(pull).toBeNull();
  expect(JSON.stringify(save)).toBe(before);
});

it('giữ nguyên các bản đã sở hữu của lá tạm rút nhưng chặn tạo, phá và thêm vào bộ', () => {
  for (const c of packs.filter(card => HELD.has(card.id))) {
    const text = JSON.stringify({ ...fresh(), dust: 1000, cards: { [c.id]: { base: 1, glossy: 1 } } });
    const save = parseSave(text);
    const owned = ownedCopies({ getItem: () => text });
    expect(owned(c.id)).toBe(2);
    expect(deckLimit(owned, c.id)).toBe(0);
    expect(craft(save, c)).toBeNull();
    expect(dismantle(save, c, 'glossy')).toBe(false);
    expect(parseSave(JSON.stringify(save))).toEqual(JSON.parse(text));
    save.cards[c.id]!.base = 4;
    expect(dismantleExtras(save, packs)).toBe(0);
    expect(save.cards[c.id]).toEqual({ base: 4, glossy: 1 });
    const replacement = HELD.get(c.id)!;
    expect(save.cards[replacement]).toBeUndefined();
    expect(craft(save, packs.find(card => card.id === replacement)!, () => .99)).toBe('base');
    expect(deckLimit(() => 4, replacement)).toBe(3);
  }
});

it('loại lá tạm rút khỏi danh sách có thể mở và không tiêu lượt nhận bộ trống', () => {
  const held = packs.filter(c => HELD.has(c.id));
  const offers = [...PACKS, ...packsFor(packs, new Map())];
  for (const c of held) {
    expect(offers.some(p => p.filter(c)), c.code).toBe(false);
    const save = fresh();
    const before = JSON.stringify(save);
    const tag = c.tags[0]!;
    expect(starterDeck(held, tag).size).toBe(0);
    expect(claimStarter(save, held, tag)).toBe(false);
    expect(JSON.stringify(save)).toBe(before);
  }
});

it('từ chối lá tạm rút cho cả hai ghế trước khi chia, vẫn giữ định nghĩa lịch sử', () => {
  const valid = DECKS[0]!.list;
  for (const id of HELD.keys()) {
    const old = { ...valid, main: [id, ...valid.main.slice(1)] };
    for (const seat of [0, 1]) {
      const start = () => createGame({ decks: seat ? [valid, old] : [old, valid], seed: 5, db: CARD_DB });
      expect(start).toThrow(DeckError);
      expect(start).toThrow(/tạm rút/);
    }
    const extra = { ...valid, extra: [id] };
    expect(() => createGame({ decks: [extra, valid], seed: 5, db: CARD_DB })).toThrow(/tạm rút/);
    expect(old.main[0]).toBe(id);
    expect(CARD_DB[id]?.id).toBe(id);
  }
});

it('giữ sáu mã và ID cũ sau khi đặt tên Vũ Công Người Brazil', () => {
  const ids = ['ke-nhay-mua-bi-phong-an', 'tay-phai-cua-ke-nhay-mua', 'tay-trai-cua-ke-nhay-mua',
    'chan-phai-cua-ke-nhay-mua', 'chan-trai-cua-ke-nhay-mua', 'phan-giua-cua-ke-nhay-mua'];
  for (const [i, id] of ids.entries()) {
    const name = CARD_DB[id]!.name;
    expect(name).toMatch(/Vũ Công Người Brazil$/);
    const code = 'X' + (i + 1);
    expect(library.find(c => c.code === code)).toMatchObject({id, name});
    expect(packs.find(c => c.code === code)).toMatchObject({id, name});
  }
});

it('tìm đủ sáu mảnh bằng tên in cũ và mới, chỉ thêm US18 khi tìm đúng tên meme', () => {
  const codes = ['X1', 'X2', 'X3', 'X4', 'X5', 'X6'];
  for (const q of ['Kẻ Nhảy Múa', '  ke  NHAY mua ', 'Kẻ Nhảy Múa'.normalize('NFD'),
    'Vũ Công Người Brazil', 'VU CONG NGUOI BRAZIL', 'Ricardo Milos']) {
    const match = printMatcher(q);
    const ricardo = q === 'Ricardo Milos';
    for (const list of [library, packs]) {
      const found = list.filter(c => match(c.code, c.name.includes(q) || !!c.text?.includes(q)));
      expect(found.map(c => c.code).sort()).toEqual(ricardo ? ['US18', ...codes] : codes);
      expect(found.filter(c => c.name.endsWith('Vũ Công Người Brazil'))).toHaveLength(6);
      expect(found.some(c => HELD.has(c.id))).toBe(false);
    }
  }
  expect(printMatcher('vu cong nguoi brazil')('US18', true)).toBe(false);
  expect(printMatcher('vu cong')('US18', true)).toBe(true);
  expect(printMatcher('ricardo milos')('US18', false)).toBe(true);
});

it('tra từng tên in cũ có hoặc không có dấu và từ “của”', () => {
  const lookup = (q: string) => {
    const match = printMatcher(q);
    return packs.filter(c => match(c.code, false)).map(c => c.code);
  };
  const titles = ['Kẻ Nhảy Múa Bị Phong Ấn', 'Tay Phải của Kẻ Nhảy Múa', 'Tay Trái của Kẻ Nhảy Múa',
    'Chân Phải của Kẻ Nhảy Múa', 'Chân Trái của Kẻ Nhảy Múa', 'Phần Giữa của Kẻ Nhảy Múa'];
  for (const [i, title] of titles.entries()) {
    for (const q of [title, title.replace(' của ', ' ')]) {
      expect(lookup(q)).toEqual(['X' + (i + 1)]);
      expect(lookup(q.normalize('NFD').replace(/\p{M}/gu, ''))).toEqual(['X' + (i + 1)]);
    }
  }
  expect(lookup('tay trai ke nhay mua')).toEqual(['X3']);
  expect(lookup('Bị Phong Ấn')).toEqual(['X1']);
  for (const q of ['', '   ', 'kể nhảy múa', 'hay mua', 'MX1']) expect(lookup(q)).toEqual([]);
});

it('phân biệt BR-03 và RL3 cùng tên kể cả khi chỉ đọc một file hoặc đảo thứ tự đọc', () => {
  const pair = files.filter(f => /expansion-(01|20)\.md/.test(f.file));
  for (const list of [pair, [...pair].reverse(), [pair[0]!], [pair[1]!]]) {
    for (const cards of [parseCatalog(list).cards, buildCatalog(list)]) {
      const copies = cards.filter(c => c.name === 'Tung Tung Tung Sahur');
      expect(copies).toHaveLength(list.length);
      for (const c of copies) expect(CARD_DB[c.id]?.atk).toBe(c.atk);
    }
  }
});

it('cộng đúng bản cũ, không lẫn hai lá cùng tên hoặc nhân số bản khi nạp lại', () => {
  const cards = { 'tung-tung-tung-sahur': { base: 2 }, 'tung-tung-tung-sahur-2': { gold: 1 },
    'i-am-a-star': { base: 1, royal: 2 }, 'tenma-tsukasa-ngoi-sao-tuong-lai': { base: 1 } };
  const text = JSON.stringify({ ...fresh(), cards });
  const owned = ownedCopies({ getItem: () => text });
  const save = parseSave(text);
  expect(owned('tenma-tsukasa-ngoi-sao-tuong-lai')).toBe(4);
  expect(save.cards['tenma-tsukasa-ngoi-sao-tuong-lai']).toEqual({ base: 2, royal: 2 });
  expect(save.cards['tung-tung-tung-sahur']).toEqual({ base: 2 });
  expect(save.cards['meme-nay-se-lam-ban-thung-thung-thung-thung-sahur']).toEqual({ gold: 1 });
  expect(parseSave(JSON.stringify(save))).toEqual(save);
});

it('đếm đúng số lá mở được mà vẫn giữ gói của hệ khi chỉ chờ ảnh', () => {
  const tag = 'test';
  const ready = packs.filter(c => !PENDING_ART.has(c.code)).slice(0, 11);
  const pending = packs.find(c => c.code === 'BD12')!;
  const held = packs.find(c => c.code === 'BR-12')!;
  const group = [...ready, pending, held].map(c => ({ ...c, tags: [tag] }));
  const offers = packsFor(group, new Map());
  expect(offers.map(p => p.id)).toEqual(['all', 'he:test']);
  for (const p of offers) expect(group.filter(p.filter)).toHaveLength(ready.length);
  expect(packsFor(group.filter(c => c.id !== pending.id), new Map()).map(p => p.id)).toEqual(['all']);
});

it('lá chờ ảnh giữ trong kho nhưng không thể rút và gói trống không trừ Like', () => {
  const save = fresh();
  const before = JSON.stringify(save);
  expect(library.some(c => c.code === 'BD12')).toBe(true);
  const pulls = openPack(save, { id: 'test', hue: 1, name: 'test', blurb: '', filter: c => c.code === 'BD12' }, packs, () => .5);
  expect(pulls).toBeNull();
  expect(JSON.stringify(save)).toBe(before);
});

it('giữ ảnh đã duyệt cho mọi ID, kể cả lá từng rút gọn tên', () => {
  const lookup = makeResolver(manifest);
  const byId: Record<string, { file: string | null; official: boolean }> = manifest;
  for (const c of packs) {
    const key = lookup(c);
    if (waitingForArt(c.id)) { expect(key).toBeNull(); continue; }
    expect(artId(c.id), c.id).toBe(key);
    expect(byId[artId(c.id)]?.official, c.id).toBe(true);
  }
  const pending = Object.entries(spec).filter(([, rule]) => rule.mode === 'pending').map(([code]) => code).sort();
  expect(pending).toContain('BD12');
  expect(packs.filter(c => waitingForArt(c.id)).map(c => c.code).sort()).toEqual(pending);
  expect([...PENDING_ART].sort()).toEqual(pending);
  for (const id of HELD.keys()) expect(waitingForArt(id)).toBe(true);
});

it('không dùng bí danh sưu tập để ghi đè một lá khác', () => {
  for (const [from, to] of Object.entries(RENAMED_IDS)) {
    expect(CARD_DB[from], from).toBeUndefined();
    expect(CARD_DB[to], to).toBeDefined();
  }
});

it('cả ba trang chỉ dùng ảnh đã duyệt, gồm đúng phần ảnh trong vùng giới hạn', async () => {
  const shots = await loadCardImages();
  const visible = packs.map(c => ({...c, image: '/cards/_candidates/old.webp'}));
  const count = attachCardImages(visible, '/game/');
  const rules = new Map<string, { mode: string; sourceRegion?: number[] }>(Object.entries(spec));
  let restricted = 0;
  for (const c of visible) {
    const rule = rules.get(c.code);
    const art = artId(c.id);
    const expected = rule?.mode === 'pending' ? undefined : rule?.sourceRegion
      ? `cards/frames/${art}.jpg` : `cards/${art}.webp`;
    if (rule?.sourceRegion) restricted++;
    expect(c.image, c.code).toBe(expected && '/game/' + expected);
    expect(publishedImage(c.id), c.code).toBe(expected && '/' + expected);
    expect(withImage(c, shots).image, c.code).toBe(expected && '/' + expected);
  }
  expect(count).toBe(visible.length - PENDING_ART.size);
  expect(restricted).toBeGreaterThan(0);
  expect(publishedImage('../_candidates')).toBeUndefined();
  expect(publishedImage('unknown-but-well-formed')).toBeUndefined();
  expect(publishedImage('tat-thong-bao')).toBeUndefined();
  expect(publishedImage('thi')).toBe('/cards/frames/thi.jpg');
});
