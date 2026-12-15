import { coverage, decks, samples } from '../../scripts/bot-train/decks';
import { HELD } from '../../src/cards/identity';
import { matchDatabase } from '../../src/bot/seat';
import { createGame } from '../../src/engine/setup';
import { CARD_DB, DECKS } from '../../src/game/decks';

test('công cụ huấn luyện dùng nguyên các bộ mẫu và phủ mọi lá chơi được bằng bộ hợp lệ', () => {
  expect(samples).toBe(DECKS);
  expect(decks.slice(0, samples.length)).toEqual(samples);
  expect(coverage.missing).toEqual([]);
  expect(coverage.held).toEqual([
    'ban-nhau-thieu-mot-nguoi', 'banh-mi-ten-lua', 'ca-ro-cam-dep-lao', 'hoi-cau-nao-kho-cau-do',
  ]);
  expect(coverage.cards + coverage.held.length).toBe(Object.keys(CARD_DB).length);
  expect(new Set(decks.map(deck => deck.id)).size).toBe(decks.length);
  for (const { list } of decks) {
    expect([...list.main, ...list.extra].some(id => HELD.has(id))).toBe(false);
    const pair = [list, list] as const;
    expect(() => createGame({ decks: [...pair], seed: 260_001, db: matchDatabase([...pair], CARD_DB) })).not.toThrow();
  }
});
