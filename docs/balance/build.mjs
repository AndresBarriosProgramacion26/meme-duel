// Nguồn duy nhất cho phần cân bằng: định nghĩa lá (CardDef, mục 7 spec) + "giá" từng hiệu ứng.
// Chạy:  node docs/balance/build.mjs            -> effects-v1.json, scores-v1.md, engine-gaps.md, changelog.md
//        node docs/balance/build.mjs --patch-md -> thêm: áp các thay đổi chữ vào docs/card-list-v1.md (chạy 1 lần)
// Công thức và bảng giá giải thích trong budget.md. Số liệu ở đây là ước lượng, mô phỏng bot sẽ chỉnh lại.
import { readFileSync, writeFileSync } from 'node:fs';

const here = (f) => new URL(f, import.meta.url);

import { BM, K, NAMED, SPELL_TRAP, LINK, GENERIC_LV, B, P, rep, it } from './budget.mjs';

// ───────────────────────── Trợ giúp dựng CardDef ─────────────────────────
const slug = (s) => s.normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'd')
  .toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
const ARCH = {
  'ai-hoi': { attribute: 'anh-sang', race: 'Người Hóng' },
  'lat-keo': { attribute: 'bong-toi', race: 'Dân Quay Xe' },
  'ca-khia': { attribute: 'lua', race: 'Anh Hùng Bàn Phím' },
  'toang': { attribute: 'nuoc', race: 'Dân Văn Phòng' },
  'hoi-ae': { attribute: 'dat', race: 'Anh Em Xã Hội' },
  'trung-lap': { attribute: 'gio', race: 'Cư Dân Mạng' },
  'phong-an': { attribute: 'bong-toi', race: 'Cư Dân Mạng' },
};
const titles = new Map(Object.entries(JSON.parse(readFileSync(here('../../src/cards/meme-titles.json'), 'utf8'))));
const CARDS = [];
let SECTION = '';
const sec = (s) => { SECTION = s; };
// meta: { code, p: items, b: budgetOverride, was: {atk,def,p,text}, why, md: [[from,to],...], note }
function add(def, meta) {
  def.id ??= slug(def.name);
  def.name = titles.get(def.id) ?? def.name;
  if (CARDS.some((c) => c.def.id === def.id)) throw new Error('trùng id ' + def.id);
  CARDS.push({ def, meta: { section: SECTION, ...meta } });
}
function mon(code, name, tags, L, atk, def, effects, meta = {}, o = {}) {
  const a = ARCH[tags[0]] ?? ARCH['trung-lap'];
  const d = { name, kind: 'monster', monsterType: effects.length ? 'effect' : 'normal', ...a, level: L, atk, def, tags, ...o, effects };
  add(d, { code, ...meta, budget: meta.b ?? B.main(L), stat: atk + def / 2 });
}
function ex(code, name, tags, monsterType, o, atk, def, materials, effects, budget, meta = {}) {
  const a = ARCH[tags[0]] ?? ARCH['trung-lap'];
  const d = { name, kind: 'monster', monsterType, ...a, ...o, atk, ...(monsterType === 'link' ? {} : { def }), tags, materials, effects };
  add(d, { code, ...meta, budget, stat: atk + (monsterType === 'link' ? 0 : def / 2) });
}
function st(code, name, tags, kind, subtype, effects, meta = {}, o = {}) {
  add({ name, kind, subtype, tags, ...o, effects }, { code, ...meta, budget: meta.b ?? SPELL_TRAP[kind][subtype], stat: 0 });
}

// filters / targets / actions
const OPP = 'opponent', ME = 'self';
const SELF = { select: 'self' }, EV = { select: 'eventCard' }, CHAIN = { select: 'chainLink' };
const pick = (filter, count = 1, min) => ({ select: 'chosen', filter, count, ...(min != null ? { min } : {}) });
const every = (filter) => ({ select: 'all', filter });
const mm = (o = {}) => ({ zone: 'mmz', kind: 'monster', ...o });                 // quái trên sân
const oppMon = (o = {}) => mm({ side: OPP, faceUp: true, ...o });
const myMon = (o = {}) => mm({ side: ME, ...o });
const deckF = (o = {}) => ({ side: ME, zone: 'deck', ...o });
const handF = (o = {}) => ({ side: ME, zone: 'hand', ...o });
const gyF = (o = {}) => ({ side: ME, zone: 'gy', ...o });
const A = {
  dmg: (amount, o = {}) => ({ type: 'damage', amount, ...o }),
  heal: (amount) => ({ type: 'heal', amount }),
  pay: (amount) => ({ type: 'payLP', amount }),
  draw: (amount = 1) => ({ type: 'draw', amount }),
  discard: (target, o = {}) => ({ type: 'discard', target, ...o }),
  destroy: (target) => ({ type: 'destroy', ...(target ? { target } : {}) }),
  banish: (target) => ({ type: 'banish', ...(target ? { target } : {}) }),
  toGY: (target) => ({ type: 'sendToGrave', ...(target ? { target } : {}) }),
  bounce: (target) => ({ type: 'bounce', ...(target ? { target } : {}) }),
  negate: () => ({ type: 'negate', target: CHAIN }),
  negEff: (o = {}) => ({ type: 'negateEffect', ...o }),
  negAtk: () => ({ type: 'negateAttack' }),
  stat: (amount, o = {}) => ({ type: 'changeStat', stat: 'atk', amount, duration: 'turn', ...o }),
  setStat: (amount, o = {}) => ({ type: 'setStat', stat: 'atk', amount, duration: 'turn', ...o }),
  pos: (target, position) => ({ type: 'changePosition', ...(target ? { target } : {}), ...(position ? { position } : {}) }),
  ss: (target, o = {}) => ({ type: 'specialSummon', target, ...o }),
  token: (count, o = {}) => ({ type: 'summonToken', count, token: { name: 'Thằng bạn', level: 3, atk: 0, def: 0, tags: ['hoi-ae'] }, ...o }),
  search: (filter, count = 1) => ({ type: 'search', target: pick(filter, count) }),
  mill: (count, side = ME) => ({ type: 'mill', count, side }),
  win: () => ({ type: 'winGame' }),
};
const W = (event, by, card) => ({ event, ...(by ? { by } : {}), ...(card ? { card } : {}) });
// trigger; mặc định when.card = 'self' ("khi lá này…"); truyền card: undefined để bỏ
const T = (event, actions, o = {}) => ({ type: 'trigger', when: W(event, o.by, 'card' in o ? o.card : 'self'), ...strip(o, ['by', 'card', 'w']), actions });
const strip = (o, ks) => Object.fromEntries(Object.entries(o).filter(([k]) => !ks.includes(k)));
const OPT = { oncePerTurn: true };

// ═════════════════════════ 1. AI HỎI ═════════════════════════
sec('Ai Hỏi');
const AH = ['ai-hoi'];
mon('AH-01', 'Ai hỏi?', AH, 4, 1700, 1000, [
  T('summoned', [{ type: 'cannotActivate', duration: 'untilNextTurnEnd' }], { target: pick({ side: OPP, zone: 'stz', faceUp: false }) }),
], { p: [P.x('khoá 1 lá úp tới hết lượt kế', 350)] });
mon('AH-02', 'Seen không rep', AH, 3, 1000, 1000, [
  { type: 'quick', speed: 2, ...OPT, when: W('activateMonsterEffect', OPP, { zone: 'hand' }), actions: [A.negate(), A.bounce(SELF)] },
], { p: [P.x('vô hiệu hiệu ứng quái trên tay (hẹp)', 400), P.x('tự về tay (né phá)', 100)],
  was: { atk: 1200, def: 1400 }, why: 'Vô hiệu lặp lại mỗi lần triệu hồi lại + chỉ số cao so với lá 3 sao (+21%). Hạ chỉ số, giữ hiệu ứng.',
  md: [['| L3 1200/1400 | Nhanh (1 lần/lượt): khi đối thủ kích hoạt hiệu ứng của quái trên tay', '| L3 1000/1000 | Nhanh (1 lần/lượt): khi đối thủ kích hoạt hiệu ứng của quái trên tay']] });
mon('AH-03', 'Bộ trưởng trả lời?', AH, 6, 2200, 1600, [
  { type: 'quick', speed: 2, from: 'hand', condition: { oppActivationsThisTurnAtLeast: 2 }, actions: [A.ss(SELF)] },
  { type: 'quick', speed: 2, ...OPT, when: W('activated', OPP, { targets: { side: ME, tag: 'ai-hoi' } }), actions: [A.negate()] },
], { p: [P.ssSelf(0.6), rep(P.x('vô hiệu hiệu ứng chọn mục tiêu lá Ai Hỏi', 360), 1.5, 'mỗi lượt')],
  was: { atk: 2300, def: 2000 }, why: 'Tự gọi từ tay mà chỉ số ngang quái 6 sao cần tế, thêm vô hiệu lặp lại (+22%). Hạ chỉ số.',
  md: [['| L6 2300/2000 | Có thể triệu hồi đặc biệt từ tay', '| L6 2200/1600 | Có thể triệu hồi đặc biệt từ tay']] });
mon('AH-04', 'Hỏi chấm', AH, 2, 600, 600, [
  T('normalSummoned', [A.ss(pick(handF({ kind: 'monster', tag: 'ai-hoi', levelMax: 4 })))], { optional: true }),
], { p: [P.ssHand()] });
mon('AH-05', 'Ủa alo?', AH, 4, 1500, 1500, [
  { type: 'ignition', from: 'hand', condition: { control: { filter: mm({ side: OPP }), min: 1 }, controlNone: { filter: mm({ side: ME }) } }, actions: [A.ss(SELF)] },
], { p: [P.ssSelf(0.7)] });
mon('AH-06', 'Khum quan tâm', AH, 4, 1800, 800, [{ type: 'continuous', static: ['cannotBeTargetedByOpponent'] }],
  { p: [P.untargetable()], was: { atk: 1800, def: 0 }, why: 'Yếu (−16%): 4 sao 1800/0 chỉ có né mục tiêu. Tăng DEF 0 → 800.',
    md: [['| L4 1800/0 | Không thể bị chọn làm mục tiêu', '| L4 1800/800 | Không thể bị chọn làm mục tiêu']] });
mon('AH-07', 'Đang soạn tin…', AH, 1, 0, 0, [
  T('usedAsMaterial', [A.draw(1), { type: 'grantStatic', static: ['cannotBeDestroyedByBattle'], target: { select: 'summonedWithMaterial' }, duration: 'turn' }], { w: {}, materialFor: 'link' }),
], { p: [P.draw(1), P.x('quái Link đó không bị phá do chiến đấu lượt này', 200)],
  was: { name: 'Đã đọc', atk: 0, def: 0, p: [P.search(1), P.x('cộng dồn với "Seen 9 giờ trước" = tìm 2 lần', 0)] },
  why: 'Trùng meme "đã xem/đã đọc" với Seen không rep, và trùng hiệu ứng tìm Bẫy với "Seen 9 giờ trước" (dùng làm nguyên liệu cho nó là tìm 2 lá). Đổi tên + hiệu ứng theo dedup-report #5, đổi tìm bài thành bốc 1.',
  md: [['| 7 | Đã đọc | Q | L1 0/0 | Nếu lá này vào mộ làm nguyên liệu Link: thêm 1 Bẫy Ai Hỏi từ bộ lên tay. | "Đã đọc 23:59" |',
    '| 7 | Đang soạn tin… | Q | L1 0/0 | Nếu lá này vào mộ làm nguyên liệu Link: bốc 1 lá; quái Link đó không bị phá bởi chiến đấu ở lượt này. | Dấu "đang soạn tin…" rồi im |']] });
mon('AH-08', 'Cạn lời', AH, 4, 1400, 1600, [
  T('activateSpell', [A.stat(300, { target: every(myMon({ tag: 'ai-hoi', faceUp: true })) })], { by: OPP, card: undefined }),
], { p: [P.x('+300 ATK cả hệ mỗi Phép đối thủ', 180)] });
mon('AH-09', 'Thuê bao quý khách…', AH, 5, 2100, 1200, [
  T('summoned', [A.banish()], { target: pick({ side: OPP, zone: 'gy' }) }),
], { p: [P.banishGY(1)], was: { name: 'Chặn luôn', p: [P.banishGY(1), P.x('khoá hiệu ứng mộ 1 lượt', 300)] },
  why: 'Trùng meme "Block" với lá Block, và trùng vế khoá mộ với "Tắt thông báo" (dedup #3, #13). Đổi tên, bỏ vế khoá mộ; điểm vẫn trong ngân sách (−5%).',
  md: [['| 9 | Chặn luôn | Q | L5 2100/1200 | Khi được triệu hồi: loại bỏ 1 lá trong mộ đối thủ; lượt này đối thủ không thể kích hoạt hiệu ứng trong mộ. | "Block luôn cho lành" |',
    '| 9 | Thuê bao quý khách… | Q | L5 2100/1200 | Khi được triệu hồi: loại bỏ 1 lá trong mộ đối thủ. | "Thuê bao quý khách vừa gọi tạm thời không liên lạc được" |']] });
mon('AH-10', 'Hỏi gì nói nấy', AH, 4, 1900, 1200, [], { p: [] });
st('AH-11', 'Bơ đẹp', AH, 'trap', 'counter', [
  { type: 'activate', speed: 3, when: W('activateSpell', OPP), actions: [A.negate(), A.destroy({ select: 'chainLinkCard' })] },
], { p: [P.negSpell(), P.x('phá lá đó', 50)], was: { name: 'Ai hỏi (bẫy)' },
  why: 'Trùng tên/meme với quái "Ai hỏi?" (dedup #1). Chỉ đổi tên, hiệu ứng giữ nguyên (đúng ngân sách).',
  md: [['| 11 | Ai hỏi (bẫy) | Bẫy Phản | — | Khi đối thủ kích hoạt Phép: vô hiệu và phá lá đó. | Lá gốc "Ai hỏi" |',
    '| 11 | Bơ đẹp | Bẫy Phản | — | Khi đối thủ kích hoạt Phép: vô hiệu và phá lá đó. | "Cho ăn bơ" |']] });
st('AH-12', 'Ý kiến hay đấy nhưng…', AH, 'trap', 'counter', [
  { type: 'activate', speed: 3, cost: [A.pay(1000)], when: W('summonAttempt', OPP), actions: [{ type: 'negateSummon' }, A.destroy(EV)] },
], { p: [P.negSummon(), P.pay(1000)], was: { p: [P.negSummon(), P.pay(1500)] },
  why: 'Yếu (−41%): trả 1500 LP cho 1 lần vô hiệu triệu hồi đắt hơn mọi bẫy cùng loại trong bộ. Giảm chi phí 1500 → 1000.',
  md: [['| Bẫy Phản | — | Trả 1500 LP. Khi đối thủ triệu hồi quái', '| Bẫy Phản | — | Trả 1000 LP. Khi đối thủ triệu hồi quái']] });
st('AH-13', 'Ai mượn?', AH, 'trap', 'normal', [
  { type: 'activate', speed: 2, when: W('attackDeclared', OPP), actions: [A.negAtk(), { ...A.ss(pick(handF({ kind: 'monster', tag: 'ai-hoi' }), 1, 0)), optional: true }] },
], { p: [P.negAttack(), rep(P.ssHand(), 0.7, 'nếu có trên tay')] });
st('AH-14', 'Tắt thông báo', AH, 'trap', 'continuous', [{ type: 'continuous', static: ['oppCannotActivateFromGY'] }],
  { p: [P.x('khoá hiệu ứng mộ đối thủ (lâu dài, tuỳ đối thủ)', 600)] });
st('AH-15', 'Block', AH, 'spell', 'quickplay', [
  { type: 'activate', speed: 2, target: pick(oppMon()), actions: [A.negEff({ duration: 'turn' })] },
], { p: [P.negEffTurn()], note: 'Hơi yếu nhưng là Phép Nhanh dùng được trong lượt đối thủ; giữ.' });
st('AH-16', 'Hóng biến', AH, 'spell', 'normal', [{ type: 'activate', speed: 1, actions: [A.search({ ...deckF(), kind: 'monster', tag: 'ai-hoi' })] }],
  { p: [P.search(1)], was: { name: 'Đọc mà không rep' }, why: 'Trùng meme với "Seen không rep" (dedup #4). Chỉ đổi tên.',
    md: [['| 16 | Đọc mà không rep | Phép Thường |', '| 16 | Hóng biến | Phép Thường |'], ['Thêm 1 quái Ai Hỏi từ bộ lên tay. | "Đọc mà không rep" |', 'Thêm 1 quái Ai Hỏi từ bộ lên tay. | "Hóng biến" |']] });
st('AH-17', 'Chế độ không làm phiền', AH, 'spell', 'continuous', [
  { type: 'trigger', when: W('activateSpell', OPP), ...OPT, actions: [A.dmg(400)] },
], { p: [rep(P.burn(400), 2.4, '~3 lượt đối thủ')], was: { p: [rep(P.burn(500), 2.4, '~3 lượt đối thủ')] },
  why: 'Đốt máu lặp lại mỗi lượt đối thủ, ghép được vào bộ đốt máu Cà Khịa (Ai Hỏi không nên đốt ngang hệ đốt). 500 → 400.',
  md: [['Lần đầu mỗi lượt đối thủ kích hoạt Phép: đối thủ mất 500 LP.', 'Lần đầu mỗi lượt đối thủ kích hoạt Phép: đối thủ mất 400 LP.']] });
