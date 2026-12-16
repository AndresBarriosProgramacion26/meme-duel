import { describe, expect, it, vi } from 'vitest';
import common from '../../arena/data/i18n/common.json';
import web from '../../src/i18n/interface.json';
import { format, interpolate, language, languages, readPreference, selectLanguage, supported, typeName, word } from '../../src/i18n/locale';
import { eventText, phrase } from '../../src/i18n/phrases';
import { HELD } from '../../src/cards/identity';
import { describeCard } from '../../src/cards/describe';
import { CARD_DB } from '../../src/game/decks';
import { CARDS as examples } from '../../design/data/sample-cards';
import { parseCatalog } from '../../design/data/catalog-md';
import { catalogTables, publicDefinitions } from '../../scripts/arena/pages-catalog';

const packs = import.meta.glob<Record<string, string>>('../../src/i18n/locales/*.json', { import: 'default', eager: true });
const codes = Object.keys(packs).map(name => name.split('/').at(-1)!.slice(0, -5)).sort();
const manual = Object.values({ ...common.messages, ...web });
const holes = (s: string) => (s.match(/\{\d+\}/g) ?? []).sort().join();
const sameShape = (vi: string, translated?: string) => !!translated?.trim() && holes(vi) === holes(translated);

describe('Ngôn ngữ của bản web', () => {
  it('giữ thứ tự cột chung và biến chèn của từng câu', () => {
    expect(common.locales).toEqual(Object.keys(languages));
    expect(new Set(manual.map(row => row[0])).size).toBe(manual.length);
    expect(manual.filter(row => row.length !== common.locales.length || row.some(t => !sameShape(row[0], t)))).toEqual([]);
    const VI = Object.keys(packs['../../src/i18n/locales/en.json']);
    for (const [path, pack] of Object.entries(packs)) {
      expect(Object.keys(pack), path).toEqual(VI);
      expect(VI.filter(k => !sameShape(k, pack[k])), path).toEqual([]);
      expect(Object.entries(pack).filter(([k, v]) => /_candidates\/|dedup\b|·\s*cần pin/i.test(k + v)), path).toEqual([]);
    }
    expect(codes).toEqual(common.locales.filter(code => code !== 'vi').sort());
  });

  it('phủ lời của mọi mặt được phát hành, cả bản dùng khi đấu và thang Pendulum', () => {
    const raw = import.meta.glob<string>(['../../docs/card-list-v1.md', '../../docs/cards/expansion-*.md'],
      { query: '?raw', import: 'default', eager: true });
    const files = Object.entries(raw).map(([file, md]) => ({ file, set: file, md: catalogTables(md) }));
    const { cards } = parseCatalog(files);
    const known = new Set([...manual.map(row => row[0]), ...Object.keys(packs['../../src/i18n/locales/en.json'])]);
    const missing = new Set<string>();
    for (const c of cards) {
      if (HELD.has(c.id)) continue;
      const duel = describeCard(publicDefinitions([CARD_DB[c.id]])[0], id => CARD_DB[id]?.name);
      for (const s of [c.text, c.flavor, c.pendulumText, duel.text, duel.pendulumText]) {
        if (s && !known.has(s)) missing.add(c.code + ' · ' + s);
      }
    }
    for (const example of examples) {
      for (const s of [example.text, example.pendulumText, example.flavor])
        if (s && !known.has(s)) missing.add(example.id + ' · ' + s);
    }
    expect([...missing]).toEqual([]);
  });

  it('mặc định tiếng Việt ngay cả khi không có nơi lưu, ưu tiên lựa chọn mới nhất', async () => {
    const unavailable = () => { throw new Error('Lưu trữ bị chặn'); };
    vi.stubGlobal('localStorage', { getItem: unavailable, setItem: unavailable });
    try {
      expect(readPreference()).toBe('vi');
      expect(supported('constructor')).toBe(false);
      expect(supported('__proto__')).toBe(false);
      const earlier = selectLanguage('en');
      await selectLanguage('vi');
      expect(await earlier).toBe(false);
      expect(await selectLanguage('xx-test')).toBe(false);
      expect(language()).toBe('vi');
      expect(phrase('Lượt 5 · Bạn')).toBe('Lượt 5 · Bạn');
    } finally {
      vi.unstubAllGlobals();
    }
  });

  it('giữ nguyên tên riêng, kể cả chữ trùng với tộc và biến có trong tên', async () => {
    await selectLanguage('en', false);
    expect(phrase('Hoàng Thượng')).toBe('Hoàng Thượng');
    expect(typeName('Hoàng Thượng')).toBe('Feline Royalty');
    const player = () => 'Bạn{0}$&';
    expect(eventText('Người chơi 2 kích hoạt Thủ.', player)).toBe('Player 2 (Bạn{0}$&) activates Thủ.');
    expect(eventText('Người chơi 2 tế 1 quái.', player)).toContain('Tributes 1 monster.');
    expect(eventText('Người chơi 2 tế 2 quái.', player)).toContain('Tributes 2 monsters.');
    expect(interpolate('{1} ☆ {0} ☆ {1}', ['Bạn{1}', '$&'])).toBe('$& ☆ Bạn{1} ☆ $&');
    expect(format('Thêm 1 {0}', 'Bạn')).toBe('Add 1 Bạn');
    expect(phrase('Hiện 9 / 929 lá')).toBe('Showing 9 of 929 cards');
    expect(phrase('Triệu hồi (−3 Donate)')).toContain('−3 Donations');
    expect(phrase('Triệu hồi đặc biệt (−4 Khoáng)')).toContain('−4 Minerals');
    expect(phrase('Triệu hồi (−900 LP)')).toContain('−900 LP');
    expect(phrase('1 nguyên liệu Xyz')).toBe('1 Xyz Material');
    expect(phrase('2 counter')).toBe('2 counters');
    expect(phrase('Mũi tên trên trái')).toBe('Arrow top left');
    expect(phrase('Lượt 5 · Bạn')).toBe('Turn 5 · You');
    expect(word('Mã tự đặt 123')).toBe('Mã tự đặt 123');
    await selectLanguage('vi', false);
    expect(eventText('Người chơi 2 kích hoạt Thủ.', player)).toBe('Bạn{0}$& kích hoạt Thủ.');
  });

  it('đổi tên pha nhất quán và ghép nhãn Phép/Bẫy đúng khi biểu tượng nằm riêng', async () => {
    for (const code of codes) {
      expect(await selectLanguage(code, false)).toBe(true);
      expect(eventText('Pha Chuẩn bị.', () => ''), code).toContain(phrase('pha Chờ'));
      expect(word('nước'), code).toBe(word('Nước'));
      expect(phrase('Sang pha Chính 1'), code).toContain(phrase('pha Chính 1'));
      expect(phrase('[Bẫy Phản'), code).toBe('[' + word('Bẫy Phản ↯').replace(/\s*↯\s*$/u, ''));
      expect(eventText('Người chơi 2 Triệu hồi thường Mèo.', () => 'A{1}$&'), code).toContain('A{1}$&');
    }
    await selectLanguage('vi', false);
  });
});
