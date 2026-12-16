import aliases from '../../arena/data/print-aliases.json';

export const fold = (s: string) => s.normalize('NFD').replace(/\p{M}/gu, '').replace(/đ/gi, 'd').toLowerCase();

const pieces = new Set(Object.keys(aliases).filter(code => /^X[1-6]$/.test(code)));
const exact = new Map<string, Set<string>>();
function register(title: string, codes: Set<string>) {
  exact.set(title.toLowerCase(), codes);
  exact.set(fold(title), codes);
}

// US18 nhắc tên Vũ Công trong hiệu ứng và cùng lấy cảm hứng từ Ricardo.
register('Vũ Công Người Brazil', pieces);
register('Kẻ Nhảy Múa', pieces);
register('Ricardo Milos', new Set([...pieces, 'US18']));
for (const [code, title] of Object.entries(aliases)) {
  const piece = new Set([code]);
  register(title, piece);
  if (title.includes(' của ')) register(title.replace(' của ', ' '), piece);
}

// Chỉ đối chiếu mã trong kết quả được phép xem. Tên cũ không đi vào dữ liệu lá hay bản lưu.
export function printMatcher(query: string): (code: string, textMatch: boolean) => boolean {
  const needle = query.normalize('NFC').toLowerCase().trim().replace(/\s+/g, ' ');
  const group = exact.get(needle);
  if (group) return code => group.has(code);
  if (!needle) return (_, textMatch) => textMatch;
  const codes = new Set<string>();
  const folded = fold(needle) === needle;
  for (const [code, title] of Object.entries(aliases)) {
    const name = folded ? fold(title) : title.toLowerCase();
    if ((' ' + name).includes(' ' + needle)) codes.add(code);
  }
  return (code, textMatch) => textMatch || codes.has(code);
}