st('AH-18', 'Phòng chat bị khoá', AH, 'spell', 'field', [
  { type: 'continuous', modifiers: [{ stat: 'atk', amount: 300, filter: myMon({ tag: 'ai-hoi', faceUp: true }) }] },
  { type: 'trigger', ...OPT, when: W('linkSummoned', ME, { tag: 'ai-hoi', linkRatingMin: 2 }), actions: [A.draw(1)] },
], { p: [P.atkTeam(300), P.draw(1)], was: { p: [P.atkTeam(300), rep(P.draw(1), 1.5, 'mọi Link kể cả Link-1')] },
  why: 'Phép Sân vừa +ATK vừa bốc bài mỗi lượt (+29%); "Seen 9 giờ trước" (Link-1) quá rẻ để kích. Chỉ tính quái Link-2 trở lên.',
  md: [['Khi quái Link Ai Hỏi được triệu hồi (1 lần/lượt): bốc 1 lá.', 'Khi quái Link Ai Hỏi từ Link-2 trở lên được triệu hồi (1 lần/lượt): bốc 1 lá.']] });
st('AH-19', 'Hỏi lắm thế', AH, 'trap', 'continuous', [
  { type: 'trigger', ...OPT, when: W('addedToHand', OPP, { notByDraw: true }), actions: [A.discard(pick({ side: OPP, zone: 'hand' }), { chooser: 'opponent' })] },
], { p: [rep(P.x('đối thủ bỏ 1 lá khi tìm bài', 360), 1.5)], was: { p: [P.x('đối thủ bỏ 1 lá khi tìm bài, 1 lần', 360)] },
  why: 'Yếu (−35%): bẫy thường dùng 1 lần, điều kiện hẹp. Đổi thành Bẫy Duy trì, 1 lần/lượt.',
  md: [['| 19 | Hỏi lắm thế | Bẫy Thường | — | Khi đối thủ thêm lá từ bộ lên tay ngoài lượt bốc: họ phải bỏ 1 lá.', '| 19 | Hỏi lắm thế | Bẫy Duy trì | — | 1 lần/lượt, khi đối thủ thêm lá từ bộ lên tay ngoài lượt bốc: họ phải bỏ 1 lá.']] });
st('AH-20', 'Im lặng là vàng', AH, 'spell', 'normal', [
  { type: 'activate', speed: 1, actions: [{ type: 'grantStatic', static: ['cannotActivateTraps'], side: 'both', duration: 'turn' }, A.draw(1)] },
], { p: [P.draw(1), P.x('khoá Bẫy hai bên 1 lượt', 100)] });
ex('AH-E1', 'Seen 9 giờ trước', AH, 'link', { linkRating: 1, linkArrows: ['bottom'] }, 800, 0,
  { link: { min: 1, max: 1, filter: mm({ tag: 'ai-hoi', levelMax: 4 }) } },
  [T('linkSummoned', [A.search({ ...deckF(), kind: 'trap', tag: 'ai-hoi' })])], B.link(1), { p: [P.search(1)] });
ex('AH-E2', 'Rep tin nhắn', AH, 'link', { linkRating: 2, linkArrows: ['bottomLeft', 'bottomRight'] }, 1700, 0,
  { link: { min: 2, max: 2 } },
  [T('linkSummoned', [A.draw(1)], { condition: { materialsInclude: { tag: 'ai-hoi' } } })], B.link(2),
  { p: [rep(P.draw(1), 0.8, 'cần nguyên liệu Ai Hỏi')], was: { atk: 1500 }, why: 'Yếu (−17%). ATK 1500 → 1700.',
    md: [['| Link-2 | 1500 ↙↘ | 2 quái. Khi được Link Summon có dùng quái Ai Hỏi', '| Link-2 | 1700 ↙↘ | 2 quái. Khi được Link Summon có dùng quái Ai Hỏi']] });
ex('AH-E3', 'Ai Hỏi – Bộ Trưởng', AH, 'link', { linkRating: 2, linkArrows: ['left', 'right'] }, 1600, 0,
  { link: { min: 2, max: 2, filter: mm({ tag: 'ai-hoi' }) } },
  [{ type: 'quick', speed: 2, ...OPT, when: W('activated', OPP, { targets: { side: ME } }), actions: [A.negate()] }], B.link(2),
  { p: [rep(P.x('vô hiệu hiệu ứng chọn mục tiêu', 360), 1.5)] });
ex('AH-E4', 'Không Ai Hỏi', AH, 'link', { linkRating: 3, linkArrows: ['left', 'bottom', 'right'] }, 2400, 0,
  { link: { min: 2, filter: mm({ monsterType: 'effect' }) } },
  [{ type: 'continuous', static: ['lockOppZonesInArrowColumns'] }], B.link(3),
  { p: [P.x('khoá tối đa 2 ô quái của đối thủ', 600)], was: { p: [P.x('mũi tên ←↓→ không bao giờ chỉ vào ô đối thủ → hiệu ứng chết', 0)] },
    why: 'Mũi tên ←↓→ chỉ vào ô của chính mình, nên câu "ô của đối thủ bị mũi tên chỉ vào" không bao giờ xảy ra (lá thành quái thường, −27%). Viết lại rõ: khoá ô đối thủ cùng cột với ô mà ← → chỉ tới (tối đa 2 ô).',
    md: [['**Ô của đối thủ bị mũi tên lá này chỉ vào thì không dùng được.**', '**Đối thủ không thể dùng các ô Main Monster Zone của họ nằm cùng cột với ô mà mũi tên ← → của lá này chỉ tới (tối đa 2 ô).**']] });
ex('AH-E5', 'Hội Đồng Không Ai Hỏi', AH, 'link', { linkRating: 4, linkArrows: ['topLeft', 'topRight', 'bottomLeft', 'bottomRight'] }, 3000, 0,
  { link: { min: 3, include: { monsterType: 'link', tag: 'ai-hoi' } } },
  [T('linkSummoned', [A.bounce()], { target: pick({ side: OPP, zone: ['mmz', 'stz', 'field'] }, 2, 0) })], B.link(4),
  { p: [P.bounce(2)] });

// ═════════════════════════ 2. LẬT KÈO ═════════════════════════
sec('Lật Kèo');
const LK = ['lat-keo'];
const pend = (scale, pendulumEffects = []) => ({ pendulum: true, pendulumScale: scale, pendulumEffects });
mon('LK-01', 'Quay xe', LK, 4, 1500, 1500, [
  T('destroyed', [{ type: 'placeInPendulumZone', target: SELF }], { optional: true, condition: { fromZone: 'mmz' } }),
], { p: [P.pend(), P.x('Scale: đổi ATK/DEF 1 quái khi đang thua', 200), P.x('bị phá thì lên ô Pendulum', 200)] },
  pend(2, [{ type: 'ignition', ...OPT, condition: { lpLowerThanOpponent: true }, target: pick(mm({ faceUp: true, side: 'any' })), actions: [{ type: 'swapStats', duration: 'turn' }] }]));
mon('LK-02', 'Uno Reverse', LK, 5, 1600, 1200, [
  T('battleDamage', [A.dmg({ per: 'eventAmount', value: 1 })], { by: undefined, card: undefined, ...OPT, condition: { damagedPlayer: 'self' } }),
], { p: [P.pend(), rep(P.x('Scale: phản sát thương hiệu ứng đầu tiên mỗi lượt', 360), 1.5), rep(P.x('phản sát thương chiến đấu 1 lần/lượt', 600), 0.8)],
  was: { atk: 2000, def: 1800 }, why: 'Hai vế phản sát thương (Scale + quái) cộng chỉ số cao (+37%); là nửa bộ "OTK bằng sát thương". Hạ chỉ số, giữ hiệu ứng.',
  md: [['| P[S8] | L5 2000/1800 | **Pendulum** (1 lần/lượt): lần đầu bạn nhận sát thương hiệu ứng', '| P[S8] | L5 1600/1200 | **Pendulum** (1 lần/lượt): lần đầu bạn nhận sát thương hiệu ứng']] },
  pend(8, [{ type: 'continuous', ...OPT, static: ['reflectFirstEffectDamage'] }]));
mon('LK-03', 'Plot twist', LK, 7, 2400, 2000, [
  { type: 'ignition', from: 'hand', condition: { lpAtMostHalfOpponent: true }, actions: [A.ss(SELF)] },
  T('summoned', [{ type: 'swapStats', target: every(oppMon()), duration: 'turn' }]),
], { p: [P.pend(), P.ssSelf(0.4), P.x('đổi ATK/DEF mọi quái đối thủ', 500)], was: { atk: 2600 },
  why: 'Quái 7 sao tự gọi miễn phí khi thua + đảo chỉ số cả sân đối thủ (+18%). ATK 2600 → 2400.',
  md: [['| P[S1] | L7 2600/2000 |', '| P[S1] | L7 2400/2000 |']] }, pend(1));
mon('LK-04', 'Hú hồn chim én', LK, 3, 1200, 600, [
  T('attackTargeted', [A.pos(SELF, 'def')]), { type: 'continuous', static: ['cannotBeDestroyedByBattleOncePerTurn'] },
], { p: [P.pend(), P.x('bị nhắm thì về thủ', 200), P.battleInd1()], was: { atk: 1200, def: 1000 },
  why: 'Hai lớp phòng thủ trên lá 3 sao (+24%). DEF 1000 → 600.', md: [['| P[S3] | L3 1200/1000 |', '| P[S3] | L3 1200/600 |']] }, pend(3));
mon('LK-05', 'Tới công chuyện', LK, 6, 2400, 1200, [
  T('pendulumSummoned', [A.stat(500, { target: every(myMon({ tag: 'lat-keo', faceUp: true })) })]),
], { p: [P.pend(), P.x('+500 cả hệ khi Pendulum Summon', 450)] }, pend(7));
mon('LK-06', 'Tôi biết nhưng không thể chứng minh', LK, 4, 1400, 1600, [], { p: [P.pend(), rep(P.x('Scale: xem + sắp lá trên cùng bộ đối thủ', 150), 1.5)] },
  pend(5, [{ type: 'ignition', ...OPT, actions: [{ type: 'lookTopDeck', side: OPP, count: 1, then: 'topOrBottom' }] }]));
mon('LK-07', 'Gậy ông đập lưng ông', LK, 5, 1800, 1600, [
  { type: 'quick', speed: 2, ...OPT, when: W('effectDamageIncoming', OPP), actions: [{ type: 'reflectDamage' }] },
], { p: [P.pend(), P.x('phản sát thương hiệu ứng 1 lần/lượt', 500)], was: { atk: 1800, def: 2100 },
  why: 'Lá thứ hai của bộ phản sát thương; chỉ số 5 sao cao (+18%). DEF 2100 → 1600.', md: [['| P[S4] | L5 1800/2100 |', '| P[S4] | L5 1800/1600 |']] }, pend(4));
mon('LK-08', 'Chọn sai nền văn minh', LK, 1, 300, 300, [T('pendulumSummoned', [A.pos()], { target: pick(oppMon()) })],
  { p: [P.pend(), P.pos()], note: '+21% chỉ vì lá 1 sao có ngân sách rất nhỏ; giá trị tuyệt đối thấp, giữ.' }, pend(6));
mon('LK-09', 'Tưởng thế nào', LK, 4, 1600, 1200, [T('destroyedByBattle', [A.search({ ...deckF(), kind: 'monster', tag: 'lat-keo', pendulum: true })])],
  { p: [rep(P.search(1), 0.6, 'phải chết trong chiến đấu')] });
mon('LK-10', 'Ăn hành', LK, 2, 800, 800, [
  { type: 'trigger', from: 'hand', when: W('battleDamage', undefined), condition: { damagedPlayer: 'self', eventAmountAtLeast: 1000 }, optional: true, actions: [A.ss(SELF)] },
], { p: [P.ssSelf(0.5)] }, { tuner: true });
st('LK-11', 'Đổi trắng thay đen', LK, 'trap', 'normal', [
  { type: 'activate', speed: 2, condition: { lpDiffAtLeast: 3000, lpLowerThanOpponent: true }, oncePerDuel: true,
    actions: [{ type: 'swapLP' }, { type: 'skipPhase', phase: 'battle', side: ME, turn: 'next' }, { type: 'grantStatic', static: ['noEffectDamage'], side: OPP, duration: 'untilNextTurnEnd' }] },
], { p: [P.x('hoán đổi LP khi thua ≥3000 (đổi chiều ≥6000 LP, khả năng 0.6)', 1530), P.x('mất Battle Phase lượt sau + đối thủ miễn sát thương hiệu ứng', -600)],
  was: { p: [P.x('hoán đổi LP khi thua ≥3000, đánh tiếp ngay (khả năng 0.6)', 1530)] },
  why: 'Ghép với đốt máu là thắng ngay trong lượt (đổi LP rồi đốt nốt). Thêm: chỉ 1 bản/bộ; lượt sau bạn không có Battle Phase và đối thủ không nhận sát thương hiệu ứng cho tới hết lượt đó. Vẫn vượt ngân sách (+69%) — chấp nhận vì là lá tuyệt chiêu 1 lần/trận, cần theo dõi bằng mô phỏng.',
  md: [['hoán đổi LP hai bên. Mỗi trận chỉ kích hoạt được 1 lá có tên này.', 'hoán đổi LP hai bên; sau đó lượt kế tiếp của bạn không có Battle Phase, và đối thủ không nhận sát thương hiệu ứng cho tới hết lượt đó. Mỗi trận chỉ kích hoạt được 1 lá có tên này. *(Chỉ được 1 bản trong bộ.)*']] },
  { limit: 1 });
st('LK-12', 'Gáy sớm', LK, 'trap', 'counter', [
  { type: 'activate', speed: 3, cost: [A.pay(800)], when: W('activated', OPP, { targets: { side: ME } }), actions: [A.negate(), { ...A.bounce({ select: 'chainLinkCard' }), condition: { chainLinkCardKind: 'monster' } }] },
], { p: [rep(P.negMon(), 0.7, 'chỉ hiệu ứng chọn mục tiêu'), rep(P.bounce(1), 0.5, 'chỉ khi là quái'), P.pay(800)],
  was: { name: 'Uno Reverse Card', p: [rep(P.negMon(), 0.7), P.bounce(1)] },
  why: 'Tên trùng "Uno Reverse" (Lật Kèo Vương gọi nguyên liệu theo tên) — đổi tên theo dedup #6. Vô hiệu + trả về tay miễn phí (+74%): thêm chi phí 800 LP, chỉ trả về tay nếu là quái.',
  md: [['| 12 | Uno Reverse Card | Bẫy Phản | — | Khi đối thủ kích hoạt hiệu ứng chọn mục tiêu lá bạn điều khiển: vô hiệu nó, rồi trả lá đó về tay đối thủ. | Lá Uno Reverse |',
    '| 12 | Gáy sớm | Bẫy Phản | — | Trả 800 LP. Khi đối thủ kích hoạt hiệu ứng chọn mục tiêu lá bạn điều khiển: vô hiệu nó; nếu đó là quái, trả nó về tay đối thủ. | "Gáy sớm" |']] });
st('LK-13', 'Lươn lẹo', LK, 'trap', 'normal', [
  { type: 'activate', speed: 2, when: W('attackDeclared', OPP), actions: [A.pos(every(mm({ side: 'any', position: 'atk', faceUp: true })), 'def')] },
], { p: [P.x('đổi thế mọi quái thế công (cả hai bên)', 500)], was: { name: 'Quay xe gấp', p: [P.x('đổi thế mọi quái thế công của đối thủ', 400), P.x('chặn luôn đòn đánh', 300)] },
  why: 'Lá 1 bản chặn cả lượt tấn công (+27%). Giờ đổi thế mọi quái thế công trên sân, cả của bạn. Đổi tên vì trùng cụm "Quay xe" với LK-01 (dedup #12); giữ hiệu ứng đã cân bằng thay vì hiệu ứng dedup gợi ý.',
  md: [['| 13 | Quay xe gấp | Bẫy Thường |', '| 13 | Lươn lẹo | Bẫy Thường |'], ['sang thế thủ. | "Quay xe gấp" |', 'sang thế thủ. | "Lươn lẹo" |'], ['Khi quái đối thủ tuyên bố tấn công: đổi mọi quái thế công của đối thủ sang thế thủ.', 'Khi quái đối thủ tuyên bố tấn công: đổi mọi quái thế công trên sân (cả hai bên) sang thế thủ.']] });
