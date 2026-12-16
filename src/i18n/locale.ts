// Trình bày thuần túy. Không import máy luật, ghi bộ bài hay thay câu nhật ký gốc.
import common from '../../arena/data/i18n/common.json';
import web from './interface.json';

export const languages = {
  vi: 'Tiếng Việt', en: 'English', ja: '日本語', ko: '한국어',
  'zh-Hans': '简体中文', 'zh-Hant': '繁體中文', 'es-419': 'Español (Latinoamérica)',
  'pt-BR': 'Português (Brasil)', fr: 'Français', de: 'Deutsch', it: 'Italiano',
} as const;
export type Language = keyof typeof languages;
type Strings = Record<string, string>;
export const preference = 'meme-duel:language';
const entries = { ...common.messages, ...web };
// Tên tộc chỉ dịch trong dòng phân loại. “Hoàng Thượng”, “Khối”… cũng
// có thể là tên in trên lá hay tên bộ mà người chơi dùng để tra cứu.
const ui = new Map<string, string[]>(), races = new Map<string, string[]>();
for (const [key, row] of Object.entries(entries)) (key.startsWith('race.') ? races : ui).set(row[0]!, row);
const variants = new Map([...ui.values()].map(row => [row[0]!.toLocaleLowerCase('vi'), row]));
const aliases: Record<string, string> = {
  'Huỷ': 'Hủy', 'Xoá': 'Xóa', 'Hoà': 'Hòa', 'Hoà.': 'Hòa', 'Trống.': 'Trống',
  'Luật chơi tóm tắt': 'Luật chơi (tóm tắt)', 'Nhật ký trận': 'Nhật ký', 'Chơi với bạn': 'Đấu với bạn',
  'Đổi sang thế công': 'Chuyển sang công', 'Đổi sang thế thủ': 'Chuyển sang thủ', 'Lật lên': 'Triệu hồi lật',
  'Tấn công trực tiếp': 'Đánh trực tiếp', 'Synchro': 'Đồng bộ', 'Đồng bộ (Synchro)': 'Đồng bộ',
  'Extra Deck': 'Bộ phụ', 'Main Deck': 'Bộ chính', 'Chain': 'Chuỗi', 'Scale': 'Thang',
  'Mã 6 ký tự': 'Nhập mã 6 ký tự', 'Chép mã': 'Sao chép', 'Đã chép ✓': 'Đã sao chép',
  'Chuẩn bị': 'Chờ', 'Quái vật': 'Quái', 'Bài trên tay': 'Tay bài',
};
const rowOf = (s: string) => ui.get(s) ?? (Object.hasOwn(aliases, s) ? ui.get(aliases[s]!) : undefined);
let active: Language = 'vi';
let column = 0;
let extra: Strings = Object.create(null);
let request = 0;
const subscribers = new Set<() => void>();

export function language(): Language { return active; }
export function supported(raw: unknown): raw is Language {
  return typeof raw === 'string' && Object.hasOwn(languages, raw);
}
export function readPreference(): Language {
  try {
    const raw = localStorage.getItem(preference);
    if (supported(raw)) return raw;
  } catch { /* Có thể đang chặn lưu trữ. */ }
  return 'vi';
}
export function onLanguageChange(run: () => void): () => void {
  subscribers.add(run);
  return () => subscribers.delete(run);
}
export function label(key: keyof typeof entries, code = active): string {
  return entries[key][common.locales.indexOf(code)] ?? entries[key][0]!;
}
export function interpolate(pattern: string, args: readonly (number | string)[]): string {
  return pattern.replace(/\{(\d+)\}/g, (token, i) => String(args[Number(i)] ?? token));
}
// Chỉ chọn biến thể số ít đã biên tập cho chính câu này. Tránh sửa
// chuỗi “1” trong tên lá, tên người chơi hoặc mã bộ.
const singular = new Set(Object.entries(web).filter(([id]) => id === 'packs.one' || id.startsWith('one.')).map(([, row]) => row[0]));
export function message(source: string, args: readonly (string | number)[]): string {
  if (active !== 'vi') for (const [i, value] of args.entries()) {
    if (value !== 1 && value !== '1') continue;
    const one = source.replace('{' + i + '}', '1');
    if (singular.has(one)) return word(one);
  }
  return word(source);
}
export function format(source: string, ...args: (string | number)[]): string {
  return interpolate(message(source, args), args);
}
// Tên lá, tên hệ, chuỗi người chơi tự nhập được giữ nguyên ở nơi gọi.
export function word(source: string): string {
  if (active === 'vi' || !source) return source;
  const known = rowOf(source);
  if (known) return known[column]!;
  if (Object.hasOwn(extra, source)) return extra[source]!;
  const loose = source.length < 42 ? variants.get(source.toLocaleLowerCase('vi')) : undefined;
  return loose?.[column] ?? source;
}

export function typeName(source: string): string {
  return races.get(source)?.[column] ?? word(source);
}

// Mỗi tiếng có một tập lời bổ sung riêng, chỉ tải tập được chọn.
// Chọn liên tiếp không cho phép yêu cầu hoàn tất muộn ghi đè lựa chọn mới.
const packs = import.meta.glob<Strings>('./locales/*.json', { import: 'default' });
export async function selectLanguage(code: string, save = true): Promise<boolean> {
  if (!supported(code)) return false;
  const version = ++request;
  const load = packs['./locales/' + code + '.json'];
  let table: Strings = Object.create(null);
  if (code !== 'vi') {
    if (!load) return false;
    try { table = await load(); } catch { return false; }
  }
  if (version !== request) return false;
  active = code;
  column = common.locales.indexOf(active);
  extra = table;
  if (save) {
    try { localStorage.setItem(preference, code); } catch { /* Vẫn dùng được trong trang đang mở. */ }
  }
  subscribers.forEach(run => run());
  return true;
}
