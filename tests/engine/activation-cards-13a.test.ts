import { CARD_DB } from '../../src/game/decks';
import { scenario, uid } from '../helpers/scenario';
import { act, passAll } from '../rules/_util';

test('Ăng Seng có thể tự gọi từ tay khi đối thủ gọi quái đủ ATK', () => {
  let s = scenario({ db: Object.values(CARD_DB), turn: 2, turnPlayer: 1, p0: { hand: ['angseng'] },
    p1: { hand: ['simply-lovely'], mmz: [{ id: 'vo-tri' }, { id: 'vo-tri' }] } });
  const ang = uid(s, 0, 'hand');
  s = passAll(act(s, 1, { type: 'normalSummon', uid: uid(s, 1, 'hand'), tributes: [uid(s, 1, 'mmz'), uid(s, 1, 'mmz', 1)] }));
  expect(s.players[0].mmz).toContain(ang);
});

