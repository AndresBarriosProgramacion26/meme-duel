/// <reference types="vite/client" />
// Bộ bài mẫu cho bản chơi thử: chỉ gồm lá đã qua validator và chạy được trong engine.
import { HELD } from '../cards/identity';
import raw from '../../docs/balance/effects-v1.json';
import { HIDDEN_SYSTEMS, isHidden, REMOVED } from '../cards/hidden';
import type { CardDef } from '../cards/schema';
import { validateCard } from '../cards/validate';
import type { DeckList } from '../engine/types';
import { isExtraDeckMonster } from '../engine/zones';
import { EXPANSION_DECKS_13A } from './expansion-decks-13a';
import { EXPANSION_DECKS_13B } from './expansion-decks-13b';

const expansions = import.meta.glob<unknown[]>('../../docs/balance/effects-expansion/*.json', {
  eager: true, import: 'default',
});

/** Quái Nghi lễ cần phép Nghi lễ hợp lệ trong kho. */
function supported(c: CardDef, ok: Map<string, CardDef>): boolean {
  if (c.monsterType === 'ritual') return !!c.ritualSpell && ok.has(c.ritualSpell);
  return true;
}

const valid = new Map<string, CardDef>();
for (const c of [...raw, ...Object.values(expansions).flat()] as unknown[]) {
  const r = validateCard(c);
  if (r.ok) valid.set(r.card.id, r.card);
}

const visible = new Map([...valid].filter(([, card]) => !isHidden(card)));

/** Mọi lá hợp lệ kể cả lá bị ẩn hoặc loại: chỉ để test cơ chế engine và dữ liệu, không dùng cho người chơi. */
export const CARD_DB_ALL: Record<string, CardDef> = Object.fromEntries([...valid]
  .filter(([, card]) => supported(card, valid)));

/** Mọi lá dùng được trong bản chơi thử, theo id. Dùng làm `db` cho createMatch. */
export const CARD_DB: Record<string, CardDef> = Object.fromEntries([...visible]
  .filter(([, card]) => supported(card, visible)));

const copies = (c: CardDef) => Array<string>(c.limit ?? 3).fill(c.id);

