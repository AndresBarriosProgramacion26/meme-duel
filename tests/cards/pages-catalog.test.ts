import { expect, it } from 'vitest';
import { parseCatalog } from '../../design/data/catalog-md';
import { catalogTables, publicDefinitions } from '../../scripts/arena/pages-catalog';
import { buildCatalog, parseScores, systemNames } from '../../src/ui/gacha/catalog';

const source = import.meta.glob<string>(['../../docs/card-list-v1.md', '../../docs/cards/expansion-*.md'],
  { query: '?raw', import: 'default', eager: true });
const scores = Object.values(import.meta.glob<string>('../../docs/balance/scores-*.md',
  { query: '?raw', import: 'default', eager: true }));
const files = Object.entries(source).map(([file, md]) => ({ file, set: file, md }));
const published = files.map(f => ({ ...f, md: catalogTables(f.md) }));
const publicScores = scores.map(catalogTables);
// Danh sách kiểm độc lập. Nếu một hiệu ứng thật bị đổi dù chỉ một chữ, so sánh sẽ trượt.
const notes = [
  ' nhưng không dùng câu đó',
  ' (Sửa theo dedup 86, để khỏi trùng LK-14.)',
  ' (Sửa theo dedup 88, để khỏi trùng DO9.)',
  ' (Sửa theo dedup 89, để khỏi trùng AH-19.)',
  ' (Sửa theo dedup 111, để khỏi trùng LK-20.)',
];
const originalForPlayers = <T extends { meme?: string; text?: string }>(cards: T[]) =>
  cards.map(({ meme, ...rest }) => {
    if (rest.text) rest.text = notes.reduce((s, note) => s.replace(note, ''), rest.text);
    return rest;
  });
const withoutCaption = <T extends { meme?: string }>(cards: T[]) => cards.map(({ meme, ...rest }) => rest);

it('đọc đủ 933 lá, giữ thứ tự, mã, hệ, chỉ số, hiệu ứng, độ hiếm và điểm của Kho lẫn gacha', () => {
  const original = parseCatalog(files);
  const web = parseCatalog(published);
  expect(web.cards).toHaveLength(933);
  expect(web.problems).toEqual([]);
  expect({ ...web, cards: withoutCaption(web.cards) }).toEqual({ ...original, cards: originalForPlayers(original.cards) });
  expect(systemNames(published.map(x => x.md))).toEqual(systemNames(files.map(x => x.md)));
  expect(publicScores.map(parseScores)).toEqual(scores.map(parseScores));
  for (const withScores of [true, false]) {
    const actual = buildCatalog(published, withScores ? publicScores : []);
    const expected = buildCatalog(files, withScores ? scores : []);
    expect(withoutCaption(actual)).toEqual(originalForPlayers(expected));
  }
});

it('giữ nguyên các lệnh trong JSON, cả câu luật đứng sau phần đối soát', () => {
  type Definition = { id: string; text?: string };
  const sources = import.meta.glob<Definition[]>(['../../docs/balance/effects-v1.json', '../../docs/balance/effects-expansion/*.json'],
    { eager: true, import: 'default' });
  const original = Object.values(sources).flat();
  const clean = publicDefinitions(original);
  expect(clean.map(({ text, ...rules }) => rules)).toEqual(original.map(({ text, ...rules }) => rules));
  const at17 = original.findIndex(card => card.text?.includes('dedup 112'));
  expect(at17).toBeGreaterThan(-1);
  expect(clean[at17].text).toBe(original[at17].text!.replace(' (Sửa theo dedup 112, để khỏi trùng HL18.)', ''));
  expect(clean[at17].text).toContain('Nếu bạn điều khiển lá Sinh Viên: đặt 1 Tín chỉ lên lá đó.');
  expect(clean.some(card => card.text?.includes('để nháp quá lâu'))).toBe(true);
  expect(clean.some(card => /dedup|Vá hai bẫy đang yếu|nhưng không dùng câu đó/u.test(card.text ?? ''))).toBe(false);
});

it('bỏ câu giao việc và đường dẫn ứng viên trước khi nhập dữ liệu vào gói web', () => {
  const privateNote = /cần pin|bản nháp|đã cân nhắc nhưng loại|_candidates|khớp lỏng|card-images|dedup|chờ duyệt|chưa chắc đúng|chưa tìm được pin|https?:\/\//iu;
  expect(files.some(x => privateNote.test(x.md))).toBe(true);
  for (const md of [...published.map(x => x.md), ...publicScores]) expect(md.match(privateNote)?.[0]).toBeUndefined();
  for (const cards of [parseCatalog(published).cards, buildCatalog(published, publicScores)]) {
    expect(cards.find(c => c.code === 'DD1')?.meme).toContain('熊猫头表情包');
    expect(cards.find(c => c.code === 'DD2')?.meme).toContain('Kim Quán Trường');
    expect(cards.find(c => c.code === 'Q9')?.meme).toBe('Trollface');
    expect(cards.find(c => c.code === 'Q14')?.meme).toBe('Wojak Doomer');
    expect(cards.find(c => c.code === 'DD24')?.meme).toContain('Đi cặp với CN8 Bing Chilling');
    expect(cards.find(c => c.code === 'CN4')?.meme).toContain('Đi cặp với PT5, PT28');
    expect(cards.find(c => c.code === 'VC24')?.meme).toContain('Melt [AMV]');
  }
});

it('chỉ lọc cột tư liệu, giữ câu đùa trong tên và hiệu ứng, bỏ bảng soạn thảo và cột nháp', () => {
  const text = [
    '## Hệ A', 'Ghi chú riêng', '| Meme | Lý do loại |', '| A | Không dùng |', '',
    '| # | Tên | Loại | Chỉ số | Hiệu ứng | Meme gốc | Ghi chú |',
    '| DD1 | Đèn pin thu nhỏ | Phép | - | Để nháp quá lâu | Gấu [S1] · cần pin | Ghi chú riêng |',
    '| DD2 | Cần pin | Bẫy | - | - | Người cười [KĐ]. *Cần xác minh thêm.* | Chưa duyệt |',
    '', '| Mã | Lá | Đánh giá | Nội bộ |', '| 1 | A | ổn | Ghi chú riêng |',
  ].join('\n');
  const clean = catalogTables(text);
  expect(clean).toContain('|DD1|Đèn pin thu nhỏ|Phép|-|Để nháp quá lâu|Gấu|');
  expect(clean).toContain('|DD2|Cần pin|Bẫy|-|-|Người cười|');
  expect(clean).toContain('|1|A|ổn|');
  expect(clean).not.toMatch(/Ghi chú|Lý do loại|Không dùng|Cần xác minh|Chưa duyệt|Nội bộ/);
});
