import { artId, waitingForArt, RENAMED_IDS } from '../../src/cards/identity';
import { makeResolver } from '../../src/ui/gacha/images';
import manifest from '../../public/cards/_candidates/index.json';
import { expect, it } from 'vitest';
import { parseCatalog } from '../../design/data/catalog-md';
import { buildCatalog } from '../../src/ui/gacha/catalog';
import { fresh, openPack, parseSave } from '../../src/ui/gacha/gacha';
import { ownedCopies } from '../../src/ui/gacha/owned';
import { CARD_DB, DECKS } from '../../src/game/decks';

const source = import.meta.glob<string>(['../../docs/card-list-v1.md','../../docs/cards/expansion-*.md'], { query: '?raw', import: 'default', eager: true });
const files = Object.entries(source).map(([file, md]) => ({ file, set: file, md }));
const library = parseCatalog(files).cards;
const packs = buildCatalog(files);

it('đồng nhất từng ID giữa kho, bộ sưu tập, bộ mẫu và engine', () => {
  const ids = Object.keys(CARD_DB).sort();
  expect(library.map(c => c.id).sort()).toEqual(ids);
  expect(packs.map(c => c.id).sort()).toEqual(ids);
  const found = new Set(packs.map(c => c.id));
  for (const { list } of DECKS) expect([...list.main, ...list.extra].every(id => found.has(id))).toBe(true);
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
  expect(packs.filter(c => waitingForArt(c.id)).map(c => c.code)).toEqual(['BD12']);
});

it('không dùng bí danh sưu tập để ghi đè một lá khác', () => {
  for (const [from, to] of Object.entries(RENAMED_IDS)) {
    expect(CARD_DB[from], from).toBeUndefined();
    expect(CARD_DB[to], to).toBeDefined();
  }
});