/** Đổi một vài vị trí trong bộ mẫu để quái chủ lực có thêm đường lên sân. */
const sampleMainSwaps: Record<string, [from: string, to: string, count?: number][]> = {
  '500bro': [
    ['ky-nang-1-tam-su-ky-nang-2-bia-ruou', 'clutch-1-danh-5'],
    ['studio-500bros', 'caster-giai-ao-lang'],
    ['ninja-defuse', 'tang-2-de-hom-sau'],
  ],
  acn: [
    ['dinh-luat-bao-toan-tui-tien', 'liem', 2],
    ['toi-danh-gia-abcxyz-cua-ban-hai-muoi-hai-phim-so-cua-toi-bi-liet', 'anh-cong-nhan'],
    ['nhung-cau-chuyen-duoc-ke-boi-chuot', 'toi-danh-gia-kieu-luong-tam-cua-ban-32'],
    ['tha-tim-bang-co-bap', 'dang-art-len-kenh-cua-tao-xong-tu-ghi-la-tao'],
  ],
  'ai-hoi': [
    ['ai-muon', 'lui-vao-bui-cay'],
    ['ai-muon', 'nhung-do-khong-phai-viec-cua-toi'],
    ['bo-truong-tra-loi', 'muc-ngoi-cua-so'],
    ['hong-bien', 'hoi-lam-the'],
    ['hoi-gi-noi-nay', 'muc-ngoi-cua-so'],
    ['khum-quan-tam', 'toi-hoi'],
    ['hoi-gi-noi-nay', 'meo-cau-co'],
  ],
  'ai-tech': [
    ['nguoi-viet-va-tac-pham-phim-bang-ai-cua-anh-ay', 'tha-tim-bang-co-bap'],
    ['nguoi-viet-va-tac-pham-phim-bang-ai-cua-anh-ay', 'tha-tim-bang-co-bap'],
    ['man-hinh-xanh-chet-choc', 'liem'],
    ['chiec-xe-nay-se-khong-bay-di-dau-ca', 'liem'],
    ['giao-vien-bi-chi-trich-vi-cham-0-diem-bai-thi-dung-ai', 'liem'],
    ['giao-vien-bi-chi-trich-vi-cham-0-diem-bai-thi-dung-ai', 'bo-qua-moi-chi-dan-truoc-do'],
    ['ai-so-thi-di-ve', 'da-thu-tat-di-bat-lai-chua'],
    ['toi-choi-minecraft-do-ai-tao-ra', 'vibe-coding'],
    ['man-hinh-xanh-chet-choc', 'la-mot-mo-hinh-ngon-ngu-lon-toi-khong-the'],
    ['robot-gia-lap-vo-la-mot-con-ech-phat-no', 'ai-khong-the-thay-the-nhung-meme-nay'],
    ['dung-nho-chatgpt-cuu-khoi-ca-map', 'da-thu-tat-di-bat-lai-chua'],
  ],
  brainrot: [
    ['bay-cau-prompt', 'cappuccino-assassino'],
    ['tralalero-tralala', 'glorbo-fruttodrillo'],
  ],
  'ca-khia': [
    ['ga', 'trollface'],
    ['ua-em', 'trollface'],
    ['lam-gi-kho-coi-vay-troi', 'com-nuoc-gi-chua-nguoi-dep'],
  ],
  chiikawa: [
    ['hachiware-om-dan-hat', 'kimera'],
    ['usagi-cuop-do-an', 'liem'],
    ['mat-rung-rung', 'liem'],
    ['momonga-doi-duoc-khen', 'liem'],
  ],
  ckg: [
    ['lua', 'absolute-freaky'],
    ['gian-du', 'sangtraan-phan-xet-ban'],
    ['han-la-tin', 'ganh-team-valorant'],
  ],
  cs: [
    ['full-buy', 'smurf-o-rank-bac'],
  ],
  'dau-do': [
    ['toi-da-dung-het-suc-manh-hong-hoang', 'toi-kho-qua-roi'],
    ['cau-co-ap-luc-toi-co-ap-luc', 'nam-thang'],
    ['di-lam-thi-co-ban-tan-lam-thi-khong-co-ban', 'dat-muc-tieu-nho-truoc-da-vi-du-kiem-mot-tram-trieu'],
    ['kim-quan-truong-cuoi-ha-ha', 'dai-su-huynh-su-phu-bi-yeu-quai-bat-di-roi'],
  ],
  doraemon: [
    ['buoi-hoa-nhac-cua-chaien', 'tha-tim-bang-co-bap', 2],
    ['cua-may-la-cua-tao', 'ta-chon-nguoi', 2],
    ['keo-dan-mat', 'gau-meo-rua-keo-bong', 2],
  ],
  f1: [
    ['lop-cung', 'bwoah'],
    ['lop-cung', 'leclerc-khoc-roi-dua-tiep'],
    ['simply-lovely', 'ghe-phoi-nang-ben-duong-dua'],
    ['blue-flags', 'honey-badger'],
    ['is-that-glock', 'honey-badger'],
    ['toto-dap-ban', 'leclerc-khoc-roi-dua-tiep'],
  ],
  genshin: [['boo-tao', 'klee-nem-bom-nay-nay']],
  hallyu: [
    ['mat-tri-nho-tap-cuoi', 'main-dancer-nhay-khong-lech-nhip'],
    ['nam-co-tay-keo-di', 'maknae-on-top'],
  ],
  'hoi-ae': [
    ['anh-em-oi', 'cheems'],
    ['ae-minh-cu-the-thoi-he-he', 'stonks'],
    ['dai-dai-di', 'di-bao-ca-dem'],
    ['quay-len', 'gach-viet-nam-chat-luong-cao'],
    ['anh-em-oi', 'di-bao-ca-dem'],
    ['ae-minh-cu-the-thoi-he-he', 'cheems'],
    ['dai-dai-di', 'banh-oi'],
    ['quay-len', 'stonks'],
  ],
  hoyo: [
    ['kien-thuc-ki-quai-da-duoc-them-vao', 'doan-tau-astral-express'],
    ['nguoi-choi-genshin-vs-nguoi-choi-hsr', 'ong-noi-welt'],
    ['dung-la-billy-the-kid', 'sparkle-la-goat'],
    ['ellen-joe-muon-tan-ca', 'kuru-kuru-kururin'],
    ['nhiem-vu-hang-ngay', 'silver-wolf-hack-game'],
  ],
  jojo: [
    ['pillar-men-thuc-giac', 'i-giorno-giovanna-have-a-dream'],
    ['rerorerorero', 'gogogogo'],
  ],
  khoi: [
    ['dung-bao-gio-dao-thang-xuong', 'ban-che-tao'],
    ['da-lua-va-thep', 'ban-che-tao'],
    ['day-la-nether', 'toi-la-steve'],
    ['kim-cuong', 'sniffer-danh-hoi'],
    ['chet-vi-cat-roi', 'dung-nhin-vao-mat-enderman'],
    ['ban-che-tao', 'alex'],
  ],
  'lat-keo': [
    ['toi-cong-chuyen', 'ne-cuc-manh'],
    ['mission-failed', 'toi-biet-nhung-khong-the-chung-minh'],
    ['luon-leo', 'toi-co-the-lam-ca-ngay'],
    ['hu-hon-chim-en', 'dung-tuong-bo'],
    ['plot-twist', 'thang-doi'],
    ['plot-twist', 'aura-farming'],
    ['toi-cong-chuyen', 'toi-hoi'],
    ['plus-ultra', 'thua-doi'],
  ],
  lol: [
    ['all-chat-toxic', 'katarina-mains'],
    ['keo-truot-roi', 'lee-sin-da-nguoc'],
    ['report-jungle', 'ezreal-mains'],
  ],
  meo: [
    ['meo-ngoi-len-laptop', 'meo-o-banh-mi'],
    ['nuoc-ngoai-co-ma-ca-rong-viet-nam-co-ma-ca-meo', 'meo-den-di-ngang-duong'],
    ['goi-mai-khong-them-quay-lai', 'meo-bi-quat'],
    ['meo-vn', 'pate-thuong'],
    ['trulimero-trulicina', 'meo-xoay-vong-vong'],
    ['happy-happy-happy', 'meo-lac-dau-theo-nhac'],
  ],
  mixi: [
    ['alo-vu-ha-vu', 'toc-truong-like-manh'],
    ['au-mai-got', 'tuong-the-la-kinh-a'],
    ['au-mai-got', 'liem'],
    ['toc-truong-nhay-du', 'liem'],
    ['toc-truong-tu-ti-voi-hinh-anh', 'toc-truong-say-hi'],
  ],
  murica: [
    ['tieng-thet-dai-bang-hoi', 'florida-man'],
    ['don-vi-tu-do', 'storm-area-51-ho-khong-the-can-tat-ca-chung-ta'],
    ['bua-sang-kieu-my', 'florida-man'],
  ],
  naruto: [
    ['shinra-tensei', 'shannaro'],
    ['wake-up-to-reality', 'forgive-me-sasuke-maybe-some-other-time'],
    ['storm-area-51-ho-khong-the-can-tat-ca-chung-ta', 'gaara-cua-lang-cat'],
    ['killer-b-ya-fool', 'rock-lee-thao-ta'],
    ['sadness-and-sorrow', 'narutooo'],
  ],
  ngot: [
    ['thang-ngot-sybau', 'feat'],
  ],
  'one-piece': [
    ['going-merry-ve-voi-bien', 'toi-se-tro-thanh-vua-hai-tac'],
    ['nami-mat-beri', 'cam-on-vi-da-yeu-thuong-em'],
  ],
  pokemon: [
    ['giao-su-oak-chau-la-trai-hay-gai', 'liem'],
    ['giao-su-oak-chau-la-trai-hay-gai', 'liem'],
    ['metapod-dung-harden', 'tha-tim-bang-co-bap'],
    ['metapod-dung-harden', 'anh-em-oi'],
    ['it-s-not-very-effective', 'pikachu-khong-chiu-vao-bong'],
    ['magikarp-dung-splash', 'ash-mai-mai-10-tuoi'],
    ['gotta-catch-em-all', 'sudowoodo-gia-lam-cay'],
    ['who-s-that-pokemon', 'bam-b-huy-tien-hoa'],
  ],
  reels: [
    ['tiktok-dang-dan-tro-thanh-instagram', 'tiktok-xung-dang-giai-nobel-khoa-hoc'],
    ['meme-that-nghiep-danh-cho-nhung-nguoi-that-nghiep', 'xem-tiktok-viet-nam-vi-toi-la-mot-doomscroller-noi-loan'],
    ['nhung-khoanh-khac-cu-nhung-kim-cuong', 'xem-tiktok-da-giup-toi-co-iphone-16'],
  ],
  sekai: [
    ['kaito-sekai-xu-so-dieu-ky', 'mafuyu-mat-vo-hon'],
    ['rot-combo-o-not-cuoi', 'akito-va-the-mot-sao'],
    ['wonderhoy', 'toya-mat-full-combo'],
    ['nene-robo', 'shizuku-lac-duong'],
  ],
  'sinh-vien': [
    ['giao-vien-bi-chi-trich-vi-cham-0-diem-bai-thi-dung-ai', 'giang-duong'],
    ['hoc-den-khi-tan-da', 'di-hoc-ho'],
    ['sinh-vien-nuoi-meo', 'tan-sinh-vien'],
    ['si-tret', 'co-oi-em-om'],
    ['luu-ve-may', 'liem'],
    ['canh-tuong-thuc-te-khi-di-hoc', 'tha-tim-bang-co-bap'],
    ['tha-de-mo-hoi-roi-tren-sach-con-hon-nuoc-mat-roi-tren-bai-thi', 'liem'],
    ['diem-f-do-chot', 'sinh-vien-cay-dem'],
    ['co-oi-cho-em-chep-kip', 'iq-cang-cuc'],
    ['tach-mon', 'trung-tu'],
    ['kien-thuc-ki-quai-nay-da-duoc-tiep-thu', 'hoc-lai'],
  ],
  toang: [
    ['le-cung-deadline', 'phong-tro-8-met-vuong'],
    ['le-cung-deadline', 'coffin-dance'],
    ['hoi-sinh-sau-deadline', 'than-chet-hoc-sinh-tieu-hoc'],
    ['cot-song-cua-team', 'qua-la-met-moi'],
    ['deadline', 'mat-ngu'],
    ['toi-on', 'task-failed-successfully'],
    ['vo-tri', 'nam-phu-tot-bung-luon-thua'],
    ['vo-tri', 'toi-bi-ngu-dung-bat-toi-lam-gi'],
    ['thoi-xong', 'cuu'],
    ['luong-ve', 'mat-ngu'],
    ['chet-chum', 'ong-cua-boi-roi'],
    ['toi-on', 'ban-cung-phong-cung-chin-roi'],
  ],
  'tong-tai': [
    ['me-chong-cam-nam-ty-roi-xa-con-trai-toi', 'nu-chinh-trung-sinh'],
    ['mang-thai-bo-tron', 'cai-tat-giua-tiec-dinh-hon'],
    ['hon-uoc-tu-nho', 'sieu-ba-khi'],
    ['nu-nhan-co-da-thu-hut-su-chu-y-cua-toi', 'liem'],
    ['cai-tat-giua-tiec-dinh-hon', 'mang-thai-bo-tron'],
  ],
  'trieu-dinh': [
    ['ta-on-hoang-thuong', 'thi-chu-ne-ra', 2],
    ['sao-ke', 'meo-lich-su', 2],
    ['ke-gia-mao-chui-ong-thong-gio', 'hop-cac-tong', 2],
    ['loi-the-dia-hinh', 'tha-tim-bang-co-bap', 2],
    ['keo-dan-mat', 'meo-ha'],
    ['keo-dan-mat', 'goi-sen'],
    ['hop-cac-tong', 'meo-lac-dau-theo-nhac'],
    ['dinh-chieu-2-dieu-thuyen', 'keo-dan-mat'],
    ['thi-chu-ne-ra', 'hop-cac-tong'],
  ],
  'truyen-tranh': [
    ['xuat-ban-sach', 'tho-bay-mau-lam-giang-ho'],
    ['xuat-ban-sach', 'quynh-aka'],
    ['tho-bay-mau-timeline-cua-toi-co-gi', 'vang-va-xam'],
    ['ai-roi-cung-khac', 'nghe-loi-tho-kiep-nay-coi-nhu-bo'],
    ['ai-roi-cung-khac', 'goi-von-lam-phim-hoat-hinh'],
    ['ho-ten-tho-tho-ten-ho', 'muon-bung-chay'],
    ['ho-ten-tho-tho-ten-ho', 'tha-tim-bang-co-bap'],
    ['toi-ghi-nhan-su-no-luc-cua-em', 'tha-tim-bang-co-bap'],
    ['noi-lai-xem-nao', 'tha-tim-bang-co-bap'],
    ['en-quen-nao', 'hat-dau-do-hien-lanh-muon-thong-tri-ca-the-gioi'],
  ],
  vocaloid: [
    ['binks-sake', 'kagamine-rin'],
    ['world-is-mine', 'kaito-va-que-kem'],
    ['melt', 'miku-xoay-hanh-la'],
    ['ievan-polkka', 'rolling-girl'],
    ['mesmerizer', 'rolling-girl'],
  ],
  vtuber: [
    ['heart-heart-heart', 'wah'],
    ['heart-heart-heart', 'doog'],
  ],
  wrapped: [
    ['the-early-adopter', 'the-adventurer'],
    ['the-specialist', 'the-replayer'],
    ['collector', 'alchemist'],
    ['the-replayer', 'the-early-adopter'],
  ],
};