st('LK-14', 'Tưởng ngon', LK, 'trap', 'normal', [
  { type: 'activate', speed: 2, when: W('specialSummoned', OPP, { fromZone: 'extra' }), actions: [A.setStat(0, { target: EV, duration: 'untilNextTurnEnd' })] },
], { p: [P.x('ATK quái Extra Deck thành 0 tới hết lượt kế', 550)], was: { p: [P.x('ATK quái Extra Deck thành 0 tới hết lượt', 400)] },
  why: 'Yếu (−27%): đối thủ chỉ cần chờ hết lượt. Kéo dài tới hết lượt kế tiếp.',
  md: [['Khi đối thủ triệu hồi quái từ Extra Deck: ATK của nó thành 0 cho tới hết lượt.', 'Khi đối thủ triệu hồi quái từ Extra Deck: ATK của nó thành 0 cho tới hết lượt kế tiếp.']] });
st('LK-15', 'Plot armor', LK, 'spell', 'quickplay', [
  { type: 'activate', speed: 2, target: pick(myMon({ tag: 'lat-keo', faceUp: true })), actions: [{ type: 'grantStatic', static: ['cannotBeDestroyed'], duration: 'turn' }, A.stat(500)] },
], { p: [P.x('không bị phá 1 lượt', 350), P.atkTurn(500)], was: { p: [P.x('không bị phá 1 lượt', 350)] },
  why: 'Yếu (−22%). Thêm +500 ATK tới hết lượt.', md: [['1 quái Lật Kèo không thể bị phá cho tới hết lượt.', '1 quái Lật Kèo không thể bị phá và +500 ATK cho tới hết lượt.']] });
st('LK-16', 'Quay đầu là bờ', LK, 'spell', 'normal', [
  { type: 'activate', speed: 1, actions: [{ type: 'search', target: pick({ side: ME, zone: 'extra', faceUp: true, pendulum: true, tag: 'lat-keo' }, 1) },
    { type: 'search', target: pick({ side: ME, zone: 'extra', faceUp: true, pendulum: true, tag: 'lat-keo' }, 1, 0), condition: { lpLowerThanOpponent: true } }] },
], { p: [P.recover(1), rep(P.recover(1), 0.5, 'nếu đang thua')], was: { p: [P.recover(1)] },
  why: 'Yếu (−30%). Nếu LP bạn thấp hơn đối thủ: thêm tối đa 2 lá.',
  md: [['Thêm 1 quái Pendulum Lật Kèo ngửa từ Extra Deck lên tay.', 'Thêm 1 quái Pendulum Lật Kèo ngửa từ Extra Deck lên tay; nếu LP bạn thấp hơn đối thủ, thêm tối đa 2 lá.']] });
st('LK-17', 'Ván này tui gánh', LK, 'spell', 'continuous', [
  T('damageTaken', [{ type: 'addCounter', target: SELF, max: 5 }], { card: undefined, condition: { damagedPlayer: 'self' } }),
  { type: 'ignition', cost: [A.toGY(SELF)], actions: [A.dmg({ per: 'counters', value: 300 })] },
], { p: [P.x('đốt 300/counter, tối đa 5 (~4 counter)', 720)], was: { p: [P.x('đốt 300/counter, không giới hạn (gặp bộ đốt máu: 10+ counter)', 1500)] },
  why: 'Không giới hạn counter: gặp bộ đốt nhiều lần nhỏ thì thành 3000+ sát thương. Tối đa 5 counter.',
  md: [['Mỗi lần bạn nhận sát thương, đặt 1 counter lên lá này.', 'Mỗi lần bạn nhận sát thương, đặt 1 counter lên lá này (tối đa 5).']] });
st('LK-18', 'Sân khấu lật kèo', LK, 'spell', 'field', [
  { type: 'continuous', static: ['pendulumSummonedBattleIndestructibleThisTurn'] },
  { type: 'continuous', ...OPT, condition: { lpLowerThanOpponent: true }, static: ['extraPendulumSummon'] },
], { p: [P.x('quái vừa Pendulum Summon không chết do chiến đấu', 200), rep(P.x('Pendulum Summon thêm 1 lần/lượt', 700), 0.5, 'chỉ khi đang thua')],
  was: { p: [P.x('quái vừa Pendulum Summon không chết do chiến đấu', 200), P.x('Pendulum Summon thêm 1 lần/lượt', 700)] },
  why: 'Pendulum Summon 2 lần mỗi lượt vô điều kiện (+38%). Chỉ khi LP bạn thấp hơn đối thủ (đúng chất "lật kèo").',
  md: [['1 lần/lượt: bạn có thể Pendulum Summon thêm 1 lần.', '1 lần/lượt, nếu LP bạn thấp hơn đối thủ: bạn có thể Pendulum Summon thêm 1 lần.']] });
st('LK-19', 'Còn thở là còn gỡ', LK, 'spell', 'normal', [
  { type: 'activate', speed: 1, oncePerTurn: 'name', condition: { lpLowerThanOpponent: true }, actions: [A.draw(2)] },
], { p: [rep(P.draw(2), 0.7, 'chỉ khi đang thua')], why: 'Bốc 2 có điều kiện dễ, là đồng minh của bộ Phong Ấn. Thêm "mỗi lượt chỉ dùng 1 lá có tên này".',
  md: [['Chỉ dùng được khi LP bạn thấp hơn đối thủ. Bốc 2 lá.', 'Chỉ dùng được khi LP bạn thấp hơn đối thủ. Bốc 2 lá. Mỗi lượt chỉ kích hoạt được 1 lá có tên này.']] });
st('LK-20', 'Đừng tưởng bở', LK, 'trap', 'normal', [
  { type: 'activate', speed: 2, condition: { summonsThisTurnAtLeast: { side: 'opponent', kind: 'special', n: 2 } }, target: pick(oppMon({ summonedThisTurn: 'special' })),
    actions: [A.destroy(), { ...A.draw(1), condition: { targetFromExtra: true } }] },
], { p: [rep(P.destroy(1), 0.8), rep(P.draw(1), 0.5, 'nếu là quái Extra Deck')], was: { p: [rep(P.destroy(1), 0.6, 'cần 3 lần triệu hồi đặc biệt')] },
  why: 'Yếu (−40%). Ngưỡng 3 → 2 lần; nếu phá quái Extra Deck thì bốc 1.',
  md: [['Khi đối thủ triệu hồi đặc biệt từ 3 lần trở lên trong lượt: phá 1 quái được triệu hồi đặc biệt.', 'Khi đối thủ triệu hồi đặc biệt từ 2 lần trở lên trong lượt: phá 1 quái được triệu hồi đặc biệt; nếu đó là quái Extra Deck, bạn bốc 1 lá.']] });
ex('LK-E1', 'Cú lừa', LK, 'link', { linkRating: 2, linkArrows: ['bottomLeft', 'bottomRight'] }, 1500, 0,
  { link: { min: 2, max: 2, include: { pendulum: true } } },
  [T('linkSummoned', [{ type: 'placeInPendulumZone', target: pick(deckF({ pendulum: true, tag: 'lat-keo' })) }])], B.link(2), { p: [P.search(1)] });
ex('LK-E2', 'Quay xe 180°', LK, 'synchro', { level: 8 }, 2700, 2200,
  { tuner: { count: 1 }, nonTuner: { min: 1, filter: { pendulum: true } } },
  [{ type: 'ignition', ...OPT, target: pick(oppMon()), actions: [{ type: 'swapCurrentAtkWithTarget' }] }], B.synchro(8), { p: [rep(P.x('đổi ATK với quái đối thủ', 500), 1.5)] });
ex('LK-E3', 'Bị lừa rồi', LK, 'xyz', { rank: 5 }, 2600, 2000, { xyz: { level: 5, count: 2 } },
  [{ type: 'ignition', cost: [{ type: 'detachMaterial', count: 1 }], target: pick(oppMon()), actions: [A.pos(undefined, 'faceDownDef')] }], B.xyz(5),
  { p: [rep(P.x('úp 1 quái đối thủ', 400), 2, '2 nguyên liệu')], was: { atk: 2500 }, why: 'Hơi yếu (−16%). ATK 2500 → 2600.', md: [['| Xyz R5 | 2500/2000 |', '| Xyz R5 | 2600/2000 |']] });
ex('LK-E4', 'Lật Kèo Vương', LK, 'fusion', { level: 8 }, 2800, 2500,
  { fusion: [{ id: 'uno-reverse' }, { id: 'plot-twist' }], contact: { from: ['mmz', 'pendulumZone'], to: 'extraFaceUp' } },
  [{ type: 'continuous', ...OPT, static: ['reflectFirstDamageEachTurn'] }], B.fusion([5, 7], true, true),
  { p: [rep(P.x('chuyển lần sát thương đầu tiên mỗi lượt sang đối thủ', 900), 1.5)],
    was: { p: [P.x('MỌI sát thương chuyển sang đối thủ = gần như không thể thua bằng LP', 4500)], b: B.fusion([5, 7], true, false) },
    why: '"Mọi sát thương bạn nhận được chuyển sang đối thủ": không thể thua bằng LP, bộ đốt máu đối diện tự sát. Chỉ chuyển lần sát thương đầu tiên mỗi lượt. Ngoài ra hệ Lật Kèo không có phép Dung hợp nào gọi được lá này, nên đổi thành Dung hợp tiếp xúc: đưa 2 nguyên liệu trên sân/ô Pendulum về Extra Deck ngửa (Pendulum về Extra là tự nhiên).',
    md: [['| "Uno Reverse" + "Plot twist". Mọi sát thương bạn nhận được chuyển sang đối thủ. *(Rất mạnh, cần theo dõi kỹ khi chỉnh cân bằng.)* |',
      '| "Uno Reverse" + "Plot twist". Triệu hồi bằng cách đưa 2 nguyên liệu trên sân hoặc ô Pendulum của bạn về Extra Deck ngửa (không cần phép Dung hợp). 1 lần/lượt: lần đầu bạn nhận sát thương trong lượt, đối thủ nhận thay. |']] });
ex('LK-E5', 'Thánh lật kèo', LK, 'link', { linkRating: 3, linkArrows: ['left', 'top', 'right'] }, 2600, 0,
  { link: { min: 2, filter: { pendulum: true } } },
  [{ type: 'continuous', static: ['linkedZonesAllowPendulumFromExtra'] }], B.link(3),
  { p: [P.x('ô được chỉ tới nhận Pendulum Summon từ Extra', 400)], was: { atk: 2300 }, why: 'Yếu (−18%): hiệu ứng gần như là luật sẵn có của Link. ATK 2300 → 2600.',
    md: [['| Link-3 | 2300 ←↑→ |', '| Link-3 | 2600 ←↑→ |']] });

// ═════════════════════════ 3. CÀ KHỊA ═════════════════════════
sec('Cà Khịa');
const CK = ['ca-khia'];
mon('CK-01', 'Thì?', CK, 4, 1000, 2000, [
  { type: 'continuous', static: ['taunt'] },
  { type: 'continuous', modifiers: [{ stat: 'atk', amount: 2000, filter: { select: 'self' }, condition: { control: { filter: mm({ side: ME, tag: 'mat-cuoi', faceUp: true }), min: 1 } } }] },
], { p: [P.taunt(), rep(P.atkSelf(2000), 0.4, 'cần lá mat-cuoi')] });
mon('CK-02', 'Còn cái nịt', CK, 4, 1500, 1000, [T('battleDamageDealt', [{ type: 'discard', target: { select: 'random', filter: { side: OPP, zone: 'hand' }, count: 1 } }])],
  { p: [rep(P.discardOpp(1), 0.5)] });
mon('CK-03', 'Ối dồi ôi', CK, 3, 1200, 800, [T('summoned', [A.dmg(500)])], { p: [P.burn(500)] });
mon('CK-04', 'Gét gô', CK, 4, 1700, 600, [T('normalSummoned', [A.ss(pick(handF({ kind: 'monster', tag: 'ca-khia', level: 3 })))], { optional: true })], { p: [P.ssHand()] });
mon('CK-05', 'Báo thủ', CK, 2, 500, 500, [T('destroyed', [A.dmg(800)])], { p: [P.burn(800)] });
mon('CK-06', 'Ủa em?', CK, 4, 1400, 1400, [{ type: 'quick', speed: 2, ...OPT, when: W('activated', OPP), actions: [A.dmg(300)] }], { p: [rep(P.burn(300), 2)] });
mon('CK-07', 'Gà', CK, 1, 300, 300, [{ type: 'continuous', static: ['fusionSubstitute'], filter: { tag: 'ca-khia' } }], { p: [P.x('thay thế nguyên liệu Dung hợp', 300)] });
mon('CK-08', 'Hóng drama', CK, 4, 1200, 1600, [T('sentToGrave', [A.dmg(200)], { card: { side: OPP, kind: 'monster' } })],
  { p: [rep(P.burn(200), 3, '~3 quái đối thủ vào mộ')], was: { p: [rep(P.burn(200), 6, 'mọi lá đối thủ vào mộ, gồm Phép/Bẫy đã dùng')] },
    why: 'Tính cả Phép/Bẫy đã dùng → 4–6 lần mỗi lượt, thành máy đốt riêng. Chỉ tính quái của đối thủ.',
    md: [['Mỗi lần một lá của đối thủ vào mộ: gây 200 sát thương.', 'Mỗi lần một quái của đối thủ vào mộ: gây 200 sát thương.']] });
mon('CK-09', 'Thân chưa mà giỡn', CK, 5, 2000, 1300, [T('attackTargeted', [A.dmg(600)])], { p: [rep(P.burn(600), 0.7)] });
mon('CK-10', 'Bóc phốt', CK, 3, 1300, 700, [T('summoned', [{ type: 'revealHand', side: OPP }])], { p: [P.reveal()] });
st('CK-11', 'Cà khịa', CK, 'spell', 'fusion', [
  { type: 'activate', speed: 1, actions: [{ type: 'fusionSummon', filter: { tag: 'ca-khia' }, materialsFrom: ['hand', 'mmz'] }, A.dmg({ per: 'materialsUsed', value: 200, max: 600 })] },
], { p: [P.x('Dung hợp (giá trị nằm ở ngân sách quái Fusion)', 400), P.burn(400)], was: { p: [P.x('Dung hợp', 400), P.burn(600)] },
  why: 'Thưởng đốt 300/nguyên liệu không giới hạn (3 nguyên liệu = 900). 200/nguyên liệu, tối đa 600.', note: 'Lá trụ của hệ.',
  md: [['Sau đó gây 300 sát thương cho mỗi nguyên liệu đã dùng.', 'Sau đó gây 200 sát thương cho mỗi nguyên liệu đã dùng (tối đa 600).']] });
st('CK-12', 'Khẩu nghiệp', CK, 'spell', 'normal', [
  { type: 'activate', speed: 1, oncePerTurn: 'name', actions: [A.dmg(600), { ...A.dmg(600), condition: { control: { filter: myMon({ tag: 'ca-khia', monsterType: 'fusion' }), min: 1 } } }] },
], { p: [P.burn(600), rep(P.burn(600), 0.4, 'nếu có quái Fusion')], was: { p: [P.burn(800), rep(P.burn(800), 0.4, 'nếu có quái Fusion')] },
  why: '3 bản × 800–1600 = nửa LP đối thủ chỉ trong 1 lượt (+34%). 800/1600 → 600/1200 và mỗi lượt 1 lá có tên này.',
  md: [['Gây 800 sát thương. Gây 1600 nếu bạn điều khiển quái Dung hợp Cà Khịa.', 'Gây 600 sát thương. Gây 1200 nếu bạn điều khiển quái Dung hợp Cà Khịa. Mỗi lượt chỉ kích hoạt được 1 lá có tên này.']] });
st('CK-13', 'Ét ô ét', CK, 'trap', 'normal', [{ type: 'activate', speed: 2, when: W('attackDeclared', OPP), actions: [A.negAtk(), A.dmg(500)] }],
  { p: [P.negAttack(), P.burn(500)], was: { p: [P.negAttack(), P.x('đốt nửa ATK (~1100)', 660)] },
    why: 'Chặn đòn + đốt nửa ATK quái to (+75%). Đốt cố định 500.',
    md: [['vô hiệu đòn tấn công, rồi gây sát thương bằng một nửa ATK của quái đó.', 'vô hiệu đòn tấn công, rồi gây 500 sát thương.']] });
st('CK-14', 'Livestream flex', CK, 'spell', 'continuous', [T('specialSummoned', [A.dmg(300)], { by: OPP, card: undefined })], { p: [rep(P.burn(300), 4, '~4 lần trong 3 lượt')], was: { name: 'Livestream bóc phốt' },
  why: 'Trùng tên/meme với "Bóc phốt" (dedup #14). Chỉ đổi tên.',
  md: [['| 14 | Livestream bóc phốt | Phép Duy trì | — | Mỗi lần đối thủ triệu hồi đặc biệt: gây 300 sát thương. | — |', '| 14 | Livestream flex | Phép Duy trì | — | Mỗi lần đối thủ triệu hồi đặc biệt: gây 300 sát thương. | "Flex" khi livestream |']] });
