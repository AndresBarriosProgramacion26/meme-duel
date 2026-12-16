import baseHidden from '../../docs/balance/effects-expansion/01.json';
import supplement from '../../docs/balance/effects-expansion/ce1.json';
import { validateCard } from '../../src/cards/validate';
import { attackLimit } from '../../src/engine/battle';
import { currentAtk } from '../../src/engine/continuous';
import { countersOn } from '../../src/engine/effects/counters';
import { defOf } from '../../src/engine/effects/filter';
import { legalActions } from '../../src/engine/legal';
import { CARD_DB as CARD_DB_VISIBLE, CARD_DB_ALL as CARD_DB } from '../../src/game/decks';
import { scenario, uid } from '../helpers/scenario';
import { act, activate, next, passAll, pick, RULE_CARDS } from '../rules/_util';

const db = [...Object.values(CARD_DB), ...RULE_CARDS];

test('CE1 Brainrot: Bobrito cho mượn nguyên liệu từ mộ, Tric Trac đốt theo nhóm đã xáo', () => {
  let s = scenario({ db, turn: 2, p0: { hand: ['bobrito-bandito'], mmz: [{ id: 'tric-trac-baraboom' }],
    gy: ['orangutini-ananassini'], extra: ['brainrot-hop-the'] } });
  const [bobrito, tric, borrowed, boss] = [uid(s, 0, 'hand'), uid(s, 0, 'mmz'), uid(s, 0, 'gy'), uid(s, 0, 'extra')];
  s = passAll(act(s, 0, { type: 'normalSummon', uid: bobrito, tributes: [] }));
  s = passAll(pick(s, 0, borrowed));
  s = act(s, 0, { type: 'extraSummon', uid: boss, method: 'contactFusion' });
  s = passAll(pick(pick(s, 0, bobrito, tric, borrowed), 0, 5));
  expect(s.cards[boss]).toMatchObject({ zone: 'emz', properlySummoned: true });
  expect(s.players[0].deck).toEqual(expect.arrayContaining([bobrito, tric, borrowed]));
  expect(s.players[1].lp).toBe(7400);
});

test('CE1 Mèo: Chipi đổi thế Happy và gọi lại hiệu ứng hồi LP', () => {
  let s = scenario({ db, p0: { hand: ['chipi-chipi-chapa-chapa'], mmz: [{ id: 'happy-happy-happy' }] } });
  const happy = uid(s, 0, 'mmz');
  s = passAll(act(s, 0, { type: 'normalSummon', uid: uid(s, 0, 'hand'), tributes: [] }));
  s = passAll(pick(s, 0, happy));
  expect(s.prompt?.kind).toBe('optionalTrigger');
  s = passAll(pick(s, 0, s.prompt!.options[0]));
  expect(s.cards[happy].position).toBe('def');
  expect(s.players[0].lp).toBe(8600);
  expect(s.players[0].specialSummonsThisTurn).toBe(0);
});

test('CE1 Mèo: hai Chipi có thể bỏ qua lần lặp để kết thúc chuỗi', () => {
  const cat = 'chipi-chipi-chapa-chapa';
  let s = scenario({ db, p0: { hand: [cat], mmz: [{ id: cat }] } });
  const [first, second] = [uid(s, 0, 'hand'), uid(s, 0, 'mmz')];
  s = passAll(act(s, 0, { type: 'normalSummon', uid: first, tributes: [] }));
  s = passAll(pick(s, 0, second));
  expect(s.prompt?.kind).toBe('optionalTrigger');
  s = passAll(pick(s, 0, s.prompt!.options[0]));
  s = passAll(pick(s, 0, first));
  expect(s.prompt?.kind).toBe('optionalTrigger');
  s = pick(s, 0);
  expect(s.prompt).toBeNull();
  expect(s.chain).toEqual([]);
});