const rankFourSupport = ['gigachad', 'gigachad', 'tong-tai'];
const useRankFourSupport = new Set(['500bro', 'chiikawa', 'naruto', 'truyen-tranh', 'vocaloid', 'vtuber']);
const sampleExtraDecks: Record<string, string[]> = {
  acn: ['dinh-luat-thu-tu-cua-newton-ma-toi-khong-giai-thich-duoc', 'khoanh-khac-cat-toc-hoan-hao-15',
    'khoanh-khac-cat-toc-hoan-hao-15', 'megalive', ...rankFourSupport],
  'ai-hoi': ['seen-9-gio-truoc', 'seen-9-gio-truoc', 'rep-tin-nhan', 'rep-tin-nhan', 'ai-hoi-bo-truong', 'ai-hoi-bo-truong',
    'khong-ai-hoi', 'khong-ai-hoi', 'hoi-dong-khong-ai-hoi'],
  'ai-tech': ['biet-tuot', 'biet-tuot', 'may-ve-sau-ngon', 'may-ve-sau-ngon', 'tro-ly-ao', 'tro-ly-ao', ...rankFourSupport],
  brainrot: ['ca-map-sau-bom-giay', 'brainrot-hop-the', 'khi-chuoi-sieu-cap', 'anh-em-nem-bom', 'evil-neuro', 'hoi-dong-brainrot',
    'khuc-go-mua-ba-le', 'anh-em-nem-bom', 'evil-neuro', 'hoi-dong-brainrot', 'khuc-go-mua-ba-le'],
  doraemon: ['nhom-ban-pho-nobita', 'nhom-ban-pho-nobita', ...rankFourSupport],
  f1: ['drive-to-survive', 'drive-to-survive', 'drive-to-survive', ...rankFourSupport],
  mixi: [
    'mod-bo-toc', 'bo-toc-mixigaming', 'bo-toc-mixigaming', 'buoi-live-24-gio', 'buoi-live-24-gio', 'hai-anh-em-com-tam',
    'hi-anh-em-hen-mai-live', 'hi-anh-em-hen-mai-live', 'mixi-city', 'mixi-city', 'toc-truong', 'toc-truong', ...rankFourSupport,
  ],
  'sinh-vien': ['do-an-nhom-mot-nguoi-ganh', 'do-an-nhom-mot-nguoi-ganh', 'hoi-dong-cham-thi', 'hoi-dong-cham-thi',
    'lop-truong', 'lop-truong', ...rankFourSupport],
  toang: ['cham-zn-cuoi-tuan', 'cham-zn-cuoi-tuan', 'di-lam-nhu-di-day', 'di-lam-nhu-di-day', 'on-ma', 'on-ma',
    'that-lung-va-dep-lao', 'that-lung-va-dep-lao', 'toang-toan-tap'],
  'tong-tai': ['ba-dao-tong-tai', 'truy-the-hoa-tang-trang', 'ba-dao-tong-tai', 'truy-the-hoa-tang-trang',
    'ba-dao-tong-tai', 'truy-the-hoa-tang-trang', 'gigachad', 'tong-tai'],
  'trieu-dinh': ['meo-xoay-vo-cuc', 'meo-xoay-vo-cuc', 'hoang-thuong', 'hoang-thuong', 'meo-chin-mang', 'hoi-nguoi-on',
    'gigachad', 'tong-tai'],
};