st('CK-15', 'Đỉnh nóc kịch trần bay phấp phới', CK, 'spell', 'quickplay', [
  { type: 'activate', speed: 2, target: pick(mm({ side: ME, faceUp: true })), actions: [A.stat(1000), { type: 'grantStatic', static: ['piercing'], duration: 'turn', condition: { targetTag: 'ca-khia' } }] },
], { p: [P.atkTurn(1000), rep(P.pierce(), 0.7)] });
st('CK-16', 'Làm gì khó coi vậy trời', CK, 'trap', 'normal', [{ type: 'activate', speed: 2, when: W('specialSummoned', OPP, { nthThisTurn: 2 }), actions: [A.dmg(1000)] }],
  { p: [rep(P.burn(1000), 0.8)], was: { p: [rep(P.burn(1500), 0.8)] }, why: '1500 cho 1 bẫy gần như chắc kích hoạt (+31%). 1500 → 1000.',
    md: [['Khi đối thủ triệu hồi đặc biệt lần thứ 2 trong lượt: gây 1500 sát thương.', 'Khi đối thủ triệu hồi đặc biệt lần thứ 2 trong lượt: gây 1000 sát thương.']] });
st('CK-17', 'Group anti-fan', CK, 'spell', 'field', [
  { type: 'continuous', modifiers: [{ stat: 'atk', amount: 200, filter: myMon({ tag: 'ca-khia', faceUp: true }) }] },
  { type: 'trigger', when: W('endPhase', ME), actions: [A.dmg(200)] },
], { p: [P.atkTeam(200), rep(P.burn(200), 3)], note: 'Hơi yếu, cố ý: đốt chậm, không cần thêm.' });
st('CK-18', 'Mãi đỉnh', CK, 'spell', 'normal', [
  { type: 'activate', speed: 1, cost: [A.discard(pick(handF()))], actions: [A.search({ ...deckF(), kind: 'monster', tag: 'ca-khia' }), A.search({ ...deckF(), id: 'ca-khia' }), { type: 'grantStatic', static: ['cannotAttack'], side: ME, duration: 'turn' }] },
], { p: [P.search(2), P.discardSelf(1), P.x('không tấn công lượt này', -150)], was: { p: [P.search(2), P.x('không tấn công lượt này', -150)] },
  why: 'Tìm 2 lá từ 1 lá (+50%). Thêm chi phí bỏ 1 lá.', md: [['Thêm 1 quái Cà Khịa và 1 "Cà khịa" từ bộ lên tay.', 'Bỏ 1 lá: thêm 1 quái Cà Khịa và 1 "Cà khịa" từ bộ lên tay.']] });
st('CK-19', 'Cà khịa đến cùng', CK, 'trap', 'continuous', [T('lpGained', [A.dmg({ per: 'eventAmount', value: 1 })], { by: OPP, card: undefined })],
  { p: [P.x('đốt bằng lượng đối thủ hồi (ít lá hồi máu)', 200)], note: 'Lá tech chống hồi máu; yếu khi đối thủ không hồi máu.' });
st('CK-20', 'Nói ít hiểu nhiều', CK, 'spell', 'quickplay', [{ type: 'activate', speed: 2, actions: [{ type: 'grantStatic', static: ['effectDamageBonus'], value: 200, uses: 3, side: ME, duration: 'turn' }] }],
  { p: [P.burn(600)], was: { p: [P.x('+300 cho mọi lần đốt trong lượt (~4 lần)', 720)] },
    why: 'Nhân đôi tác dụng của mọi lá đốt (+60%). +300 không giới hạn → +200 cho tối đa 3 lần.',
    md: [['Lượt này hiệu ứng gây sát thương của bạn +300.', 'Lượt này 3 lần gây sát thương hiệu ứng tiếp theo của bạn, mỗi lần +200.']] });
ex('CK-E1', 'Thì? Max cấp', CK, 'fusion', { level: 7 }, 2500, 2000, { fusion: [{ id: 'thi' }, { tag: 'ca-khia' }] },
  [{ type: 'continuous', static: ['taunt'] }, T('battleDamageDealt', [A.dmg(1000)])], B.fusion([4, 4], true), { p: [P.taunt(), rep(P.burn(1000), 1.5)] });
ex('CK-E2', 'Còn cái nịt Tối Thượng', CK, 'fusion', { level: 8 }, 3000, 2000, { fusion: [{ tag: 'ca-khia' }, { tag: 'ca-khia' }, { tag: 'ca-khia' }] },
  [T('fusionSummoned', [{ type: 'discard', target: { select: 'random', filter: { side: OPP, zone: 'hand' }, count: 2 } }]),
    T('battleDamageDealt', [{ type: 'discard', target: { select: 'random', filter: { side: OPP, zone: 'hand' }, count: 1 } }])], B.fusion([4, 4, 4]),
  { p: [P.x('đối thủ bỏ 2 lá ngẫu nhiên', 1000), rep(P.discardOpp(1), 1.5, 'mỗi lần đánh trúng')], was: { atk: 2800, p: [P.x('đối thủ bỏ 2 lá (tự chọn)', 900)] },
    why: 'Yếu (−31%) so với chi phí 3 nguyên liệu. ATK 2800 → 3000; bỏ bài thành ngẫu nhiên; thêm: gây sát thương chiến đấu thì đối thủ bỏ thêm 1 lá.',
    md: [['| Fusion L8 | 2800/2000 | 3 quái Cà Khịa. Khi được Dung hợp: đối thủ bỏ 2 lá trên tay. |', '| Fusion L8 | 3000/2000 | 3 quái Cà Khịa. Khi được Dung hợp: đối thủ bỏ ngẫu nhiên 2 lá trên tay. Khi gây sát thương chiến đấu: đối thủ bỏ ngẫu nhiên 1 lá. |']] });
ex('CK-E3', 'Báo thủ vô đối', CK, 'fusion', { level: 6 }, 2300, 1500, { fusion: [{ id: 'bao-thu' }, { attribute: 'lua' }] },
  [T('destroyed', [A.dmg(1500)])], B.fusion([2, 4], true), { p: [P.burn(1500)] });
ex('CK-E4', 'Trùm khẩu nghiệp', CK, 'fusion', { level: 9 }, 3000, 2500, { fusion: [{ id: 'hong-drama' }, { tag: 'ca-khia' }, { tag: 'ca-khia' }] },
  [T('activated', [A.dmg(300)], { by: OPP, card: undefined })], B.fusion([4, 4, 4], true),
  { p: [rep(P.burn(300), 6, '~6 lần kích hoạt trong 2 lượt')], was: { p: [rep(P.burn(500), 6, '~6 lần kích hoạt trong 2 lượt')] },
    why: '500 mỗi lần đối thủ kích hoạt = đối thủ gần như không được chơi bài (3 lá = 1500). 500 → 300; điểm thấp hơn ngân sách là cố ý vì đốt máu được tính chạy nhanh hơn chỉ số.',
    md: [['Mỗi lần đối thủ kích hoạt một lá: gây 500 sát thương.', 'Mỗi lần đối thủ kích hoạt một lá: gây 300 sát thương.']] });
ex('CK-E5', 'Anti-fan cứng', CK, 'fusion', { level: 5 }, 2400, 1600, { fusion: [{ tag: 'ca-khia' }, {}] },
  [T('fusionSummoned', [A.dmg(800)])], B.fusion([4, GENERIC_LV]), { p: [P.burn(800)], was: { atk: 2000, def: 1000, p: [P.burn(600)] },
    why: 'Rất yếu (−39%): Dung hợp tốn 3 lá mà ra quái 2000/1000. 2000/1000 → 2400/1600, đốt 600 → 800.',
    md: [['| Fusion L5 | 2000/1000 | 1 quái Cà Khịa + 1 quái bất kỳ. Khi được Dung hợp: gây 600 sát thương. |', '| Fusion L5 | 2400/1600 | 1 quái Cà Khịa + 1 quái bất kỳ. Khi được Dung hợp: gây 800 sát thương. |']] });

// ═════════════════════════ 4. TOANG ═════════════════════════
sec('Toang');
const TG = ['toang'];
mon('TG-01', 'Toang rồi', TG, 2, 800, 400, [T('sentToGrave', [A.draw(1)], { oncePerTurn: 'name' })], { p: [P.draw(1)],
  why: 'Bốc mỗi lần vào mộ, kể cả khi bị gửi từ bộ (Thôi xong, Thứ Hai, Cuối tháng…): lặp được nhiều lần/lượt. Thêm 1 lần/lượt.',
  md: [['| Tuner | L2 800/400 | Khi lá này vào mộ: bốc 1 lá. |', '| Tuner | L2 800/400 | Khi lá này vào mộ: bốc 1 lá (1 lần/lượt). |']] }, { tuner: true });
mon('TG-02', 'Tôi ổn :)', ['toang', 'mat-cuoi'], 4, 1600, 1000, [T('destroyed', [A.ss(pick(gyF({ kind: 'monster', tag: 'toang', levelMax: 4, notSameName: true })))])],
  { p: [rep(P.ssGY(1), 0.8), P.x('tag mat-cuoi', 100)] });
mon('TG-03', 'Chằm Zn', TG, 3, 1000, 1200, [{ type: 'ignition', from: 'gy', ...OPT, cost: [A.banish(SELF)], actions: [A.ss(pick(gyF({ kind: 'monster', tag: 'toang', levelMax: 4 })))] }],
  { p: [P.ssGY(1)] }, { tuner: true });
mon('TG-04', 'Deadline', TG, 5, 2100, 1000, [{ type: 'ignition', from: 'hand', condition: { gyCount: { filter: gyF({ kind: 'monster', tag: 'toang' }), min: 3 } }, actions: [A.ss(SELF)] }],
  { p: [P.ssSelf(0.6)] });
mon('TG-05', 'Thứ Hai', TG, 4, 1400, 1600, [T('standby', [A.mill(1), { ...A.stat(500, { target: SELF, duration: 'permanent' }), condition: { milledTag: 'toang' } }], { by: ME, card: undefined })],
  { p: [rep(P.mill(1), 2), P.x('+500 nếu ra lá Toang', 175)] });
mon('TG-06', 'Cuối tháng hết tiền', TG, 1, 0, 0, [T('summoned', [A.mill(3)])], { p: [P.mill(3)], was: { p: [P.mill(2)] },
  why: 'Rất yếu (−57%). Gửi 2 → 3 lá.', note: 'Giá trị thật là Tuner 1 sao cho phép tính sao Synchro; điểm thấp chấp nhận.',
  md: [['Khi được triệu hồi: gửi 2 lá trên cùng của bộ bài xuống mộ.', 'Khi được triệu hồi: gửi 3 lá trên cùng của bộ bài xuống mộ.']] }, { tuner: true });
mon('TG-07', 'Chết chùm', TG, 4, 1500, 1500, [T('destroyedByBattle', [A.destroy({ select: 'battleOpponent' })])], { p: [rep(P.destroy(1), 0.6)],
  was: { name: 'Gòi xong' }, why: '"Gòi xong" là cách nói trại của "Rồi xong", trùng cụm meme với "Thôi xong" (dedup #7). Chỉ đổi tên.',
  md: [['| 7 | Gòi xong | Q | L4 1500/1500 | Khi bị phá bởi chiến đấu: phá quái vừa phá lá này. | "Gòi xong" |', '| 7 | Chết chùm | Q | L4 1500/1500 | Khi bị phá bởi chiến đấu: phá quái vừa phá lá này. | "Chết chùm" |']] });
mon('TG-08', 'Cứu', TG, 2, 600, 1000, [{ type: 'quick', speed: 2, from: 'hand', cost: [A.toGY(SELF)], target: pick(myMon({ tag: 'toang', faceUp: true })), actions: [{ type: 'grantStatic', static: ['cannotBeDestroyed'], duration: 'turn' }] }],
  { p: [P.x('bảo vệ 1 quái 1 lượt', 350), P.x('tự vào mộ (nhiên liệu)', 100)], note: '+19%: lá 2 sao ngân sách nhỏ; hand trap phòng thủ, giữ.' });
mon('TG-09', 'Vô tri', TG, 4, 2000, 600, [], { p: [], was: { atk: 1900, def: 0 }, why: 'Quái thường yếu (−24%). 1900/0 → 2000/600.', md: [['| QT | L4 1900/0 |', '| QT | L4 2000/600 |']] });
mon('TG-10', 'Ra đê mà ở', TG, 3, 1300, 800, [T('specialSummoned', [A.bounce()], { condition: { summonedFrom: 'gy' }, target: pick({ side: OPP, zone: 'stz' }) })], { p: [rep(P.bounce(1), 0.7)] });
mon('TG-11', 'Cột sống của team', TG, 8, 2800, 2600, [{ type: 'ignition', ...OPT, actions: [A.ss(pick(gyF({ kind: 'monster', tag: 'toang' })))] }],
  { b: B.ritual(8), p: [rep(P.ssGY(1), 2)], note: 'Quái Nghi lễ.' }, { monsterType: 'ritual', ritualSpell: 'le-cung-deadline' });
mon('TG-12', 'Hồi sinh sau deadline', TG, 6, 2400, 2000, [T('ritualSummoned', [{ type: 'search', target: pick(gyF({ kind: 'monster', tag: 'toang' })) }])],
  { b: B.ritual(6), p: [P.recover(1)] }, { monsterType: 'ritual', ritualSpell: 'le-cung-deadline' });
st('TG-13', 'Lễ cúng deadline', TG, 'spell', 'ritual', [{ type: 'activate', speed: 1, actions: [{ type: 'ritualSummon', filter: { tag: 'toang', monsterType: 'ritual' }, tributesFrom: ['hand', 'mmz', { zone: 'gy', tag: 'toang', banish: true }] }] }],
  { p: [P.x('Nghi lễ', 400), P.x('tế bằng quái Toang trong mộ', 300)], note: 'Lá trụ của hệ.' });
st('TG-14', 'Thôi xong', TG, 'spell', 'normal', [{ type: 'activate', speed: 1, actions: [A.mill(3), { ...A.draw(1), condition: { milledTag: 'toang' } }] }],
  { p: [P.mill(3), rep(P.draw(1), 0.6, 'nếu có lá Toang bị gửi')], was: { p: [P.mill(3), P.draw(1)] },
    why: 'Gửi 3 + bốc 1 vô điều kiện (+70%), bộ nào cũng chơi được để đào bài (kể cả bộ Phong Ấn). Chỉ bốc nếu trong 3 lá có lá Toang.', note: 'Vẫn +38% vì giá "nhiên liệu mộ" chỉ đúng cho Toang; với hệ khác lá này yếu.',
    md: [['Gửi 3 lá trên cùng của bộ bài xuống mộ, rồi bốc 1 lá.', 'Gửi 3 lá trên cùng của bộ bài xuống mộ. Nếu trong đó có lá Toang, bốc 1 lá.']] });
st('TG-15', 'Quá là mệt mỏi', TG, 'spell', 'continuous', [T('destroyed', [A.heal(800)], { card: { side: ME, kind: 'monster', tag: 'toang' } })],
  { p: [rep(P.heal(800), 3)], was: { name: 'Cười trong đau khổ', p: [rep(P.heal(500), 3)] }, why: 'Rất yếu (−42%). Hồi 500 → 800. Đổi tên vì trùng ý cười gượng với "Tôi ổn :)" và meme gốc là ảnh người thật (dedup #16).',
    md: [['| 15 | Cười trong đau khổ | Phép Duy trì | — | Mỗi lần quái Toang bị phá: hồi 800 LP. | Kiểu meme "ông cụ cười gượng" |', '| 15 | Quá là mệt mỏi | Phép Duy trì | — | Mỗi lần quái Toang bị phá: hồi 800 LP. | "Quá là mệt mỏi" |']] });
st('TG-16', 'Lương về', TG, 'spell', 'quickplay', [{ type: 'activate', speed: 2, actions: [{ type: 'search', target: pick(gyF({ kind: 'monster', tag: 'toang' })) }] }],
  { p: [P.recover(1)], note: 'Hơi yếu (−22%) nhưng là Phép Nhanh; giữ.' });
st('TG-17', 'Phòng trọ 8 mét vuông', TG, 'spell', 'field', [
  { type: 'continuous', modifiers: [{ stat: 'atk', amount: 300, filter: myMon({ tag: 'toang', faceUp: true }) }], static: ['oppCannotBanishMyGY'] },
], { p: [P.atkTeam(300), P.x('chống loại bỏ mộ', 300)], was: { name: 'Phòng trọ cuối tháng', p: [P.atkTeam(200), P.x('chống loại bỏ mộ', 300)] },
  why: 'Yếu (−29%): +200 → +300. Đổi tên vì trùng cụm "cuối tháng" với lá TG-06 (dedup #15).',
  md: [['| 17 | Phòng trọ cuối tháng | Phép Sân | — | Quái Toang +200 ATK.', '| 17 | Phòng trọ 8 mét vuông | Phép Sân | — | Quái Toang +300 ATK.']] });
st('TG-18', 'Hồi sinh', TG, 'trap', 'normal', [{ type: 'activate', speed: 2, actions: [A.ss(pick(gyF({ kind: 'monster' })))] }], { p: [P.ssGY(1)] });
st('TG-19', 'Mất ngủ', TG, 'trap', 'continuous', [T('sentToGrave', [A.mill(2, OPP)], { ...OPT, card: { side: ME, kind: 'monster', tag: 'toang' } })],
  { p: [rep(P.millOpp(2), 3)], was: { p: [rep(P.millOpp(1), 3)] }, why: 'Rất yếu (−54%). Đối thủ gửi 1 → 2 lá.',
    md: [['đối thủ gửi lá trên cùng của bộ bài của họ xuống mộ.', 'đối thủ gửi 2 lá trên cùng của bộ bài của họ xuống mộ.']] });
