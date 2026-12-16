import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { fromCardDef, kindLabel, renderCard, type CardView, type LinkArrow, type MonsterType } from '../../src/ui/card';

// Kiểm cấu trúc từ cùng entry point với sân, tay bài và Kho bài.
// Hình học, phông và overflow chạy trong Edge ở design/card-qa.html và design/text-audit.html.
class CardElement {
  className = '';
  dataset: Record<string, string> = {};
  innerHTML = '';
  lang = '';
  title = '';
  querySelector(): null { return null; }
}
const monster: CardView = {
  id: 'mau', name: 'Ẫm Ờ · thử dấu', kind: 'monster', monsterType: 'effect', race: 'Cư Dân Mạng',
  attribute: 'anh-sang', tags: ['ai-hoi'], level: 4, atk: 1800, def: 1000, code: 'MD-01',
  text: 'Khi lá này bị phá hủy: rút 1 lá.',
};
const kinds = ['normal', 'effect', 'ritual', 'fusion', 'synchro', 'xyz'] as const;

beforeEach(() => {
  vi.stubGlobal('document', { createElement: () => new CardElement() });
  vi.stubGlobal('requestAnimationFrame', vi.fn(() => 1));
});
afterEach(() => vi.unstubAllGlobals());

describe('khung lá', () => {
  it('chỉ cho soi thẻ ngửa ở màn chi tiết, giữ kín ID và độ hiếm của lá úp', () => {
    const ur = { ...monster, id: 'hoang-thuong', rarity: 'UR' as const };
    const hidden = renderCard(ur, { faceDown: true, inspect: true, mode: 'detail' });
    expect(hidden.dataset).toEqual({});
    expect(hidden.innerHTML).not.toContain('hoang-thuong');
    for (const mode of ['hand', 'field'] as const) {
      expect(renderCard(ur, { mode, inspect: true }).dataset.stock).toBeUndefined();
    }
    expect(renderCard({ ...ur, token: true }, { mode: 'detail', inspect: true }).dataset.stock).toBeUndefined();
    expect(renderCard(ur, { mode: 'detail' }).dataset.stock).toBeUndefined();
    expect(renderCard(ur, { mode: 'detail', inspect: true }).dataset.stock).toBe('UR');
  });

  it.each(kinds)('vẽ khung %s và đúng số sao/hạng', (monsterType) => {
    const c = { ...monster, monsterType, rank: 5 };
    const el = renderCard(c);
    expect(el.className).toContain('mc--' + monsterType);
    expect(el.innerHTML.match(/class="mc-star"/g)).toHaveLength(monsterType === 'xyz' ? 5 : 4);
    expect(el.innerHTML.includes('mc-line--rank')).toBe(monsterType === 'xyz');
    expect(el.innerHTML).toContain('ATK/</small>1800');
    expect(el.innerHTML).toContain('DEF/</small>1000');
  });

  it('giữ hướng Link theo dữ liệu engine, mã lá và Link Rating', () => {
    const card = fromCardDef({ ...monster, monsterType: 'link', linkRating: 3, linkArrows: ['top', 'bottomLeft', 'br'] });
    const el = renderCard(card);
    expect(el.className).toContain('mc--link');
    expect(el.innerHTML.match(/class="mc-arr/g)).toHaveLength(8);
    const active = [...el.innerHTML.matchAll(/mc-arr is-on" data-pos="([^"]+)"/g)].map((match) => match[1]);
    expect(active.sort()).toEqual(['bl', 'br', 't']);
    expect(el.innerHTML).toContain('LINK–</small>3');
    expect(el.innerHTML).not.toMatch(/DEF\/|mc-star/);
    expect(el.innerHTML).toContain('class="mc-id">MD-01');
  });

  it('gắn đúng cả tám vị trí mũi tên', () => {
    const linkArrows: LinkArrow[] = ['tl', 't', 'tr', 'l', 'r', 'bl', 'b', 'br'];
    for (const linkArrow of linkArrows) {
      const card = { ...monster, monsterType: 'link' as const, linkRating: 1, linkArrows: [linkArrow] };
      const el = renderCard(card, { mode: 'field' });
      expect(el.innerHTML.match(/mc-arr is-on/g)).toHaveLength(1);
      expect(el.innerHTML).toContain('mc-arr is-on" data-pos="' + linkArrow + '"');
    }
  });

  it.each<MonsterType>(kinds)('vẽ Pendulum %s, hai Scale và hai hiệu ứng', (monsterType) => {
    const c = { ...monster, monsterType, pendulum: true, pendulumScale: 0, pendulumText: 'Hiệu ứng ô trên.', tuner: true };
    const el = renderCard(c);
    expect(el.className).toContain('mc--' + monsterType);
    expect(el.className).toContain('mc--pend');
    expect(el.innerHTML).toContain('mc-copy--pend"><p>Hiệu ứng ô trên.');
    expect(el.innerHTML).toContain(monster.text);
    expect(el.innerHTML).toContain('Pendulum / Tuner');
    expect(el.innerHTML.match(/Scale (trái|phải) 0/g)).toHaveLength(2);
    expect(el.innerHTML).toContain('title="Pendulum Scale">P0');
  });

  it('gọi đúng Token mặc định và Token có mã riêng', () => {
    for (const token of [{ id: 'token' }, { id: 'token-keo-con' }, { id: 'thu-mo', token: true }]) {
      const c = { ...monster, monsterType: 'normal' as const, ...token };
      const el = renderCard(c);
      expect(el.className).toContain('mc--token');
      expect(el.innerHTML).toContain(' / Token]');
      expect(kindLabel(c)).toBe('Token');
    }
  });

  it.each([
    ['spell', 'normal', 'Phép Thường'], ['spell', 'continuous', 'Phép Duy trì'],
    ['spell', 'equip', 'Phép Trang bị'], ['spell', 'field', 'Phép Sân'],
    ['spell', 'quickplay', 'Phép Nhanh'], ['spell', 'ritual', 'Phép Nghi lễ'],
    ['spell', 'fusion', 'Phép Dung hợp'], ['trap', 'normal', 'Bẫy Thường'],
    ['trap', 'continuous', 'Bẫy Duy trì'], ['trap', 'counter', 'Bẫy Phản'],
  ] as const)('vẽ %s %s với nhãn %s', (kind, subtype, label) => {
    const el = renderCard({ ...monster, kind, subtype });
    expect(el.className).toContain('mc--' + kind);
    expect(el.innerHTML).toContain('mc-line--st"><span>[' + label);
    expect(el.innerHTML).not.toMatch(/mc-stats|mc-star/);
    expect(el.innerHTML.includes('mc-st-ico')).toBe(subtype !== 'normal');
  });

  it('dùng Phép Thường khi thiếu subtype và giới hạn hàng sao quá dài', () => {
    expect(renderCard({ ...monster, kind: 'spell', subtype: 'lạ' }).innerHTML).toContain('[Phép Thường]');
    expect(renderCard({ ...monster, level: 1000 }).innerHTML.match(/class="mc-star"/g)).toHaveLength(13);
    expect(renderCard({ ...monster, level: 0 }).innerHTML).not.toContain('mc-star');
  });
});

describe('trạng thái, cách hiển thị và ảnh', () => {
  it('chỉ gắn viền theo ID công khai trên sân, trên tay và khi phóng to', () => {
    for (const mode of ['field','hand','detail'] as const) {
      for (const [id, rim] of [['mat-cuoi','UR'],['tay-phai-cua-ke-nhay-mua','SR'],['mau',undefined]] as const) {
        const c = { ...monster, id };
        const front = renderCard(c, { mode });
        expect(front.dataset.rim).toBe(rim);
        expect(front.dataset.id).toBe(id);
        expect(renderCard(c, { mode, faceDown: true }).dataset).toEqual({});
        expect(renderCard({ ...c, token: true }, { mode }).dataset.rim).toBeUndefined();
      }
    }
  });

  it('chỉ vẽ mặt sau và nhãn lá úp', () => {
    const el = renderCard({ ...monster, image: '/secret.webp' }, { faceDown: true, position: 'def', negated: true });
    expect(el.className).toBe('mc mc--md mc--def mc--back');
    expect(el.title).toBe('Lá úp');
    expect(el.innerHTML).not.toMatch(/mc-face|img|Vô hiệu|MD-01|1800/);
  });

  it('vẽ đồng thời nguyên liệu, counter và chỉ số đã đổi', () => {
    const el = renderCard({ ...monster, monsterType: 'xyz' },
      { size: 'lg', position: 'def', atk: 2200, def: 120, materials: 2, counters: 3, selected: true, targetable: true, negated: true });
    expect(el.className).toBe('mc mc--lg mc--def is-selected is-targetable is-negated mc--xyz');
    expect(el.innerHTML).toContain('class="is-up">2200');
    expect(el.innerHTML).toContain('class="is-down">120');
    expect(el.innerHTML).toContain('2 nguyên liệu Xyz">◎2');
    expect(el.innerHTML).toContain('3 counter">●3');
    expect(el.innerHTML).toContain('class="mc-negated">Vô hiệu');
  });

  it('giữ cả API size và API mode, bỏ lượt đo chữ ở sân', () => {
    const legacy = renderCard(monster, { size: 'sm' });
    expect(legacy.className).toContain('mc--sm');
    expect(legacy.title).toBe(monster.name);
    expect(requestAnimationFrame).not.toHaveBeenCalled();
    expect(renderCard(monster, { size: 'sm', mode: 'detail' }).className).toContain('mc--lg');
    expect(renderCard(monster, { mode: 'hand' }).className).toContain('mc--md');
  });

  it('escape chữ và đường dẫn, truyền đúng ứng viên ảnh theo mật độ điểm ảnh', () => {
    const el = renderCard({
      ...monster, name: '<tag "mẫu">', text: 'A & B', image: '/ảnh gốc.webp',
      imageSources: [{ src: '/ảnh nhỏ.webp', width: 192, height: 144 }, { src: '/ảnh nét.webp', width: 768, height: 576 }],
    });
    expect(el.innerHTML).toContain('&lt;tag &quot;mẫu&quot;&gt;');
    expect(el.innerHTML).toContain('A &amp; B');
    expect(el.innerHTML).toContain('srcset="/ảnh%20nhỏ.webp 192w, /ảnh%20nét.webp 768w"');
    expect(el.innerHTML).toContain('sizes="auto, 300px"');
    expect(el.innerHTML).toContain('--source-ratio:1.3333333333333333');
    expect(el.innerHTML).not.toContain('onerror');
    expect(renderCard(monster).innerHTML).toContain('Chưa có ảnh');
  });
});