/** 40 lá: lấy lá của hệ trước, bù bằng Trung Lập và các hệ hỗ trợ của bộ mẫu. Extra Deck lấy quái cùng hệ. */
function build(tag: string, variety = false, supportTags: string[] = [], db = CARD_DB): DeckList {
  const all = Object.values(db);
  const of = (t: string) => all.filter(c => c.tags.includes(t) && !isExtraDeckMonster(c));
  // Phép Dung hợp / Nghi lễ và quái Nghi lễ đứng đầu để không bị cắt khi hệ có hơn 40 lá
  const key = (c: CardDef) => (c.monsterType === 'ritual' || c.effects.some(e => e.actions?.some(a => a.type === 'fusionSummon' || a.type === 'ritualSummon')) ? 0 : 1);
  const themedMain = of(tag).sort((a, b) => key(a) - key(b));
  const themedExtra = all.filter(c => c.tags.includes(tag) && isExtraDeckMonster(c));
  const withCopies = (cards: CardDef[]) => variety
    ? [1, 2, 3].flatMap(n => cards.filter(c => (c.limit ?? 3) >= n).map(c => c.id))
    : cards.flatMap(copies);
  const filler = [...new Set(['trung-lap', ...supportTags].flatMap(of))].filter(c => !c.tags.includes(tag));
  const main = [...withCopies(themedMain), ...filler.flatMap(copies)].slice(0, 40);
  for (const [from, to, count = 1] of sampleMainSwaps[tag] ?? []) {
    const card = db[to];
    if (!card || isExtraDeckMonster(card)) continue;
    const room = (card.limit ?? 3) - main.filter(id => id === to).length;
    for (let n = 0; n < Math.min(count, room); n++) {
      const index = main.lastIndexOf(from);
      if (index < 0) break;
      main[index] = to;
    }
  }
  const extraCandidates = withCopies(themedExtra);
  const themed = extraCandidates.filter((id, index) =>
    tag !== 'hoi-ae' || id !== 'dong-nhu-kien' || index === extraCandidates.indexOf(id)).slice(0, 15);
  const extra = useRankFourSupport.has(tag) ? [...themed.slice(0, 12), ...rankFourSupport] : themed;
  const preferred = sampleExtraDecks[tag];
  const playable = main.map(id => HELD.get(id) ?? id);
  if (!preferred) return { main: playable, extra };

  const remaining = preferred.filter(id => db[id]);
  // Bù ô Extra bị trống bằng quái Extra còn chơi được của hệ.
  for (const id of themed) {
    if (remaining.length === preferred.length) break;
    const copiesInDeck = remaining.filter(cardId => cardId === id).length;
    if (copiesInDeck < (db[id].limit ?? 3)) remaining.push(id);
  }
  return { main: playable, extra: remaining };
}