st('TG-20', 'Nghỉ việc', TG, 'spell', 'normal', [{ type: 'activate', speed: 1, oncePerTurn: 'name', cost: [A.toGY(pick(myMon({ tag: 'toang' })))], actions: [A.draw(2)] }],
  { p: [P.draw(2), P.x('mất 1 quái trên sân (thường hồi lại được)', -300)], why: 'Cộng "Toang rồi" (vào mộ thì bốc) thành bốc 3 từ 1 lá, lặp được. Mỗi lượt 1 lá có tên này.',
    md: [['Gửi 1 quái Toang trên sân xuống mộ, rồi bốc 2 lá.', 'Gửi 1 quái Toang trên sân xuống mộ, rồi bốc 2 lá. Mỗi lượt chỉ kích hoạt được 1 lá có tên này.']] });
ex('TG-E1', 'Toang Toàn Tập', TG, 'synchro', { level: 8 }, 2800, 2200, { tuner: { count: 1 }, nonTuner: { min: 1 } },
  [T('synchroSummoned', [A.ss(pick(gyF({ kind: 'monster', tag: 'toang' })))])], B.synchro(8), { p: [P.ssGY(1)] });
ex('TG-E2', 'Chằm Zn Cuối Tuần', TG, 'synchro', { level: 6 }, 2000, 1800, { tuner: { count: 1, filter: { tag: 'toang' } }, nonTuner: { min: 1 } },
  [{ type: 'quick', speed: 2, ...OPT, when: W('activateMonsterEffect', OPP), cost: [A.banish(pick(gyF({ kind: 'monster', tag: 'toang' })))], actions: [A.negate()] }], B.synchro(6),
  { p: [rep(P.x('vô hiệu hiệu ứng quái, trả bằng mộ', 450), 1.5)], was: { atk: 2300, def: 2000, p: [rep(P.x('vô hiệu 1 hiệu ứng bất kỳ, trả bằng mộ', 600), 1.5)] },
    why: 'Vô hiệu MỌI hiệu ứng mỗi lượt, chi phí là tài nguyên Toang có thừa (+30%). Chỉ vô hiệu hiệu ứng quái; 2300/2000 → 2000/1800.',
    md: [['| Synchro L6 | 2300/2000 | 1 Tuner Toang + 1+ quái không phải Tuner. Nhanh (1 lần/lượt): loại bỏ 1 quái Toang trong mộ để vô hiệu 1 hiệu ứng. |', '| Synchro L6 | 2000/1800 | 1 Tuner Toang + 1+ quái không phải Tuner. Nhanh (1 lần/lượt): loại bỏ 1 quái Toang trong mộ để vô hiệu 1 hiệu ứng của quái. |']] });
ex('TG-E3', 'Ổn mà :)', ['toang', 'mat-cuoi'], 'synchro', { level: 4 }, 1500, 1000, { tuner: { count: 1 }, nonTuner: { count: 1 } },
  [T('destroyed', [A.draw(1)])], B.synchro(4), { p: [P.draw(1)], was: { atk: 1800, def: 1500 },
    why: 'Synchro 4 sao (nguyên liệu 1+3 sao) mà chỉ số ngang quái 4 sao thường, lại bốc khi chết (+33%). 1800/1500 → 1500/1000.',
    md: [['| Synchro L4 | 1800/1500 |', '| Synchro L4 | 1500/1000 |']] });
ex('TG-E4', 'Đi làm như đi đày', TG, 'synchro', { level: 5 }, 1900, 1400, { tuner: { count: 1 }, nonTuner: { min: 1 } },
  [T('destroyed', [A.ss(pick(gyF({ kind: 'monster', tuner: true })))])], B.synchro(5), { p: [P.ssGY(1)], was: { atk: 2100, def: 1600 },
    why: 'Bị phá thì gọi lại Tuner = làm Synchro tiếp ngay (+23%). 2100/1600 → 1900/1400.', md: [['| Synchro L5 | 2100/1600 |', '| Synchro L5 | 1900/1400 |']] });
ex('TG-E5', 'Deadline Vô Tận', TG, 'synchro', { level: 10 }, 3300, 3000, { tuner: { count: 1 }, nonTuner: { min: 2, filter: { tag: 'toang' } } },
  [{ type: 'continuous', modifiers: [{ stat: 'atk', amount: { per: 'monstersInMyGY', value: 100, max: 1500 }, filter: { select: 'self' } }] }], B.synchro(10, 3),
  { p: [P.x('+100/quái trong mộ, tối đa +1500 (~8 quái)', 560)], why: 'Tăng ATK không giới hạn: cuối trận Toang có 15–20 quái trong mộ → 5000+ ATK. Tối đa +1500.',
    md: [['Nhận +100 ATK cho mỗi quái trong mộ của bạn.', 'Nhận +100 ATK cho mỗi quái trong mộ của bạn (tối đa +1500).']] });

// ═════════════════════════ 5. HỘI ANH EM ═════════════════════════
sec('Hội Anh Em');
const AE = ['hoi-ae'];
mon('AE-01', 'Anh em ơi', AE, 4, 1500, 1200, [T('normalSummoned', [A.ss(pick(handF({ kind: 'monster', tag: 'hoi-ae', level: 4 })))], { optional: true })], { p: [P.ssHand()] });
mon('AE-02', 'Gọi hội', AE, 3, 1000, 1000, [T('normalSummoned', [A.token(2)])], { p: [P.token(2)],
  why: '"Khi được triệu hồi" (mọi kiểu) cho phép hồi sinh/gọi lại để ra thêm token liên tục. Chỉ khi triệu hồi thường.',
  md: [['| L3 1000/1000 | Khi được triệu hồi: tạo 2 token', '| L3 1000/1000 | Khi được triệu hồi thường: tạo 2 token']] });
mon('AE-03', 'Ae mình cứ thế thôi hẹ hẹ', AE, 4, 1700, 1300, [{ type: 'ignition', from: 'hand', condition: { control: { filter: myMon({ tag: 'hoi-ae', faceUp: true }), min: 1 } }, actions: [A.ss(SELF)] }], { p: [P.ssSelf(0.8)] });
mon('AE-04', 'Đại đại đi', AE, 4, 1600, 800, [T('usedAsMaterial', [A.stat(500, { target: { select: 'summonedWithMaterial' }, duration: 'permanent' })], { materialFor: 'xyz' })], { p: [P.atkSelf(500)] });
mon('AE-05', 'Tẻn tẻn', AE, 3, 900, 1500, [T('summoned', [A.search({ ...deckF(), kind: 'monster', tag: 'hoi-ae', level: 3 })])], { p: [P.search(1)] });
mon('AE-06', 'Hội chị em bạn dì', AE, 4, 1400, 1600, [{ type: 'continuous', modifiers: [{ stat: 'atk', amount: 200, filter: myMon({ tag: 'hoi-ae', notSelf: true, faceUp: true }) }] }], { p: [rep(P.atkTeam(200), 2)] });
mon('AE-07', 'Chill guy', AE, 4, 1200, 2000, [{ type: 'continuous', static: ['cannotBeDestroyedByBattleOncePerTurn'] }], { p: [P.battleInd1()] });
mon('AE-08', 'City boy', AE, 3, 1400, 600, [T('specialSummoned', [A.draw(1), A.discard(pick(handF()))])], { p: [P.x('bốc 1 bỏ 1', 150)] });
mon('AE-09', 'Quẩy lên', AE, 4, 1800, 600, [T('summoned', [A.stat(300, { target: every(myMon({ tag: 'hoi-ae', faceUp: true })) })])], { p: [rep(P.atkTurn(300), 2)],
  was: { atk: 1800, def: 0 }, why: 'Yếu (−21%). DEF 0 → 600.', md: [['| L4 1800/0 | Khi được triệu hồi: quái Hội AE +300 ATK', '| L4 1800/600 | Khi được triệu hồi: quái Hội AE +300 ATK']] });
mon('AE-10', 'Thằng bạn thân', AE, 3, 1200, 1200, [T('usedAsMaterial', [A.token(1)], { materialFor: 'xyz' })], { p: [P.token(1)] });
st('AE-11', 'Tập hợp anh em', AE, 'spell', 'normal', [{ type: 'activate', speed: 1, actions: [A.ss(pick(handF({ kind: 'monster', tag: 'hoi-ae', sameLevel: true }), 2, 1)), { type: 'grantStatic', static: ['extraDeckOnlyXyz'], side: ME, duration: 'turn' }] }],
  { p: [P.x('gọi 2 quái từ tay', 700), P.x('lượt này Extra Deck chỉ ra Xyz', -100)], was: { p: [P.x('gọi 2 quái từ tay', 700)] },
    why: '+2 thân quái từ 1 lá (+40%), và gỡ đường ra Link của hệ khác. Lượt này chỉ được triệu hồi đặc biệt từ Extra Deck quái Xyz.', note: 'Vẫn +20%: lá trụ của hệ.',
    md: [['Triệu hồi đặc biệt tối đa 2 quái Hội AE cùng số sao từ tay.', 'Triệu hồi đặc biệt tối đa 2 quái Hội AE cùng số sao từ tay. Lượt này bạn chỉ được triệu hồi đặc biệt từ Extra Deck quái Xyz.']] });
st('AE-12', 'Kèo nhậu', AE, 'spell', 'normal', [{ type: 'activate', speed: 1, actions: [A.search({ ...deckF(), kind: 'monster', tag: 'hoi-ae' })] }], { p: [P.search(1)] });
st('AE-13', 'Quán nhậu vỉa hè', AE, 'spell', 'field', [{ type: 'continuous', modifiers: [{ stat: 'atk', amount: { per: 'monstersOnMyField', value: 100 }, filter: myMon({ tag: 'hoi-ae', faceUp: true }) }] }],
  { p: [P.x('+100/quái cho cả hệ (~3 quái, 2 quái hưởng)', 480)], note: 'Hơi yếu (−26%) nhưng tăng mạnh khi đông quái; giữ.' });
st('AE-14', 'Anh em chí cốt', AE, 'spell', 'quickplay', [{ type: 'activate', speed: 2, target: pick(myMon({ tag: 'hoi-ae', monsterType: 'xyz' })), actions: [{ type: 'attach', from: pick(gyF({ kind: 'monster', tag: 'hoi-ae' })) }] }],
  { p: [P.x('thêm 1 nguyên liệu Xyz = 1 lần dùng hiệu ứng', 450)] });
st('AE-15', 'Đánh hội đồng', AE, 'trap', 'normal', [{ type: 'activate', speed: 2, when: W('attackDeclared', OPP), condition: { control: { filter: mm({ side: ME }), min: 3 } }, actions: [A.negAtk(), A.destroy({ select: 'attacker' })] }],
  { p: [rep(P.x('chặn + phá quái tấn công', 850), 0.7, 'cần 3 quái')] });
st('AE-16', 'Ae đâu hết rồi', AE, 'trap', 'normal', [{ type: 'activate', speed: 2, when: W('destroyed', 'any', { side: ME, tag: 'hoi-ae' }), actions: [A.token(2)] }], { p: [rep(P.token(2), 0.8)] });
st('AE-17', 'Group Zalo 100 người', AE, 'spell', 'continuous', [T('xyzSummoned', [A.draw(1)], { ...OPT, by: ME, card: undefined })],
  { p: [rep(P.draw(1), 2)], note: '+23%: chấp nhận vì hệ cần nhiên liệu; theo dõi trong mô phỏng.' });
st('AE-18', 'Đi đâu cũng có nhau', AE, 'spell', 'normal', [{ type: 'activate', speed: 1, actions: [A.ss(pick(gyF({ kind: 'monster', tag: 'hoi-ae' }))), { type: 'grantStatic', static: ['cannotAttack'], target: { select: 'summonedByThis' }, duration: 'turn' }] }],
  { p: [P.ssGY(1), P.x('không tấn công lượt này', -50)] });
st('AE-19', 'Tới luôn bác tài', AE, 'spell', 'quickplay', [{ type: 'activate', speed: 2, target: pick(myMon({ tag: 'hoi-ae', monsterType: 'xyz', faceUp: true })), actions: [{ type: 'extraAttack', count: 1, duration: 'turn' }] }],
  { p: [P.x('thêm 1 đòn tấn công', 500)] });
st('AE-20', 'Anh em bốn bể', AE, 'trap', 'continuous', [{ type: 'continuous', static: ['tokensCannotBeDestroyedByBattle'] }], { p: [P.x('token không chết do chiến đấu', 400)], note: 'Lá tech; yếu chấp nhận.' });
ex('AE-E1', 'Đông như kiến', AE, 'xyz', { rank: 4 }, 2200, 1800, { xyz: { level: 4, count: 2 } }, [
  { type: 'continuous', modifiers: [{ stat: 'atk', amount: { per: 'materialsAttached', value: 300 }, filter: { select: 'self' } }] },
  { type: 'ignition', ...OPT, cost: [{ type: 'detachMaterial', count: 1 }], target: pick({ side: OPP, zone: ['mmz', 'stz', 'field'] }), actions: [A.destroy()] },
], B.xyz(4), { p: [P.x('+300/nguyên liệu (~2)', 420), rep(P.destroy(1), 1.5)], was: { p: [P.x('+300/nguyên liệu (~2)', 420), rep(P.destroy(1), 2, '2 lần trong 1 lượt')] },
  why: 'Không có giới hạn lượt: tháo 2 nguyên liệu phá 2 lá ngay lượt ra sân. Thêm 1 lần/lượt.',
  md: [['+300 ATK cho mỗi nguyên liệu. Tháo 1 nguyên liệu: phá 1 lá.', '+300 ATK cho mỗi nguyên liệu. 1 lần/lượt, tháo 1 nguyên liệu: phá 1 lá.']] });
ex('AE-E2', 'Hội Anh Em Cột Chèo', AE, 'xyz', { rank: 3 }, 1800, 1500, { xyz: { level: 3, count: 2 } }, [
  { type: 'ignition', ...OPT, cost: [{ type: 'detachMaterial', count: 1 }], actions: [A.token(2)] },
], B.xyz(3), { p: [rep(P.token(2), 1.5)], was: { p: [rep(P.token(2), 2, '2 lần trong 1 lượt')] },
  why: 'Không giới hạn lượt: 1 lá ra 4 token ngay, đủ nguyên liệu cho 2 Xyz nữa. Thêm 1 lần/lượt.',
  md: [['2 quái 3 sao. Tháo 1 nguyên liệu: tạo 2 token "Thằng bạn".', '2 quái 3 sao. 1 lần/lượt, tháo 1 nguyên liệu: tạo 2 token "Thằng bạn".']] });
ex('AE-E3', 'Đại ca khu phố', AE, 'xyz', { rank: 4 }, 3000, 2000, { xyz: { level: 4, count: 3 } }, [
  { type: 'ignition', cost: [{ type: 'detachMaterial', count: 1 }], actions: [{ type: 'grantStatic', static: ['cannotBeTargetedByOpponent', 'cannotBeDestroyedByEffect'], target: every(myMon({ tag: 'hoi-ae' })), duration: 'turn' }] },
], B.xyz(4, 3), { p: [rep(P.x('cả hệ né mục tiêu + không bị phá bởi hiệu ứng 1 lượt', 500), 2)], was: { atk: 2800, p: [rep(P.x('cả hệ né mục tiêu 1 lượt', 300), 2)] },
  why: 'Yếu (−31%) so với chi phí 3 nguyên liệu. ATK 2800 → 3000; thêm "không bị phá bởi hiệu ứng".', note: 'Vẫn −22%: Xyz 3 nguyên liệu rẻ với hệ gọi đông.',
  md: [['| Xyz R4 | 2800/2000 | 3 quái 4 sao. Tháo 1 nguyên liệu: lượt này quái Hội AE không thể bị chọn làm mục tiêu. |', '| Xyz R4 | 3000/2000 | 3 quái 4 sao. Tháo 1 nguyên liệu: lượt này quái Hội AE không thể bị chọn làm mục tiêu và không bị phá bởi hiệu ứng. |']] });
ex('AE-E4', 'Ae mình cứ thế thôi', AE, 'xyz', { rank: 4 }, 2000, 2000, { xyz: { level: 4, count: 2, filter: { tag: 'hoi-ae' } } }, [
  { type: 'quick', speed: 2, ...OPT, cost: [{ type: 'detachMaterial', count: 1 }], actions: [{ type: 'grantStatic', static: ['destroyTokenInstead'], filter: myMon({ tag: 'hoi-ae' }), side: ME, duration: 'turn' }] },
], B.xyz(4), { p: [rep(P.x('quái Hội AE sắp bị phá: phá 1 token thay (1 lượt)', 400), 2)], was: { p: [rep(P.x('vô hiệu hiệu ứng chọn mục tiêu quái Hội AE', 360), 2)] },
  why: 'Trùng hiệu ứng với "Ai Hỏi – Bộ Trưởng" (dedup #10), rồi trùng với vế mới của "Đại ca khu phố" (dedup #35). Đổi thành: lượt này khi quái Hội AE sắp bị phá, có thể phá 1 token "Thằng bạn" thay.',
  md: [['Nhanh (1 lần/lượt), tháo 1 nguyên liệu: lượt này quái Hội AE không bị phá bởi hiệu ứng.', 'Nhanh (1 lần/lượt), tháo 1 nguyên liệu: lượt này, khi quái Hội AE của bạn sắp bị phá, bạn có thể phá 1 token "Thằng bạn" thay thế.']] });
