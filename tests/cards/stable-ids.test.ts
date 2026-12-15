import { artId, waitingForArt, RENAMED_IDS, HELD, PENDING_ART } from '../../src/cards/identity';
import { publishedImage } from '../../src/cards/published-art';
import { attachCardImages, makeResolver } from '../../src/ui/gacha/images';
import titles from '../../src/cards/meme-titles.json';
import spec from '../../arena/data/illustrations.json';
import { loadCardImages, withImage } from '../../design/data/card-images';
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
});