export interface SampleDeck { id: string; name: string; tag: string; list: DeckList }
export type ExpansionDeckSpec = Omit<SampleDeck, 'list'> & { supportTags?: string[] };

const starters: Omit<SampleDeck, 'list'>[] = [
  { id: 'ai-hoi', name: 'Ai Hỏi', tag: 'ai-hoi' },
  { id: 'ca-khia', name: 'Cà Khịa', tag: 'ca-khia' },
  { id: 'toang', name: 'Toang', tag: 'toang' },
  { id: 'hoi-ae', name: 'Hội Anh Em', tag: 'hoi-ae' },
  { id: 'lat-keo', name: 'Lật Kèo', tag: 'lat-keo' },
];

const expansionDecks: ExpansionDeckSpec[] = [...EXPANSION_DECKS_13A, ...EXPANSION_DECKS_13B];

function phongAnDeck(): DeckList {
  const pieces = Object.values(CARD_DB).filter(card => card.tags.includes('phong-an')).map(card => card.id);
  // Bốc/tìm mảnh Phong Ấn, giữ sân bằng quái 4 sao và Bẫy trong lúc chờ đủ sáu lá.
  const support: [string, number][] = [
    ['goi-dong-bon', 1], ['tuyet-doi-dien-anh', 1], ['sao-ke', 3], ['den-thoi-do-quen-di', 2],
    ['popipo', 1], ['meo-bi-quat', 1], ['popipo', 1], ['an-thit-duong-tang-truong-sinh-bat-lao', 2],
    ['dinh-chieu-2-dieu-thuyen', 3], ['thi-chu-ne-ra', 2],
    ['liem', 3], ['tha-tim-bang-co-bap', 3], ['ta-da-toi', 3], ['gau-meo-rua-keo-bong', 2], ['toi-co-the-lam-ca-ngay', 1],
    ['dua-ti-lam-gi-cang', 2], ['sat-thu-kem-que', 3],
  ];
  return { main: [...pieces, ...support.flatMap(([id, n]) => Array<string>(n).fill(id))], extra: [...rankFourSupport] };
}