ex('AE-E5', 'Tiệc tất niên', AE, 'xyz', { rank: 3 }, 2400, 1700, { xyz: { level: 3, count: 3 } }, [
  { type: 'ignition', cost: [{ type: 'detachMaterial', count: 1 }], actions: [A.stat(500, { target: every(myMon({ tag: 'hoi-ae', faceUp: true })) })] },
], B.xyz(3, 3), { p: [rep(P.x('+500 cả hệ (~3 quái) tới hết lượt', 450), 2)], was: { atk: 2100 }, why: 'Yếu (−21%). ATK 2100 → 2400.', md: [['| Xyz R3 | 2100/1700 |', '| Xyz R3 | 2400/1700 |']] });

// ═════════════════════════ 6. TRUNG LẬP ═════════════════════════
sec('Trung lập');
const TL = ['trung-lap'];
mon('TL-01', 'Tôi hỏi', ['lat-keo', 'ai-hoi'], 4, 1600, 1000, [
  { type: 'quick', speed: 2, from: 'hand', when: W('activated', OPP, { isNegationEffect: true }), cost: [A.discard(SELF)], actions: [A.negate(), { ...A.destroy({ select: 'chainLinkCard' }), condition: { chainLinkCardTag: 'ai-hoi' } }] },
], { p: [P.x('hand trap: vô hiệu lá vô hiệu hoá', 500), P.x('phá nếu là lá Ai Hỏi', 100)], was: { atk: 1800, def: 1200 },
  why: 'Hand trap kèm thân 4 sao 1800/1200 (+20%). Hạ 1600/1000.', md: [['| L4 1800/1200 | Nhanh (từ tay): khi đối thủ kích hoạt lá vô hiệu hoá', '| L4 1600/1000 | Nhanh (từ tay): khi đối thủ kích hoạt lá vô hiệu hoá']] },
  { attribute: 'gio', race: 'Cư Dân Mạng' });
mon('TL-02', 'Mặt cười :)', ['mat-cuoi'], 1, 300, 300, [T('summoned', [A.search({ ...deckF(), mentions: 'mat-cuoi' })], { oncePerTurn: 'name' })],
  { p: [P.search(1)], why: 'Mở combo "Thì? :)" lượt 1; gọi lại nhiều lần thì tìm nhiều lần. Thêm "1 lần/lượt theo tên".', note: '+29% vì lá 1 sao; theo dõi cùng "Thì? :)".',
    md: [['| L1 300/300 | Khi được triệu hồi: thêm 1 lá nhắc tới `mat-cuoi` từ bộ lên tay. |', '| L1 300/300 | Khi được triệu hồi: thêm 1 lá nhắc tới `mat-cuoi` từ bộ lên tay (1 lần/lượt). |']] }, { tuner: true, attribute: 'gio', race: 'Cư Dân Mạng' });
st('TL-03', 'Gọi đồng bọn', TL, 'spell', 'normal', [{ type: 'activate', speed: 1, actions: [A.search({ ...deckF(), kind: 'monster', levelMax: 4, hasArchetypeTag: true })] }], { p: [P.search(1)] }, { limit: 1 });
st('TL-04', 'Tuyệt đối điện ảnh', TL, 'spell', 'normal', [{ type: 'activate', speed: 1, actions: [A.draw(2), A.discard(pick(handF()))] }],
  { p: [P.draw(2), P.discardSelf(1)], why: 'Đúng ngân sách, nhưng là lá đào bài tốt nhất cho bộ Phong Ấn (đã lo ở mục "lá quá mạnh"). Giới hạn 1 bản.',
    md: [['| Bốc 2 lá, rồi bỏ 1 lá. | "Tuyệt đối điện ảnh" |', '| Bốc 2 lá, rồi bỏ 1 lá. *(Chỉ được 1 bản trong bộ.)* | "Tuyệt đối điện ảnh" |']] }, { limit: 1 });
st('TL-05', 'Sao kê', TL, 'spell', 'normal', [{ type: 'activate', speed: 1, actions: [{ type: 'revealHand', side: 'both' }, A.draw(1)] }], { p: [P.draw(1), P.x('công khai tay 2 bên', 100)] });
mon('TL-06', '6-7', TL, 7, 2500, 2000, [T('summoned', [{ type: 'dieRoll' }, { ...A.destroy(pick({ side: OPP, zone: ['mmz', 'stz', 'field'] })), condition: { roll: 6 } }, { ...A.destroy(SELF), condition: { roll: 1 } }])],
  { p: [P.pend(), P.x('Scale 6/7', 100), P.x('xúc xắc: 1/6 phá 1 lá đối thủ, 1/6 tự huỷ', 25)] },
  { ...pend(6, [{ type: 'continuous', static: ['rightScaleIs7'] }]), attribute: 'gio', race: 'Cư Dân Mạng' });
mon('TL-07', 'Liêm', TL, 4, 1800, 1400, [{ type: 'continuous', static: ['unaffectedByTraps'] }], { p: [P.unaffTrap()] });
st('TL-08', 'Dính chiêu 2 Điêu Thuyền', TL, 'trap', 'normal', [{ type: 'activate', speed: 2, when: W('attackDeclared', OPP), actions: [A.negAtk(), A.pos({ select: 'attacker' }, 'def')] }],
  { p: [P.negAttack(), P.x('đổi quái tấn công sang thế thủ', 150)] });
st('TL-09', 'Đen thôi đỏ quên đi', TL, 'spell', 'normal', [{ type: 'activate', speed: 1, actions: [{ type: 'coinFlip' }, { ...A.draw(2), condition: { roll: 'heads' } }, { ...A.draw(1), condition: { roll: 'tails' } }, { ...A.discard(pick(handF())), condition: { roll: 'tails' } }] }],
  { p: [P.x('½ bốc 2, ½ bốc 1 bỏ 1', 475)], was: { p: [P.x('½ bốc 2, ½ bỏ 1', 250)] }, why: 'Rất yếu (−50%): mặt sấp mất trắng 1 lá. Sấp: bốc 1 rồi bỏ 1.',
    md: [['Tung đồng xu. Ngửa: bốc 2 lá. Sấp: bỏ 1 lá.', 'Tung đồng xu. Ngửa: bốc 2 lá. Sấp: bốc 1 lá, rồi bỏ 1 lá.']] });
st('TL-10', 'Phiên chợ đông', TL, 'spell', 'continuous', [{ type: 'continuous', static: ['extraNormalSummonLevel4OrLowerBothPlayers'] }],
  { p: [P.x('thêm 1 lần triệu hồi thường mỗi lượt (đối thủ cũng được; hệ gọi đông lợi gấp rưỡi)', 600)], was: { p: [P.x('thêm 1 lần triệu hồi thường mỗi lượt, mọi sao (hệ gọi đông lợi gấp rưỡi)', 800)] },
    why: 'Đối xứng trên giấy nhưng Hội AE ăn gấp đôi (mỗi lần triệu hồi thường là 2–3 quái), lại cho triệu hồi thường quái 5+ sao. Chỉ quái từ 4 sao trở xuống, 1 bản/bộ.',
    md: [['| Mỗi người được Normal Summon thêm 1 lần mỗi lượt. |', '| Mỗi người được Normal Summon thêm 1 quái từ 4 sao trở xuống mỗi lượt. *(Chỉ được 1 bản trong bộ.)* |']] }, { limit: 1 });
mon('TL-11', 'Trà xanh', TL, 3, 1100, 900, [T('normalSummoned', [{ type: 'takeControl', duration: 'turn' }, { type: 'grantStatic', static: ['cannotAttack', 'cannotBeMaterial'], duration: 'turn' }], { target: pick(oppMon({ levelMax: 4 })) })],
  { p: [P.control()], was: { p: [P.control(), P.x('dùng quái cướp làm nguyên liệu = xoá vĩnh viễn', 300)] },
    why: 'Cướp quái rồi dùng làm nguyên liệu Xyz/Link = xoá vĩnh viễn quái đối thủ từ 1 lá 3 sao (+24%). Quái bị cướp không thể dùng làm nguyên liệu.',
    md: [['chiếm quyền điều khiển 1 quái từ 4 sao trở xuống của đối thủ cho tới End Phase. Quái đó không thể tấn công.', 'chiếm quyền điều khiển 1 quái từ 4 sao trở xuống của đối thủ cho tới End Phase. Quái đó không thể tấn công và không thể dùng làm nguyên liệu.']] });
ex('TL-E1', 'Thì? :)', ['ca-khia', 'mat-cuoi'], 'fusion', { id: 'thi-mat-cuoi', level: 8 }, 2500, 2000, { fusion: [{ id: 'thi' }, { id: 'mat-cuoi' }] }, [
  { type: 'continuous', static: ['taunt'] }, { type: 'continuous', static: ['cannotBeDestroyedByEffectOncePerTurn'] },
], B.fusion([4, 1], true), { p: [P.taunt(), P.x('không bị phá bởi hiệu ứng 1 lần/lượt', 250)], was: { atk: 3000, def: 3000, p: [P.taunt(), P.effInd()] },
  why: 'Nguyên liệu chỉ 4 sao + 1 sao (Mặt cười tự tìm Thì?) mà ra 3000/3000 khiêu khích, không bị phá bởi hiệu ứng ngay lượt 1 (+65%). 2500/2000, chỉ miễn phá 1 lần/lượt. Thêm tag `ca-khia` để phép "Cà khịa" gọi được (trước đây không phép Dung hợp nào gọi được lá này).',
  md: [['| **E1** | Thì? :) | Fusion L8 | 3000/3000 | "Thì?" + "Mặt cười :)". Quái đối thủ phải tấn công lá này. Không bị phá bởi hiệu ứng. |', '| **E1** | Thì? :) | Fusion L8 (tag `ca-khia` + `mat-cuoi`) | 2500/2000 | "Thì?" + "Mặt cười :)". Quái đối thủ phải tấn công lá này. 1 lần/lượt: không bị phá bởi hiệu ứng. |']] });
ex('TL-E2', 'Bạn bè xã giao', TL, 'link', { linkRating: 2, linkArrows: ['bottom', 'right'] }, 1800, 0, { link: { min: 2, max: 2, distinctArchetypeTags: true } },
  [T('linkSummoned', [A.heal(500), { type: 'heal', amount: 500, side: OPP }, A.pos(pick(oppMon()))])], B.link(2),
  { p: [P.pos()], was: { atk: 1600, p: [P.draw(1)] },
    why: 'Trùng hiệu ứng với "Rep tin nhắn" (Link-2, 2 quái, bốc 1) — đổi theo dedup #9: mỗi bên hồi 500 LP, rồi đổi thế 1 quái đối thủ; ATK 1600 → 1800 để bù.',
    md: [['| Link-2 | 1600 ↓→ | 2 quái có tag hệ khác nhau. Khi được Link Summon: bốc 1 lá. |', '| Link-2 | 1800 ↓→ | 2 quái có tag hệ khác nhau. Khi được Link Summon: mỗi bên hồi 500 LP, rồi bạn đổi thế 1 quái của đối thủ. |']] });
ex('TL-E3', 'Tổng tài', TL, 'xyz', { rank: 4 }, 2400, 2000, { xyz: { level: 4, count: 2 } }, [
  { type: 'ignition', cost: [{ type: 'detachMaterial', count: 1 }], target: pick(oppMon()), actions: [{ type: 'grantStatic', static: ['cannotAttack'], duration: 'turn' }] },
], B.xyz(4), { p: [rep(P.x('1 quái đối thủ không tấn công', 250), 2)] });
ex('TL-E4', 'Hội người ổn', TL, 'synchro', { level: 6 }, 2200, 1800, { tuner: { count: 1 }, nonTuner: { min: 1 } }, [
  { type: 'ignition', ...OPT, actions: [{ type: 'search', target: pick(gyF({ tag: 'mat-cuoi' })) }] },
], B.synchro(6), { p: [rep(P.recover(1), 1.5)], was: { atk: 2300, def: 2000 }, why: 'Synchro chung lấy lại bài mỗi lượt (+18%). 2300/2000 → 2200/1800.',
  md: [['| Synchro L6 | 2300/2000 | 1 Tuner + 1+ quái không phải Tuner. 1 lần/lượt: thêm 1 lá `mat-cuoi`', '| Synchro L6 | 2200/1800 | 1 Tuner + 1+ quái không phải Tuner. 1 lần/lượt: thêm 1 lá `mat-cuoi`']] });

// ═════════════════════════ 7. MEME QUỐC TẾ ═════════════════════════
sec('Quốc tế');
st('Q1', 'Skill issue', AH, 'trap', 'counter', [
  { type: 'activate', speed: 3, cost: [A.pay(1000)], when: W('activateMonsterEffect', OPP), actions: [A.negate(), { ...A.destroy({ select: 'chainLinkCard' }), condition: { control: { filter: mm({ side: ME, id: 'ai-hoi', faceUp: true }), min: 1 } } }] },
], { p: [P.negMon(), rep(P.destroy(1), 0.4, 'nếu có "Ai hỏi?"'), P.pay(1000)], was: { name: 'Nobody asked', p: [P.negMon(), rep(P.destroy(1), 0.4)] },
  why: 'Vô hiệu mọi hiệu ứng quái không tốn gì (+64%). Thêm chi phí 1000 LP. Đổi tên vì là bản dịch của "Ai hỏi" (dedup #2).',
  md: [['| Q1 | Nobody asked | Ai Hỏi | Bẫy Phản | — | Khi đối thủ kích hoạt hiệu ứng của quái: vô hiệu nó.', '| Q1 | Skill issue | Ai Hỏi | Bẫy Phản | — | Trả 1000 LP. Khi đối thủ kích hoạt hiệu ứng của quái: vô hiệu nó.'],
    ['phá quái đó. | "Nobody asked" / "Who asked?" |', 'phá quái đó. | "Skill issue" |']] });
mon('Q2', 'Ratio', AH, 4, 1600, 1200, [{ type: 'ignition', ...OPT, condition: { moreCardsThanOpponent: true }, target: pick(oppMon()), actions: [{ type: 'changeStat', stat: 'atk', amount: { per: 'targetAtk', value: -1, half: true }, duration: 'turn' }] }],
  { p: [rep(P.x('ATK 1 quái đối thủ giảm nửa tới hết lượt', 350), 0.9, 'có điều kiện, 1 lần/lượt')], was: { p: [rep(P.negEffTurn(), 0.9)] },
    why: 'Trùng vai với "Block" (vô hiệu 1 quái tới hết lượt; dedup #19). Đổi thành giảm nửa ATK; giá tương đương.',
    md: [['nếu bạn điều khiển nhiều lá hơn đối thủ, vô hiệu hiệu ứng của 1 quái đối thủ cho tới hết lượt.', 'nếu bạn điều khiển nhiều lá hơn đối thủ, ATK của 1 quái đối thủ giảm một nửa cho tới hết lượt.']] });
st('Q3', 'Ight imma head out', AH, 'spell', 'quickplay', [{ type: 'activate', speed: 2, target: pick(myMon()), actions: [A.bounce(), { type: 'grantStatic', static: ['myMonstersCannotBeTargetedByOpponent'], side: ME, duration: 'turn' }] }],
  { p: [P.x('cứu 1 quái về tay', 250), P.untargetable()], note: '+22%: Phép Nhanh phòng thủ, giữ.' });
st('Q4', 'To be continued', LK, 'trap', 'normal', [{ type: 'activate', speed: 2, oncePerDuel: true, when: W('directAttackLethal', OPP), actions: [A.negAtk(), { type: 'endBattlePhase' }] }],
  { p: [rep(P.x('sống sót 1 lượt chết chắc', 750), 0.8, '1 lần/trận')], was: { p: [P.x('sống sót 1 lượt chết chắc', 750)] },
    why: 'Chơi 3 bản = 3 lần thoát chết (+36%). Mỗi trận chỉ kích hoạt 1 lá có tên này.',
    md: [['vô hiệu đòn tấn công và kết thúc Battle Phase. | Mũi tên', 'vô hiệu đòn tấn công và kết thúc Battle Phase. Mỗi trận chỉ kích hoạt được 1 lá có tên này. | Mũi tên']] });
