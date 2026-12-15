import artLookup from './art-ids.json';

// Định danh qua các đợt đổi tên. Khóa thứ hai là ID mà gacha đã ghi trước khi dùng chung bảng này.
// Chỉ dùng các chuyển đổi 1:1 đã biết. Không suy diễn ID mới từ một tên hiển thị.
const renamed = [
  ['winner winner chicken dinner!', 'winner-winner-chicken-dinner', 'chien-thang-bua-toi-ga'],
  ['i am a star!', 'i-am-a-star', 'tenma-tsukasa-ngoi-sao-tuong-lai'],
  ['kanade và mì cốc', 'kanade-va-mi-coc', 'kanade-khong-ngu'],
  ['roundabout / to be continued', 'roundabout-to-be-continued', 'roundabout'],
  ['star platinum: ora ora ora', 'star-platinum-ora-ora-ora', 'yare-yare-star-platinum'],
  ['suicopath', 'suicopath', 'comet'],
  ['shut up and take my money!', 'shut-up-and-take-my-money', 'superchat-doc-ten'],
  ['neuro-sama — filtered.', 'neuro-sama-filtered', 'neuro-sama'],
  ['vedal the tutel', 'vedal-the-tutel', 'con-rua-lap-trinh'],
  ['i pulled a qiqi', 'i-pulled-a-qiqi', 'long-qiqi-den-pha-50-50-cua-ban'],
  ['herta — kuru kuru kururin', 'herta-kuru-kuru-kururin', 'herta-that-khong-phai-con-roi'],
  ['tung tung tung sahur', 'tung-tung-tung-sahur-2', 'meme-nay-se-lam-ban-thung-thung-thung-thung-sahur'],
  ['never gonna give you up', 'never-gonna-give-you-up', 'toi-ghet-loai-rickroll-moi-nay-tren-tiktok'],
  ['that’s enough internet for today', 'that-s-enough-internet-for-today', 'qua-du-reels-cho-ngay-hom-nay'],
  ['here we go again', 'here-we-go-again', 'tiktok-lai-chung-nao-tat-nay'],
  ['pepe silvia', 'pepe-silvia', 'video-nay-rat-meme-chi-la-toi-khong-chung-minh-duoc-dieu-do'],
  ['job application jumpscare', 'job-application-jumpscare', 'meme-that-nghiep-danh-cho-nhung-nguoi-that-nghiep'],
  ['give yuumi a gun', 'give-yuumi-a-gun', 'yuumi-bam-dong-doi'],
  ['oldest anarchy server in minecraft', 'oldest-anarchy-server-in-minecraft', '2b2t-server-khong-luat-le'],
] as const;
const names = new Map<string, string>([
  // X1–X6 dùng chung tên nhân vật mới. Các bộ và băng cũ vẫn lưu cùng sáu ID.
  ['vũ công người brazil', 'ke-nhay-mua-bi-phong-an'],
  ['tay phải của vũ công người brazil', 'tay-phai-cua-ke-nhay-mua'],
  ['tay trái của vũ công người brazil', 'tay-trai-cua-ke-nhay-mua'],
  ['chân phải của vũ công người brazil', 'chan-phai-cua-ke-nhay-mua'],
  ['chân trái của vũ công người brazil', 'chan-trai-cua-ke-nhay-mua'],
  ['phần giữa của vũ công người brazil', 'phan-giua-cua-ke-nhay-mua'],
  ['thì? :)', 'thi-mat-cuoi'],
  ['ゴゴゴゴ', 'gogogogo'],
  ['we look like a bunch of w*nkers', 'we-look-like-a-bunch-of-wnkers'],
]);
for (const [name, , id] of renamed) names.set(name, id);

export function catalogIdentity(name: string, code: string, fallback: string): string {
  const key = name.trim().toLowerCase();
  // Hai lá khác nhau trùng tên sau đợt duyệt 07/12. Bảng Brainrot dùng 3 hoặc BR-03.
  if (key === 'tung tung tung sahur' && code !== 'RL3') return 'tung-tung-tung-sahur';
  return names.get(key) ?? fallback;
}

export const RENAMED_IDS: Readonly<Record<string, string>> = Object.freeze({
  '': 'gogogogo', 'thi-2': 'thi-mat-cuoi',
  ...Object.fromEntries(renamed.map(([, oldId, id]) => [oldId, id])),
});

// Các lá liên kết còn chơi được. Nhãn hệ phụ đã ẩn trong văn bản không phải hệ chính.
export const CROSSOVER_TAGS = new Map<string, string[]>([
  ['LC2', ['meo']], ['DD19', ['dau-do']], ['GI21', ['genshin']], ['CS14', ['cs']],
  ['RL3', ['reels', 'brainrot']],
]);

export const PENDING_ART: ReadonlySet<string> = new Set(['BD12', 'TN12']);
export function artId(id: string): string {
  return Object.hasOwn(artLookup, id) ? artLookup[id as keyof typeof artLookup] : id;
}
export function waitingForArt(id: string): boolean {
  return id === 'tam-anh-may-man-cua-nguoi-ham-mo' || id === 'mot-ngay-tram-ho-mot-doi-doi-ta';
}