export const DECKS: SampleDeck[] = [
  ...starters.map(d => ({ ...d, list: build(d.tag) })),
  ...expansionDecks.filter(d => !HIDDEN_SYSTEMS.has(d.tag))
    .map(({ supportTags, ...d }) => ({ ...d, list: build(d.tag, true, supportTags) })),
  { id: 'phong-an', name: 'Phong Ấn', tag: 'phong-an', list: phongAnDeck() },
];

/** Bộ mẫu cho giải đấu nội bộ của hai hệ đang ẩn. */
export function hiddenSampleDecks(): { cards: Record<string, CardDef>; decks: SampleDeck[] } {
  const removed = new Set(REMOVED.values());
  const pool = new Map(Object.entries(CARD_DB));
  for (const [id, card] of valid) {
    if (!removed.has(id) && card.tags.some(tag => HIDDEN_SYSTEMS.has(tag))) pool.set(id, card);
  }
  const cards = Object.fromEntries([...pool].filter(([, card]) => supported(card, pool)));
  const hidden = [{ id: 'tong-tai', name: 'Tổng Tài' }, { id: 'acn', name: 'ACN' }];
  const decks = hidden.map(d => ({ ...d, tag: d.id, list: build(d.id, true, [], cards) }));
  return { cards, decks };
}