mon('Q5', 'Mission failed', LK, 4, 1300, 1500, [T('destroyed', [A.search({ ...deckF(), tag: 'lat-keo' })])], { p: [P.pend(), rep(P.search(1), 0.8)] }, pend(3));
st('Q6', 'Rickroll', LK, 'trap', 'normal', [{ type: 'activate', speed: 2, when: W('addedToHand', OPP, { byEffect: true, fromZone: 'deck' }), actions: [A.banish(EV), { type: 'draw', amount: 1, side: OPP }] }],
  { p: [P.x('đổi lá đối thủ tìm thành lá ngẫu nhiên', 400)], note: 'Lá tech (−27%), khắc chế tìm bài; giữ.' });
st('Q7', 'Emotional damage', CK, 'spell', 'normal', [{ type: 'activate', speed: 1, oncePerTurn: 'name', actions: [A.dmg({ per: 'cardsInHand', side: OPP, value: 200, max: 1000 })] }],
  { p: [P.burn(900)], was: { p: [P.burn(1350)] }, why: 'Lượt đầu đối thủ cầm 5–6 lá = 1500–1800 sát thương mỗi bản (+62%). 300 → 200 mỗi lá, tối đa 1000, mỗi lượt 1 lá có tên này.',
    md: [['Gây sát thương bằng 300 × số lá trên tay đối thủ.', 'Gây sát thương bằng 200 × số lá trên tay đối thủ (tối đa 1000). Mỗi lượt chỉ kích hoạt được 1 lá có tên này.']] });
mon('Q8', 'Bruh', CK, 3, 1100, 900, [T('activated', [A.dmg(700)], { by: OPP, card: undefined, condition: { oppActivationsThisTurnEquals: 3 } })], { p: [rep(P.burn(700), 1)] });
mon('Q9', 'Trollface', ['ca-khia', 'mat-cuoi'], 4, 1500, 1300, [T('summoned', [A.pos(pick(oppMon(), 1), undefined)], { chooser: 'opponent' })], { p: [P.x('đối thủ tự đổi thế 1 quái', 100), P.x('tag mat-cuoi', 100)] });
st('Q10', "It's over 9000", CK, 'spell', 'quickplay', [{ type: 'activate', speed: 2, target: pick(myMon({ tag: 'ca-khia', faceUp: true })), actions: [A.setStat(9001), { type: 'grantStatic', static: ['noBattleDamageToOpponent'], duration: 'turn' }] }],
  { p: [P.x('thắng chắc 1 trận chiến (phá 1 quái)', 550)], note: '+22%: Phép Nhanh chỉ cho hệ Cà Khịa; theo dõi.', was: { p: [P.x('9001 ATK; cộng "Đỉnh nóc…" (xuyên thủ) = 9000+ sát thương, thắng ngay', 1500)] },
    why: 'Ghép với "Đỉnh nóc kịch trần…" (xuyên thủ) đánh vào quái thủ = 9000+ sát thương, thắng ngay từ 2 lá. Lượt này đối thủ không nhận sát thương chiến đấu từ quái đó (thay cho "không tấn công trực tiếp").',
    md: [['1 quái Cà Khịa có ATK thành 9001 cho tới hết lượt. Lượt này nó không thể tấn công trực tiếp.', '1 quái Cà Khịa có ATK thành 9001 cho tới hết lượt. Lượt này đối thủ không nhận sát thương chiến đấu từ nó.']] });
mon('Q11', 'Task failed successfully', ['toang', 'mat-cuoi'], 4, 1400, 1800, [
  { type: 'continuous', static: ['noBattleDamageInDef'] },
  T('endPhase', [A.draw(1)], { by: 'any', card: undefined, condition: { cardsSentToGYThisTurn: { tag: 'toang', side: ME, min: 1 } } }),
], { p: [P.noDmgDef(), rep(P.draw(1), 1)], was: { name: 'This is fine' },
  why: 'Trùng ý và tag với "Tôi ổn :)" (dedup #8). Chỉ đổi tên.',
  md: [['| Q11 | This is fine | Toang |', '| Q11 | Task failed successfully | Toang |'], ['| Chú chó ngồi giữa đám cháy "This is fine" (vẽ lại) |', '| "Task failed successfully" |']] });
st('Q12', 'Coffin dance', TG, 'trap', 'normal', [{ type: 'activate', speed: 2, when: W('destroyed', 'any', { side: OPP, kind: 'monster' }), actions: [A.banish(EV), A.heal({ per: 'eventCardBaseAtk', value: 1 })] }],
  { p: [P.banishGY(1), P.x('hồi LP bằng ATK gốc (~1800)', 450)], was: { p: [P.banishGY(1), P.heal(1000)] }, why: 'Yếu (−27%). Hồi 1000 → hồi bằng ATK gốc của quái đó.',
    md: [['loại bỏ nó, rồi bạn hồi 1000 LP.', 'loại bỏ nó, rồi bạn hồi LP bằng ATK gốc của nó.']] });
st('Q13', 'Press F', TG, 'spell', 'quickplay', [{ type: 'activate', speed: 2, when: W('destroyed', 'any', { side: ME, kind: 'monster' }), actions: [A.ss(EV, { position: 'def' }), A.negEff({ target: EV, duration: 'permanent' })] }], { p: [P.ssGY(1)] });
mon('Q14', 'Doomer', TG, 2, 700, 700, [T('destroyed', [A.mill(1)])], { p: [rep(P.mill(1), 0.6)] }, { tuner: true });
mon('Q15', 'Swole Doge', AE, 4, 1900, 1000, [{ type: 'continuous', modifiers: [{ stat: 'atk', amount: 500, filter: { select: 'self' }, condition: { control: { filter: mm({ side: ME, id: 'cheems', faceUp: true }), min: 1 } } }] }], { p: [rep(P.atkSelf(500), 0.4)] });
mon('Q16', 'Cheems', AE, 3, 800, 800, [T('destroyed', [A.ss(pick(deckF({ id: 'swole-doge' })))])], { p: [rep(P.ssDeck(), 0.8)], was: { atk: 500, def: 500 },
  why: 'Yếu (−35%). 500/500 → 800/800.', md: [['| Q16 | Cheems | Hội AE | Q | L3 500/500 |', '| Q16 | Cheems | Hội AE | Q | L3 800/800 |']] });
mon('Q17', 'Sigma', AE, 4, 1800, 1000, [{ type: 'continuous', static: ['unaffectedByOtherMonsters'] }], { p: [P.unaffOtherMon()] });
st('Q18', 'Stonks', AE, 'spell', 'continuous', [
  T('standby', [{ type: 'addCounter', target: SELF }], { by: ME, card: undefined }),
  { type: 'ignition', cost: [A.toGY(SELF)], actions: [A.draw({ per: 'counters', value: 0.5, floor: true, max: 2 })] },
], { p: [rep(P.draw(2), 0.8, 'chậm 4 lượt')], was: { p: [rep(P.x('bốc tới 3 (cần 6 lượt)', 1000), 0.8)] },
  why: 'Máy bốc của bộ Phong Ấn. Tối đa 3 → 2 lá.', md: [['bốc 1 lá cho mỗi 2 counter (tối đa 3).', 'bốc 1 lá cho mỗi 2 counter (tối đa 2).']] });
st('Q19', 'Not stonks', TL, 'trap', 'continuous', [T('drew', [{ type: 'discard', target: { select: 'random', filter: { side: OPP, zone: 'hand' }, count: 1 } }], { ...OPT, by: OPP, card: undefined, condition: { oppEffectDrawsThisTurnAtLeast: 2 } })],
  { p: [rep(P.x('đối thủ bỏ 1 lá ngẫu nhiên khi bốc ≥2 bằng hiệu ứng', 450), 1.2)], was: { p: [rep(P.x('như trên, dùng 1 lần', 450), 0.5)] },
    why: 'Rất yếu (−59%), trong khi là lá khắc chế chính của bộ Phong Ấn. Đổi thành Bẫy Duy trì, 1 lần/lượt.',
    md: [['| Q19 | Not stonks | Trung lập | Bẫy Thường | — | Khi đối thủ bốc', '| Q19 | Not stonks | Trung lập | Bẫy Duy trì | — | 1 lần/lượt, khi đối thủ bốc']] });
ex('Q20', 'Gigachad', TL, 'xyz', { rank: 4 }, 2700, 2200, { xyz: { level: 4, count: 2 } }, [
  { type: 'quick', speed: 2, cost: [{ type: 'detachMaterial', count: 1 }], actions: [{ type: 'grantStatic', static: ['unaffectedByOpponent'], target: SELF, duration: 'turn' }] },
], B.xyz(4), { p: [rep(P.unaffOpp(), 2)] });

// ═════════════════════════ 8. PHONG ẤN ═════════════════════════
sec('Phong Ấn');
const PA = ['phong-an'];
const PIECES = ['tay-phai-cua-ke-nhay-mua', 'tay-trai-cua-ke-nhay-mua', 'chan-phai-cua-ke-nhay-mua', 'chan-trai-cua-ke-nhay-mua', 'phan-giua-cua-ke-nhay-mua'];
mon('X1', 'Vũ Công Người Brazil', PA, 3, 1000, 1000, [
  { type: 'trigger', from: 'hand', when: W('standby', ME), condition: { handHasAll: ['ke-nhay-mua-bi-phong-an', ...PIECES] }, actions: [{ type: 'revealHand', side: ME }, A.win()] },
], { noBudget: true, p: [P.x('thắng đặc biệt', 0)],
  why: 'Thắng "ngay khi" đủ 5 lá cho phép bốc–tìm liên tục trong 1 lượt rồi thắng, đối thủ không kịp đáp. Chỉ kiểm tra ở Standby Phase của bạn: đối thủ có 1 lượt để phá tay (Còn cái nịt, Not stonks, Hỏi lắm thế). Kèm: Tuyệt đối điện ảnh 1 bản, Stonks tối đa 2, Còn thở là còn gỡ / Nghỉ việc 1 lần/lượt, Thôi xong chỉ bốc khi có lá Toang. Bổ sung (theo bộ meme gốc "Ricardo the Forbidden One" có 6 lá): thêm mảnh thứ 6 "Phần Giữa của Vũ Công Người Brazil", cần đủ 6 lá. Xác suất đã thấy đủ 6 mảnh sau 25 lá đầu bộ (40 lá) ≈ 4,6%, so với ≈ 8% khi 5 mảnh: bộ chậm gần gấp đôi, nhưng KHÔNG nới các lá tìm/bốc bài, vì chúng là lá chung và nới sẽ giúp mọi hệ. Bộ Phong Ấn được giữ là bộ vui, ít khi thắng.',
  md: [['dưới đây trên tay (công khai chúng), **bạn thắng ván đấu**.', 'dưới đây trên tay (công khai chúng), **bạn thắng ván đấu**. *(Bộ meme gốc có 6 lá, gồm cả "Phần Giữa".)*'], ['## 8. Bộ BỊ PHONG ẤN — Thắng đặc biệt kiểu Exodia (5 lá)', '## 8. Bộ BỊ PHONG ẤN — Thắng đặc biệt kiểu Exodia (6 lá)'], ['nếu bạn có đủ cả 5 lá dưới đây', 'nếu bạn có đủ cả 6 lá dưới đây'],
    ['"Chân Phải", "Chân Trái" của Vũ Công Người Brazil trên tay: công khai chúng', '"Chân Phải", "Chân Trái", "Phần Giữa" của Vũ Công Người Brazil trên tay: công khai chúng'],
    ['| X5 | Chân Trái của Vũ Công Người Brazil | QT | L1 200/300 | *(Mảnh phong ấn.)* |', '| X5 | Chân Trái của Vũ Công Người Brazil | QT | L1 200/300 | *(Mảnh phong ấn.)* |\n| X6 | Phần Giữa của Vũ Công Người Brazil | QT | L1 200/300 | *(Mảnh phong ấn.)* Phần giữa mặc quần cờ Mỹ. |'],
    ['Tổng: **165 lá** (5 hệ × 25 lá + 15 lá trung lập + 20 lá meme quốc tế + 5 mảnh Bị Phong Ấn)', 'Tổng: **166 lá** (5 hệ × 25 lá + 15 lá trung lập + 20 lá meme quốc tế + 6 mảnh Bị Phong Ấn)']] }, { id: 'ke-nhay-mua-bi-phong-an', limit: 1 });
for (const [code, name] of [['X2', 'Tay Phải của Vũ Công Người Brazil'], ['X3', 'Tay Trái của Vũ Công Người Brazil'], ['X4', 'Chân Phải của Vũ Công Người Brazil'], ['X5', 'Chân Trái của Vũ Công Người Brazil'], ['X6', 'Phần Giữa của Vũ Công Người Brazil']])
  mon(code, name, PA, 1, 200, 300, [], { noBudget: true, p: [] }, { id: PIECES[Number(code.slice(1)) - 2], limit: 1 });

// ───────────────────────── Kiểm tra theo kế hoạch engine (Task 2) ─────────────────────────
const KNOWN = {
  card: 'id name kind subtype monsterType tuner pendulum attribute race level atk def tags limit image flavor effects'.split(' '),
  effect: 'type speed when timing optional condition cost target actions modes oncePerTurn static modifiers checkAlways'.split(' '),
  effectType: 'activate ignition trigger quick continuous flip'.split(' '),
  event: 'summoned normalSummoned specialSummoned flipped destroyed destroyedByBattle sentToGrave activated activateSpell activateTrap activateMonsterEffect attackDeclared attackTargeted battleDamage effectDamage lpGained addedToHand drew standby endPhase leftField'.split(' '),
  eventKey: 'event by card'.split(' '),
  filter: 'side zone kind tag id attribute race levelMin levelMax atkMin atkMax faceUp position notSelf'.split(' '),
  zone: 'deck hand mmz emz stz field gy banished extra'.split(' '),
  target: 'select filter count min'.split(' '),
  select: 'self eventCard chainLink chosen all random'.split(' '),
  action: 'damage heal payLP draw discard destroy banish sendToGrave bounce returnToDeck negate negateEffect negateAttack endBattlePhase changeStat setStat swapStats changePosition specialSummon summonToken search mill takeControl swapLP reflectDamage revealHand addCounter coinFlip dieRoll winGame'.split(' '),
  actionKey: 'type amount to target stat duration side token position count'.split(' '),
  duration: ['turn', 'permanent'],
  cond: 'lpLowerThanOpponent lpAtMostHalfOpponent lpDiffAtLeast control gyCount handHasAll oppActivationsThisTurnAtLeast summonsThisTurnAtLeast'.split(' '),
  per: 'cardsInHand monstersOnMyField cardsInMyGY counters targetAtk'.split(' '),
  amountKey: 'per side value half'.split(' '),
  static: 'taunt cannotBeTargetedByOpponent unaffectedByTraps unaffectedByOpponent unaffectedByOtherMonsters cannotBeDestroyedByBattle cannotBeDestroyedByBattleOncePerTurn piercing noBattleDamageInDef oppCannotActivateFromGY cannotAttack'.split(' '),
  modifier: 'stat amount filter condition'.split(' '),
  token: 'name level atk def'.split(' '),
};
const SPEC_LATER = new Set(['fusionSummon', 'ritualSummon', 'detachMaterial', 'attach', 'equip', 'skipPhase']); // có trong spec mục 7, chưa có trong kế hoạch 1
const EXTRA_DECK_FIELDS = new Set(['rank', 'linkRating', 'linkArrows', 'materials', 'pendulumScale', 'pendulumEffects', 'ritualSpell']);
const gaps = new Map(); // key -> {kind, name, cards:Set, later?:bool}
const gap = (kind, name, card, later = false) => {
  const k = kind + ':' + name;
  if (!gaps.has(k)) gaps.set(k, { kind, name, cards: new Set(), later });
  gaps.get(k).cards.add(card);
};
function chkFilter(f, card) {
  if (!f || typeof f !== 'object') return;
  for (const [k, v] of Object.entries(f)) {
    if (k === 'select') continue; // filter dạng {select:'self'} trong modifier
    if (!KNOWN.filter.includes(k)) gap('filter', k, card);
    if (k === 'zone') for (const z of [v].flat()) if (!KNOWN.zone.includes(z)) gap('zone', z, card);
  }
}
function chkTarget(t, card) {
  if (!t) return;
  for (const k of Object.keys(t)) if (!KNOWN.target.includes(k)) gap('target', k, card);
  if (!KNOWN.select.includes(t.select)) gap('select', t.select, card);
  chkFilter(t.filter, card);
}
function chkAmount(a, card) {
  if (typeof a !== 'object') return;
  for (const k of Object.keys(a)) if (!KNOWN.amountKey.includes(k)) gap('amount', k, card);
  if (!KNOWN.per.includes(a.per)) gap('amount.per', a.per, card);
}
function chkCond(c, card) {
  if (!c) return;
  for (const [k, v] of Object.entries(c)) {
    if (!KNOWN.cond.includes(k)) gap('condition', k, card);
    if (v && typeof v === 'object' && v.filter) chkFilter(v.filter, card);
  }
}
function chkAction(a, card) {
  if (!KNOWN.action.includes(a.type)) gap('action', a.type, card, SPEC_LATER.has(a.type));
  for (const k of Object.keys(a)) if (!KNOWN.actionKey.includes(k)) gap('actionKey', k, card);
  if (a.duration && !KNOWN.duration.includes(a.duration)) gap('duration', a.duration, card);
  if (a.static) for (const s of a.static) if (!KNOWN.static.includes(s)) gap('static', s, card);
  if (a.token) for (const k of Object.keys(a.token)) if (!KNOWN.token.includes(k)) gap('token', k, card);
  if (a.condition) chkCond(a.condition, card);
  chkTarget(a.target, card); chkAmount(a.amount, card);
}
function chkEffect(e, card, where = 'effects') {
  if (where !== 'effects') gap('card', where, card, true);
  if (!KNOWN.effectType.includes(e.type)) gap('effectType', e.type, card);
  for (const k of Object.keys(e)) if (!KNOWN.effect.includes(k)) gap('effectKey', k, card);
  if (e.oncePerTurn != null && typeof e.oncePerTurn !== 'boolean') gap('effectKey', 'oncePerTurn:"name"', card);
  if (e.when) {
    if (!KNOWN.event.includes(e.when.event)) gap('event', e.when.event, card);
    for (const k of Object.keys(e.when)) if (!KNOWN.eventKey.includes(k)) gap('eventKey', k, card);
    if (e.when.card && e.when.card !== 'self') chkFilter(e.when.card, card);
  }
  chkCond(e.condition, card); chkTarget(e.target, card);
  for (const s of e.static ?? []) if (!KNOWN.static.includes(s)) gap('static', s, card);
  for (const m of e.modifiers ?? []) { for (const k of Object.keys(m)) if (!KNOWN.modifier.includes(k)) gap('modifier', k, card); chkFilter(m.filter, card); chkAmount(m.amount, card); chkCond(m.condition, card); }
  for (const a of [...(e.cost ?? []), ...(e.actions ?? [])]) chkAction(a, card);
}