test('CE1 Sinh Viên: Đi Học Muộn có Tín chỉ rồi làm nguyên liệu cho Đồ Án Nhóm', () => {
  const student = 'di-hoc-muon-bi-ghi-ten';
  let s = scenario({ db, turn: 2, turnPlayer: 1, phase: 'end', p0: {
    hand: [student], mmz: [{ id: student }], deck: ['r-zero'], extra: ['do-an-nhom-mot-nguoi-ganh'],
  } });
  const late = uid(s, 0, 'hand'), classmate = uid(s, 0, 'mmz'), project = uid(s, 0, 'extra');
  s = next(s);
  s = passAll(activate(s, 0, late));
  expect(s.cards[late].zone).toBe('mmz');
  expect(countersOn(s.cards[late], 'tin-chi')).toBe(1);
  for (let i = 0; i < 3; i++) s = passAll(next(s));
  s = act(s, 0, { type: 'extraSummon', uid: project, method: 'xyz' });
  s = passAll(pick(pick(s, 0, classmate, late), 0, 0));
  s = passAll(pick(activate(s, 0, project), 0, late));
  expect(countersOn(s.cards[project], 'tin-chi')).toBe(1);
  expect(currentAtk(s, project)).toBe(3200);
});

test('CE1 Mixi: dùng Donate gọi Đô Đốc và loại bỏ lá úp', () => {
  let s = scenario({ db, p0: { hand: ['toc-truong-cosplay-do-doc'], field: 'phong-stream-cua-toc-truong' },
    p1: { stz: [{ id: 'r-destroy-trap', set: true, setTurn: 1 }] } });
  const admiral = uid(s, 0, 'hand'), studio = uid(s, 0, 'field'), target = uid(s, 1, 'stz');
  s.cards[studio].namedCounters = { donate: 3 };
  s = passAll(act(s, 0, { type: 'normalSummon', uid: admiral, tributes: [] }));
  s = passAll(pick(s, 0, target));
  expect(s.cards[target].zone).toBe('banished');
  expect(countersOn(s.cards[studio], 'donate')).toBe(0);
});

test('CE1 CKG: Jett triệu hồi một mình không sinh Gà Chiên', () => {
  const s = scenario({ db, p0: { hand: ['jett-tran-dance'] } });
  const summoned = passAll(act(s, 0, { type: 'normalSummon', uid: uid(s, 0, 'hand'), tributes: [] }));
  expect(summoned.players[0].mmz.filter(uid => uid !== null)).toHaveLength(1);
});

test('Absolute Sangtraan cần ít nhất ba quái CKG 4 sao', () => {
  const extra = ['sangtraan-dai-ca'];
  const two = [{ id: 'jett-tran-dance' }, { id: 'ganh-team-valorant' }];
  const recognize = (s: ReturnType<typeof scenario>) => legalActions(s, 0)
    .some(a => a.type === 'extraSummon' && a.uid === uid(s, 0, 'extra'));
  expect(recognize(scenario({ db, p0: { mmz: two, extra } }))).toBe(false);
  expect(recognize(scenario({ db, p0: { mmz: [...two, { id: 'angseng' }], extra } }))).toBe(true);
});

test('CE1 CKG: Jett sinh Gà Chiên khi có quái CKG khác, Chuồng Gà cộng LP và Token làm nguyên liệu', () => {
  let s = scenario({ db, turn: 2, p0: { hand: ['jett-tran-dance'], stz: [{ id: 'chuong-ga' }],
    mmz: [{ id: 'toc-truong-cosplay-do-doc' }, { id: 'angseng' }], extra: ['ga-chien-vang'] } });
  const [mixi, gold] = [uid(s, 0, 'mmz'), uid(s, 0, 'extra')];
  s = passAll(act(s, 0, { type: 'normalSummon', uid: uid(s, 0, 'hand'), tributes: [] }));
  const token = s.players[0].mmz.find(u => u !== null && s.cards[u].token)!;
  expect(defOf(s, token).id).toBe('token-ga-chien');
  expect(s.players.map(p => p.lp)).toEqual([8200, 7800]);
  s = act(s, 0, { type: 'extraSummon', uid: gold, method: 'xyz' });
  s = passAll(pick(pick(s, 0, mixi, token), 0, 0));
  expect(s.cards[token].zone).toBe('overlay');
  expect(s.cards[gold].overlay).toContain(token);
  s = passAll(pick(activate(s, 0, gold), 0, token));
  expect(s.cards[token]).toBeUndefined();
  expect(s.players.map(p => p.lp)).toEqual([9000, 7000]);
});

test('CE1 Ngọt: Thắng Ngọt P.3 gọi Kẹo Con để Dung hợp Tìm Người Nhà', () => {
  let s = scenario({ db, p0: { hand: ['thang-ngot-meme-p-3', 'feat'], deck: ['keo-con'], extra: ['tim-nguoi-nha'] } });
  const [thang, feat] = s.players[0].hand;
  const candy = uid(s, 0, 'deck'), fusion = uid(s, 0, 'extra');
  s = passAll(act(s, 0, { type: 'normalSummon', uid: thang, tributes: [] }));
  s = passAll(pick(s, 0, candy));
  const token = s.players[0].mmz.find(u => u !== null && s.cards[u].token)!;
  s = passAll(activate(s, 0, feat));
  s = pick(pick(s, 0, fusion), 0, thang, token);
  s = passAll(pick(s, 0, 0));
  s = passAll(pick(s, 0, thang));
  expect(s.cards[fusion]).toMatchObject({ zone: 'mmz', properlySummoned: true });
  expect(s.players[0].hand).toContain(thang);
});

test('CE1 F1: Pit Stop xóa counter lốp rồi Get In There cho tay đua đánh thêm', () => {
  let s = scenario({ db, turn: 2, p0: { hand: ['pit-stop-1-8-giay', 'get-in-there-lewis'],
    mmz: [{ id: 'honey-badger' }], stz: [{ id: 'lop-cung' }] }, p1: { mmz: [{ id: 'r-zero' }, { id: 'r-zero' }] } });
  const [pit, radio] = s.players[0].hand;
  const [driver, tire, first, second] = [uid(s, 0, 'mmz'), uid(s, 0, 'stz'), uid(s, 1, 'mmz'), uid(s, 1, 'mmz', 1)];
  Object.assign(s.cards[tire], { equippedTo: driver, namedCounters: { vong: 2 } });
  const attackWithTire = currentAtk(s, driver);
  s = passAll(pick(activate(s, 0, pit), 0, driver));
  expect(countersOn(s.cards[tire], 'vong')).toBe(0);
  expect(currentAtk(s, driver)).toBe(attackWithTire + 600);
  s = passAll(next(s));
  s = act(s, 0, { type: 'attack', attacker: driver, target: first });
  s = passAll(activate(s, 0, radio));
  expect(attackLimit(s, driver)).toBe(2);
  expect(legalActions(s, 0)).toContainEqual({ type: 'attack', attacker: driver, target: second });
});

test('CE1 VTuber dùng thang của Pekora và Kiara để gọi cặp OkaKoro hồi LP', () => {
  let s = scenario({ db, p0: { stz: [{ id: 'peko-peko' }, null, null, null, { id: 'kikkeriki' }], hand: ['mogu-mogu'] } });
  const mogu = uid(s, 0, 'hand');
  s = act(s, 0, { type: 'pendulumSummon' });
  s = passAll(pick(pick(s, 0, mogu), 0, 0));
  expect(s.cards[mogu].zone).toBe('mmz');
  expect(s.players[0].lp).toBe(8500);
});

test('CE1 Tổng Tài: Thư Ký làm vật tế, tìm quái nhỏ và kích hoạt hiệu ứng của lá vừa hiến tế', () => {
  const hidden = [...baseHidden, ...supplement].flatMap(item => {
    const card = validateCard(item);
    return card.ok && card.card.tags.includes('tong-tai') ? [card.card] : [];
  });
  const secretary = 'thu-ky-moi-vao-lam', executive = 'co-da-thanh-cong-choc-gian-toi';
  const nextHire = 'nguoi-phu-nu-cua-toi-ai-dam-dong';
  let s = scenario({ db: [...hidden, ...RULE_CARDS], turn: 3, p0: { hand: [executive],
    mmz: [{ id: secretary }], deck: [secretary, nextHire] }, p1: { mmz: [{ id: 'r-l5' }] } });
  const manager = uid(s, 0, 'hand'), tribute = uid(s, 0, 'mmz'), enemy = uid(s, 1, 'mmz'), search = uid(s, 0, 'deck');
  s.cards[enemy].lastAttackTurn = 2;
  s = passAll(act(s, 0, { type: 'normalSummon', uid: manager, tributes: [tribute] }));
  if (s.prompt?.kind === 'triggerOrder') s = passAll(pick(s, 0, ...s.prompt.options));
  for (let i = 0; i < 4 && s.prompt; i++) {
    if (s.prompt.kind === 'target') s = passAll(pick(s, 0, s.prompt.options.includes(enemy) ? enemy : search));
    else s = passAll(s);
  }
  expect(s.cards[manager].zone).toBe('mmz');
  expect(s.cards[enemy].zone).toBe('gy');
  expect(s.players[0].hand).toContain(search);
  expect(CARD_DB_VISIBLE[secretary]).toBeUndefined();
});