// ───────────────────────── Xuất ─────────────────────────
const clean = (o) => JSON.parse(JSON.stringify(o)); // bỏ undefined
const defs = CARDS.map(({ def }) => clean({ id: def.id, ...def }));
for (const d of defs) {
  for (const k of Object.keys(d)) if (!KNOWN.card.includes(k)) gap('card', k, d.name, EXTRA_DECK_FIELDS.has(k));
  if (!d.tags.length) throw new Error('thiếu tag ' + d.id);
  for (const e of d.effects) chkEffect(e, d.name);
  for (const e of d.pendulumEffects ?? []) chkEffect(e, d.name, 'pendulumEffects');
}
// Đổi `materials` (dạng spec mục 7) sang trường engine (src/cards/schema.ts) để validateCard nạp được quái Extra Deck.
const monF = (f = {}) => ({ kind: 'monster', ...f });
for (const d of defs) {
  const m = d.materials;
  if (m?.fusion && !m.contact) d.fusionMaterials = m.fusion.map((x) => (x.id ? { id: x.id } : { filter: monF(x) }));
  if (d.monsterType === 'synchro' && m?.tuner) {
    d.synchroMaterials = {
      ...(m.tuner.filter ? { tuner: m.tuner.filter } : {}),
      ...(m.nonTuner.filter ? { nonTuner: m.nonTuner.filter } : {}),
      nonTunerMin: m.nonTuner.min ?? m.nonTuner.count ?? 1,
      ...(m.nonTuner.count ? { nonTunerMax: m.nonTuner.count } : {}),
    };
  }
  if (m?.link) {
    const { distinctArchetypeTags, ...link } = m.link;
    d.linkMaterials = { ...link, ...(distinctArchetypeTags && { distinctTags: true }) };
  }
  for (const e of [...d.effects, ...(d.pendulumEffects ?? [])]) {
    for (const a of [...(e.actions ?? []), ...(e.modes ?? []).flatMap(mode => mode.actions)]) {
      if (a.target?.select === 'chosen' && (a.type === 'discard' || ['deck', 'hand', 'extra'].includes(a.target.filter?.zone)))
        a.chooseOnResolve = true;
    }
  }
  if (m?.xyz) d.xyzMaterials = { count: m.xyz.count, ...(m.xyz.filter ? { filter: m.xyz.filter } : {}) };
  for (const e of d.effects) for (const a of e.actions ?? []) {
    if (a.type === 'fusionSummon' && !a.fusion) {
      const per = e.actions.find((b) => b.amount?.per === 'materialsUsed');
      a.fusion = { filter: a.filter, materialZones: a.materialsFrom, ...(per ? { afterDamagePerMaterial: per.amount.value } : {}) };
      delete a.filter; delete a.materialsFrom;
      if (per) e.actions.splice(e.actions.indexOf(per), 1); // shortcut: bỏ trần 600 — quái Fusion Cà Khịa tối đa 3 nguyên liệu nên trần không đổi kết quả
    }
    if (a.type === 'ritualSummon' && !a.ritual) {
      a.ritual = { filter: a.filter, levelMode: 'atLeast', tributeZones: (a.tributesFrom ?? []).filter((z) => typeof z === 'string'), banishFromGy: (a.tributesFrom ?? []).some((z) => z.banish) };
      delete a.filter; delete a.tributesFrom;
    }
  }
  if (d.kind === 'spell' && d.subtype === 'fusion') d.subtype = 'normal';
  // Đổi tên trường cho khớp engine, không đổi nghĩa. Lá cần thứ engine chưa có (sát thương chiến đấu của chính lá,
  // đếm quái trong mộ có trần, úp quái, miễn phá 1 lần/lượt) giữ nguyên và chưa qua validate — xem engine-gaps.md.
  for (const e of d.effects) {
    for (const mo of e.modifiers ?? []) if (mo.amount?.per === 'materialsAttached') mo.amount = { per: 'overlayCount', value: mo.amount.value };
    if (e.actions) e.actions = e.actions.flatMap((a) => (a.type === 'grantStatic' && Array.isArray(a.static) ? a.static.map((s) => ({ ...a, static: s })) : [a]));
  }
}
writeFileSync(here('effects-v1.json'), JSON.stringify(defs, null, 2) + '\n');

// điểm
const sum = (p) => (p ?? []).reduce((a, [, v]) => a + v, 0);
const pct = (v, b) => Math.round(((v - b) / b) * 100);
const verdict = (d) => (d > 30 ? 'RẤT MẠNH' : d > 15 ? 'mạnh' : d < -30 ? 'RẤT YẾU' : d < -15 ? 'yếu' : 'ổn');
const kindLabel = (d) => d.kind !== 'monster' ? `${d.kind === 'spell' ? 'Phép' : 'Bẫy'} ${d.subtype}`
  : `${d.monsterType}${d.pendulum ? '+P' : ''}${d.tuner ? ' Tuner' : ''} ${d.linkRating ? 'Link-' + d.linkRating : d.rank ? 'R' + d.rank : 'L' + d.level}`;
const rows = [];
for (const { def: d, meta: m } of CARDS) {
  const now = Math.round(m.stat + sum(m.p));
  const w = m.was ?? {};
  const wasStat = d.kind === 'monster' ? (w.atk ?? d.atk) + (d.monsterType === 'link' ? 0 : (w.def ?? d.def) / 2) : 0;
  const was = Math.round(wasStat + sum(w.p ?? m.p));
  const bNow = m.budget, bWas = w.b ?? m.budget;
  rows.push({ code: m.code, sec: m.section, name: d.name, wasName: w.name, kind: kindLabel(d), stat: m.stat, items: m.p, now, was, bNow, bWas,
    dNow: m.noBudget ? null : pct(now, bNow), dWas: m.noBudget ? null : pct(was, bWas), changed: !!(m.why), note: m.note, why: m.why, md: m.md });
}
const fmtItems = (p) => (p ?? []).map(([l, v]) => `${l} ${v >= 0 ? '+' : ''}${v}`).join('; ');
let out = `# Điểm cân bằng — v1\n\nSinh tự động bởi \`node docs/balance/build.mjs\` (đừng sửa tay). Công thức: \`budget.md\`.\n\n`;
out += `**Đọc bảng:** "Điểm" = giá trị chỉ số (ATK + DEF/2; Link chỉ ATK) + tổng giá hiệu ứng. "%" = lệch so với ngân sách. Mục tiêu ±15%. "Gốc" = bản trước chỉnh sửa (xem \`changelog.md\`), "Mới" = bản hiện tại trong \`card-list-v1.md\`.\n\n`;
const secs = [...new Set(rows.map((r) => r.sec))];
const stats = [];
for (const s of secs) {
  const rs = rows.filter((r) => r.sec === s);
  out += `## ${s}\n\n| Mã | Lá | Loại | Ngân sách | Điểm gốc | % gốc | Điểm mới | % mới | Đánh giá | Chi tiết giá (mới) / ghi chú |\n|---|---|---|---|---|---|---|---|---|---|\n`;
  for (const r of rs) {
    const nm = r.wasName ? `${r.name} *(trước: ${r.wasName})*` : r.name;
    const dw = r.dNow == null ? '—' : `${r.dWas > 0 ? '+' : ''}${r.dWas}%`;
    const dn = r.dNow == null ? '—' : `${r.dNow > 0 ? '+' : ''}${r.dNow}%`;
    const v = r.dNow == null ? 'thắng đặc biệt' : verdict(r.dNow);
    const notes = [r.stat ? `chỉ số ${r.stat}` : '', fmtItems(r.items), r.changed ? '**đã chỉnh**' : '', r.note ?? ''].filter(Boolean).join(' · ');
    out += `| ${r.code} | ${nm} | ${r.kind} | ${r.bNow} | ${r.was} | ${dw} | ${r.now} | ${dn} | ${v} | ${notes} |\n`;
  }
  const b = rs.filter((r) => r.dNow != null);
  const avg = (k) => (b.length ? Math.round(b.reduce((a, r) => a + r[k], 0) / b.length) : 0);
  const out15 = (k) => b.filter((r) => Math.abs(r[k]) > 15).length;
  stats.push({ s, n: rs.length, avgWas: avg('dWas'), avgNow: avg('dNow'), outWas: out15('dWas'), outNow: out15('dNow'), changed: rs.filter((r) => r.changed).length });
  out += '\n';
}
out += `## Tổng hợp theo hệ\n\n| Hệ | Số lá | Lệch TB gốc | Lệch TB mới | Lá ngoài ±15% (gốc → mới) | Lá đã chỉnh |\n|---|---|---|---|---|---|\n`;
for (const t of stats) out += t.s === 'Phong Ấn' ? `| ${t.s} | ${t.n} | — | — | — | ${t.changed} |
` : `| ${t.s} | ${t.n} | ${t.avgWas > 0 ? '+' : ''}${t.avgWas}% | ${t.avgNow > 0 ? '+' : ''}${t.avgNow}% | ${t.outWas} → ${t.outNow} | ${t.changed} |\n`;
out += `\nTổng: ${rows.length} lá.\n`;
writeFileSync(here('scores-v1.md'), out);

// changelog
let cl = `# Changelog cân bằng\n\nSinh tự động từ \`build.mjs\` (trường \`why\`). Mỗi dòng: lá, % lệch ngân sách gốc → mới, thay đổi và lý do. Phân tích theo hệ: \`analysis.md\`.\n\n## v1.1 — 2026-12-01\n\n`;
for (const s of secs) {
  const rs = rows.filter((r) => r.sec === s && r.changed);
  if (!rs.length) continue;
  cl += `### ${s}\n\n`;
  for (const r of rs) {
    const d = r.dNow == null ? '' : ` (${r.dWas > 0 ? '+' : ''}${r.dWas}% → ${r.dNow > 0 ? '+' : ''}${r.dNow}%)`;
    cl += `- **${r.code} ${r.wasName ? `${r.wasName} → ${r.name}` : r.name}**${d}: ${r.why}\n`;
  }
  cl += '\n';
}
writeFileSync(here('changelog.md'), cl);

// engine gaps
const LABEL = { action: 'Action', actionKey: 'Trường của ActionDef', event: 'Sự kiện (GameEventType)', eventKey: 'Trường của EventPattern', condition: 'Condition', filter: 'Trường Filter', zone: 'Zone', static: 'StaticDef', effectKey: 'Trường của EffectDef', effectType: 'EffectType', select: 'TargetSpec.select', target: 'Trường TargetSpec', 'amount.per': 'Amount.per', amount: 'Trường Amount', duration: 'Thời hạn (duration)', card: 'Trường CardDef', modifier: 'Trường StatModifier', token: 'Trường token' };
const groups = {};
for (const g of gaps.values()) (groups[g.kind] ??= []).push(g);
let eg = `# Khoảng trống engine — những gì \`effects-v1.json\` cần mà kế hoạch 1 chưa có\n\nSinh tự động bởi \`build.mjs\`: so từng CardDef với các kiểu trong \`docs/superpowers/plans/2026-12-01-engine-core.md\` Task 2. Lá nào dùng mục dưới đây thì engine cần thêm mục đó trước khi nạp được lá.\n\n`;
eg += `**Quy ước dùng trong effects-v1.json** (đề xuất, chưa có trong kế hoạch):\n- Action không có \`target\` thì tác động lên \`ctx.targets\` (mục tiêu chọn lúc kích hoạt qua \`effect.target\`).\n- \`effect.from\`: vùng mà hiệu ứng kích hoạt được (\`hand\`, \`gy\`; mặc định là sân). Cần cho hand trap, tự triệu hồi từ tay, hiệu ứng mộ.\n- \`action.condition\`: chỉ chạy action đó khi điều kiện đúng (xúc xắc, "nếu là quái Fusion"…).\n- \`oncePerTurn: "name"\` = giới hạn theo tên cho Phép/Bẫy ("mỗi lượt chỉ kích hoạt 1 lá có tên này"); \`oncePerDuel\` = 1 lần/trận.\n- \`grantStatic\`: trao static tạm thời (\`static\`, \`duration\`, \`target\` hoặc \`side\`).\n- Lá Extra Deck có \`materials\`; Pendulum có \`pendulumScale\` + \`pendulumEffects\`; Xyz dùng \`rank\`, Link dùng \`linkRating\` + \`linkArrows\` (theo spec mục 7). Lá Nghi lễ có \`ritualSpell\`.\n- Token "Thằng bạn" mang thêm \`tags\` để tính là quái Hội AE.\n- Id lá đổi do đổi tên: bộ lá test của kế hoạch 1 dùng \`ai-hoi-trap\` → nay là \`bo-dep\`.\n- Bộ Phong Ấn dùng trigger \`standby\` từ tay (luật mới, xem changelog), không dùng \`checkAlways\`.\n- \`Filter.zone: "mmz"\` = quái **trên sân**, gồm cả Extra Monster Zone (engine kế hoạch 2, commit 3e68405). Không lá nào trong bộ v1 cần đúng nghĩa "chỉ Main Monster Zone": lá duy nhất nói tới ô Main Monster Zone là "Không Ai Hỏi", và lá đó dùng static riêng \`lockOppZonesInArrowColumns\` chứ không qua Filter.\n\n`;
eg += `Đánh dấu ⏭ = có trong spec mục 7 hoặc thuộc kế hoạch 2–4 (Dung hợp/Nghi lễ/Synchro/Xyz/Pendulum/Link), không phải thiếu sót của kế hoạch 1.\n\n`;
for (const kind of Object.keys(LABEL)) {
  if (!groups[kind]) continue;
  eg += `## ${LABEL[kind]}\n\n| Mục | Số lá | Lá |\n|---|---|---|\n`;
  for (const g of groups[kind].sort((a, b) => b.cards.size - a.cards.size)) eg += `| \`${g.name}\`${g.later ? ' ⏭' : ''} | ${g.cards.size} | ${[...g.cards].join(', ')} |\n`;
  eg += '\n';
}
const allBad = new Set([...gaps.values()].filter((g) => !g.later).flatMap((g) => [...g.cards]));
const top = [...gaps.values()].filter((g) => !g.later).sort((x, y) => y.cards.size - x.cards.size).slice(0, 12);
eg += `## Ưu tiên (mở khoá nhiều lá nhất)\n\n${top.map((g, i) => `${i + 1}. ${LABEL[g.kind]} \`${g.name}\` — ${g.cards.size} lá`).join('\n')}\n\n`;
eg += `## Tóm tắt\n\n- ${defs.length} lá trong effects-v1.json; ${defs.length - allBad.size} lá biểu diễn được bằng đúng kiểu của kế hoạch 1 (không tính phần ⏭).\n- ${allBad.size} lá cần ít nhất một mục mới ở trên.\n`;
writeFileSync(here('engine-gaps.md'), eg);

// patch card-list
if (process.argv.includes('--patch-md')) {
  const path = here('../card-list-v1.md');
  let md = readFileSync(path, 'utf8');
  const miss = [];
  for (const { def, meta } of CARDS) for (const [from, to] of meta.md ?? []) {
    if (md.includes(to)) continue; // đã áp
    if (!md.includes(from)) { miss.push(`${meta.code} ${def.name}: ${from}`); continue; }
    md = md.replace(from, to);
  }
  writeFileSync(path, md);
  if (miss.length) { console.error('Không tìm thấy:\n' + miss.join('\n')); process.exitCode = 1; }
}
console.log(`${defs.length} lá · ${rows.filter((r) => r.changed).length} lá đã chỉnh · ${gaps.size} mục khoảng trống engine`);
