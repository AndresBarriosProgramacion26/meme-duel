import { SPELL_SUB, TRAP_SUB } from '../ui/card/labels';
import { format, interpolate, language, message, typeName, word } from './locale';

// Khớp trọn thông báo của giao diện hoặc nhật ký. Không thay từng từ trong tên,
// bình luận, đường dẫn, mô tả hiệu ứng hay dữ liệu mà máy luật sẽ đọc lại.
function templates(list: readonly string[]) {
  const escape = (s: string) => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  const compiled = list.map(source => {
    const pieces = source.split(/\{\d+\}/);
    const first = pieces.filter(Boolean).sort((a, b) => b.length - a.length)[0]!;
    const pattern = pieces.map(escape).join('(.{1,160}?)');
    return { source, first, re: new RegExp('^' + pattern + '$', 'u') };
  }).sort((a, b) => b.first.length - a.first.length);
  return (s: string) => {
    if (s.length > 520) return;
    for (const p of compiled) {
      if (!s.includes(p.first)) continue;
      const m = s.match(p.re);
      if (m) return { source: p.source, values: m.slice(1) };
    }
  };
}

const prompt = templates([
  '{0} nguyên liệu Xyz', '{0} counter', 'Hiện {0} / {1} lá', 'Hệ {0}', 'Độ hiếm {0}', 'Meme gốc: {0}',
  '{0} dòng trong file bài không đọc được (để soát lại markdown)', 'Đang là lượt của {0}.',
  'gây {0} sát thương', 'bốc {0} lá', 'hồi {0} LP', '1 quái +{0} ATK cho tới hết lượt',
  'Mỗi pack {0} Like, {1} lá. Lá 8 chắc chắn từ R. Bảo hiểm: SR+ chắc chắn sau',
  'Lá còn thiếu (chưa đủ {0} bản). Bấm để tạo.', 'Bạn có {0} ✨', 'Bụi Meme ✨ {0}',
  'Phá {0} bản dư quá 3 (giữ bản có finish)', '{0} · {1} lá mới', '{0} đầu hàng.',
  'Ván dưới {0} lượt nên không tính thưởng.', 'Hết trần Like hôm nay rồi, vẫn được +{0} XP Pass.',
  'Lá tự tạo "{0}" trùng id "{1}" với lá đã có.', 'Không bắt đầu được trận: {0}', 'Mất kết nối: {0}',
  '{0}: Main Deck phải có 40–60 lá (đang có {1}).', '{0}: Extra Deck tối đa 15 lá (đang có {1}).',
  '{0} cần đổi lá “{1}” đang tạm rút.', '{0}: "{1}" là lá Extra Deck, không được nằm trong Main Deck.',
  '{0}: "{1}" không phải lá Extra Deck.', '{0}: không có lá "{1}".', '{0}: "{1}" chỉ được {2} bản (đang có {3}).',
  'Vật tế của {0} không hợp lệ.', 'Không xem được: {0}', '{0} không thể Triệu hồi thường.',
  '{0} không thể tấn công trực tiếp.', 'Hành động "{0}" chưa được hỗ trợ.', 'Loại lựa chọn "{0}" chưa được hỗ trợ.',
  'Tế để úp "{0}".', 'Tế để triệu hồi "{0}".',
  'Mã phòng có 6 ký tự (mới nhập {0}).', 'Mã phòng có 6 ký tự chữ/số (đang có {0}).',
  'Đang vào phòng {0}…', '{0} dùng {1} lá tự tạo', 'Lỗi kết nối: {0}',
  'Mũi tên {0}', 'Đã lưu "{0}" (mockup).', '“{0}” đang tạm rút. Hãy chọn lá khác.',
  '"{0}" đã đủ {1} bản.', 'Bạn chỉ có {0} bản "{1}". Mở pack hoặc tạo bằng Bụi để có thêm.',
  'Bạn chưa có "{0}". Mở pack hoặc tạo bằng Bụi ở Cửa hàng.',
  'Extra Deck đã đủ {0} lá.', 'Bộ chính đã đủ {0} lá.', 'Bộ chính còn thiếu {0} lá (tối thiểu {1}).',
  'Bộ hợp lệ ✓ {0} lá chính, {1} lá Extra.', 'Tạm rút · Đang có {0} bản. Chưa thể thêm vào bộ.',
  '{0} đang tạm rút. Bạn có {1} bản.', '{0}: {1}/{2} bản trong bộ (đang có {3}). Enter để thêm, Delete để bớt.',
  '{0}: chưa sở hữu.', 'Còn {0} lá nữa: gõ tên hoặc lọc hệ để thu hẹp.', 'Bớt 1 {0}', 'Thêm 1 {0}',
  'Chưa lưu được: bộ chính chưa đủ {0} lá.', 'Tay {0} · Bộ {1} · Mộ {2}', 'Tay đối thủ, {0} lá úp',
  'Bạn đặt "{0}" vào ô Pendulum.', 'Bạn lật "{0}".', 'Bạn kích hoạt hiệu ứng của "{0}".',
  'Bạn triệu hồi thường "{0}".', 'Giải CL{0}: "{1}".', 'Mục tiêu: "{0}".', 'Tấn công bằng "{0}"',
  'còn {0} lá, thứ tự bị giấu.', '{0} lá úp.', 'Lượt {0} bắt đầu.', 'Lượt {0}: tới lượt bạn.', '{0} giây',
  '(tế {0})', 'Kích hoạt (hiệu ứng {0})', 'Chọn {0} quái để tế', 'Hiệu ứng {0}',
  'Hiệu ứng của "{0}" có thể kích hoạt.', 'Triệu hồi nhóm ({0})', 'Lựa chọn {0}', 'Ô quái {0}',
  '{0} lá, không xem được.', 'Chọn {0}.', 'Thắng trận +{0}', 'Thua trận +{0}',
  'Nhiệm vụ ngày +{0} ({1}/{2})', 'Đã có {0}/{1}', 'Mở 1 · {0}',
  'Pack theo hệ không đủ bậc nào thì rơi xuống bậc thấp hơn gần nhất. Bảo hiểm: {0} pack không SR → lá 8 thành SR; {1} pack không UR → lá 8 thành UR.',
  'Đã nhận bộ {0}. Xem ở Bộ sưu tập.', 'Xem thêm ({0} lá)', 'Lá úp {0}. Bấm để lật',
  '{0}, UR. Bấm để tiếp tục', '{0} lá mới · {1} lá có finish', 'Đã phá, +{0} ✨',
  'Tạo 1 bản · {0} ✨', 'Gồm {0} lá thuộc mọi hệ', 'Chỉ lá mang tag {0}', 'Chỉ lá hệ {0}',
]);

const events = templates([
  '{0} được Triệu hồi thường thêm lần nữa và bật live.', '{0} cho hiệu ứng có thời hạn kết thúc sớm.',
  '{0}: lựa chọn 1 trả {1} LP, lựa chọn 2 bỏ qua và bị vô hiệu.', 'Bắt đầu ván. Người chơi {0} đi trước.', 'Lượt {0}: Người chơi {1}.', 'Người chơi {0} kích hoạt {1}.',
  'Người chơi {0} úp một quái.', 'Người chơi {0} úp một lá Phép/Bẫy.', 'Người chơi {0} bỏ qua.',
  'Người chơi {0} có {1} lá trên tay, phải bỏ {2} lá.', 'Người chơi {0} tung đồng xu: {1}.',
  'Người chơi {0} bỏ {1} lá.', 'Người chơi {0} lật khi Lướt: {1}.', 'Người chơi {0} xem {1}.',
  'Người chơi {0} hồi {1} LP.', 'Người chơi {0} nhận {1} sát thương chiến đấu.', 'Người chơi {0} nhận {1} sát thương.',
  'Người chơi {0} mất {1} LP do Thiêu Đốt.', 'Người chơi {0} trả 500 LP để gỡ C4.',
  'Người chơi {0} mất {1} LP do counter cuối lượt.', 'Người chơi {0} mất {1} LP theo Định Luật Bảo Toàn.',
  'Người chơi {0} bỏ {1} counter {2} thay {3} sao vật tế.', 'Người chơi {0} trả {1} LP để triệu hồi thường.',
  'Người chơi {0} Triệu hồi Dung hợp tiếp xúc {1}.', 'Người chơi {0} Triệu hồi Dung hợp {1}.',
  'Người chơi {0} dùng {1} nguyên liệu Link.', 'Người chơi {0} Triệu hồi Link {1}.',
  'Người chơi {0} kích hoạt {1} vào Vùng Pendulum.', 'Người chơi {0} Triệu hồi Pendulum {1}.',
  'Người chơi {0} tế {1} vật tế.', 'Người chơi {0} Triệu hồi Nghi lễ {1}.', 'Người chơi {0} tế {1} quái.',
  'Người chơi {0} Triệu hồi thường {1}.', 'Người chơi {0} Triệu hồi lật {1}.', 'Người chơi {0} đổi {1} sang thế {2}.',
  'Người chơi {0} gửi {1} nguyên liệu Synchro khỏi sân.', 'Người chơi {0} Triệu hồi Synchro {1}.',
  'Người chơi {0} gắn {1} nguyên liệu Xyz.', 'Người chơi {0} Triệu hồi Xyz {1}.', 'Người chơi {0} thắng!',
  'Người chơi {0} bỏ lần bốc ở Draw Phase.', 'Người chơi {0} Triệu hồi đặc biệt {1} từ tay.',
  '{0} tấn công trực tiếp Người chơi {1}.', '{0} tấn công {1}.', '{0} bị phá huỷ trong chiến đấu.',
  '{0} bị lật ngửa.', '{0} không tấn công nữa.', '{0} chuyển sang tấn công trực tiếp.',
  '{0} chuyển sang tấn công {1}.', 'C4 phát nổ, phá huỷ {0}.', 'Công khai {0}.',
  'Hiệu ứng của {0} bị vô hiệu.', 'Hiệu ứng của {0} được hẹn lại ở End Phase.', '{0} bị phá huỷ.',
  '{0} không đủ mục tiêu, kích hoạt thất bại.', 'Việc triệu hồi {0} bị vô hiệu.', '{0} lỡ thời điểm.',
  'Hiệu ứng của {0} (Người chơi {1}) được kích hoạt.', 'Hiệu ứng của {0} không kích hoạt được.',
  '{0} bị phá thay cho {1}.', '{0} trang bị cho {1}.', '{0} được dùng để thay cho việc phá huỷ.', '{0} kích hoạt.',
]);

// Trả về nguyên văn do engine cấp cho tiếng Việt. Ở các tiếng khác, dịch câu
// trước khi điền tên để tên kiểu "Thủ", "Mới" hoặc "{0}" vẫn là tên người.
export function eventText(raw: string, player: (seat: number) => string): string {
  const seats = (source: string) => source.replace(/[Nn]gười chơi ([12])/g, (_, n) => player(Number(n) - 1));
  if (language() === 'vi') return seats(raw);
  const phase = /^Pha (.+)\.$/u.exec(raw);
  if (phase) return phaseName(phase[1]!, true);
  const hit = events(raw);
  if (!hit) return seats(word(raw));
  const { source, values } = hit;
  let text = message(source, values);
  for (const m of source.matchAll(/Người chơi \{(\d+)\}/g)) {
    const index = Number(m[1]);
    if (!/^[12]$/.test(values[index]!)) continue;
    const placeholder = '{' + index + '}';
    const playerLabel = word('Người chơi {0}').replace('{0}', placeholder);
    const name = player(Number(values[index]) - 1);
    if (text.includes(playerLabel)) text = text.replace(playerLabel, placeholder);
    else if (text.includes(m[0])) text = text.replace(m[0], placeholder);
    else if (text.includes(playerLabel.replace(' ', ''))) text = text.replace(playerLabel.replace(' ', ''), placeholder);
    // Giữ chủ ngữ ngôi thứ ba như trong mẫu câu ngoại ngữ (Player 1
    // activates…, Spieler 1 aktiviert…). Tên người chơi được điền sau.
    values[index] = format('Người chơi {0}', values[index]!) + ' (' + name + ')';
  }
  if (source.endsWith('sang thế {2}.')) values[2] = word(values[2]!);
  if (source.includes('tung đồng xu')) values[1] = word(values[1]!);
  if (values[1] === 'một quái úp') values[1] = word(values[1]);
  return interpolate(text, values);
}

function phaseName(name: string, log = false): string {
  const source = 'Pha ' + (name === 'Chuẩn bị' ? 'Chờ' : name);
  const full = word(source);
  if (full === source) return format(log ? 'Pha {0}.' : 'Pha {0}', word(name));
  if (!log) return full;
  return full + (['ja', 'zh-Hans', 'zh-Hant'].includes(language()) ? '。' : '.');
}

function heading(raw: string): string {
  // "Meme Duel · Kho bài" và dấu ⭐, mũi tên… là phần trang trí bên ngoài nhãn.
  const prefixed = /^(Meme Duel · |🃏 |📚 |✏️ |🤖 |🔒 |→ |✓ |[1-5] |Bot · )(.+)$/u.exec(raw);
  if (prefixed) return prefixed[1] + phrase(prefixed[2]!);
  const symbol = /^(.+?)( [∞✚⛰⚡✦⊕↯⏭]| ✓|:| ·)$/u.exec(raw);
  if (symbol) return phrase(symbol[1]!) + symbol[2];
  if (raw.includes(' · ')) return raw.split(' · ').map(phrase).join(' · ');
  const stats = /^(Sao|Hạng|Extra|Scale|Chain|Lượt|Scale trái|Scale phải) (\d+)(.*)$/u.exec(raw);
  if (stats?.[1] === 'Lượt') return format('Lượt {0}', stats[2]!) + stats[3];
  if (stats) return word(stats[1]!) + ' ' + stats[2] + stats[3];
  if (raw.startsWith('Thuộc tính ')) return word('Thuộc tính') + ' · ' + word(raw.slice('Thuộc tính '.length));
  if (raw.includes(' / ')) return raw.split(' / ').map(word).join(' / ');
  return raw;
}

// Trên mặt lá, ký hiệu thuộc nút riêng. Tra cùng cụm với bộ lọc để
// giữ đúng giới từ, giống và cách ghép từ (ví dụ “Contre-Piège”).
const symbols = /\s*[∞✚⛰⚡✦⊕↯]\s*$/u;
const subtypes = new Map<string, string>();
for (const [kind, labels] of [['Phép', SPELL_SUB], ['Bẫy', TRAP_SUB]] as const) {
  for (const value of Object.values(labels)) subtypes.set(kind + ' ' + value.replace(symbols, ''), kind + ' ' + value);
}

export function cardType(raw: string): string {
  const bracket = raw.startsWith('['), end = raw.endsWith(']');
  const core = raw.slice(bracket ? 1 : 0, end ? -1 : undefined);
  let out = core;
  const exact = subtypes.get(core);
  if (exact) out = word(exact).replace(symbols, '');
  else if (core.includes(' / ')) out = core.split(' / ').map(typeName).join(' / ');
  else {
    const match = /^(Quái|Phép|Bẫy) (.+?)( Pendulum)?([ ∞✚⛰⚡✦⊕↯]*)$/u.exec(core);
    if (match) {
      const [, type, sub, pendulum, symbol] = match;
      const adjectives = [pendulum && word('Pendulum'), word(sub!)].filter(Boolean);
      const noun = word(type!);
      const lang = language();
      const cjk = ['ja', 'zh-Hans', 'zh-Hant'].includes(lang);
      const suffix = ['fr', 'it', 'es-419', 'pt-BR'].includes(lang);
      if (lang === 'de' && type === 'Phép' && sub === 'Nhanh') out = word(sub!);
      else out = (suffix ? [noun, ...adjectives] : [...adjectives, noun]).join(cjk ? '' : lang === 'de' ? '-' : ' ');
      out += symbol;
    } else out = heading(core);
  }
  return (bracket ? '[' : '') + out + (end ? ']' : '');
}

export function phrase(raw: string): string {
  if (language() === 'vi' || !raw || !/\p{L}/u.test(raw)) return raw;
  const direct = word(raw);
  if (direct !== raw) return direct;
  if (raw.includes('\n\n')) return raw.split('\n\n').map(word).join('\n\n');
  const pile = /^(Bộ|Extra|Mộ|Loại bỏ) (của bạn|đối thủ): (\d+) lá$/u.exec(raw);
  if (pile) return format('{0} của {1}: {2} lá',
    word(pile[1] === 'Extra' ? 'Bộ phụ' : pile[1]!), word(pile[2] === 'của bạn' ? 'Bạn' : 'Đối thủ'), pile[3]!);
  if (raw.endsWith(' (úp)')) return format('{0} (úp)', raw.slice(0, -5));
  if (raw.length > 520) return raw;
  const choice = prompt(raw);
  if (choice) {
    if (choice.source === 'Mũi tên {0}') return format(choice.source, word(choice.values[0]!));
    return format(choice.source, ...choice.values);
  }
  const copies = /^(\d+) lá(?: · (.+))?$/u.exec(raw);
  if (copies) return copies[2] ? format('{0} lá · {1}', copies[1]!, copies[2]) : format('{0} lá', copies[1]!);
  const stars = /^(\d+) sao$/u.exec(raw);
  if (stars) return format('{0} sao', stars[1]!);
  const pack = /^Mở (Hệ .+|Gói .+)$/u.exec(raw);
  if (pack) return format('Mở {0}', phrase(pack[1]!));
  const leading = /^(· |10 × )(.+)$/u.exec(raw);
  if (leading) return leading[1]! + phrase(leading[2]!);
  const set = /^đợt (.+)$/u.exec(raw);
  if (set) return format('đợt {0}', set[1]!);
  const act = /^(Triệu hồi|Úp) (\(tế \d+\))$/u.exec(raw);
  if (act) return word(act[1]!) + ' ' + phrase(act[2]!);
  const payment = /^(Triệu hồi|Triệu hồi đặc biệt) (\(−\d+ .+\))$/u.exec(raw);
  if (payment) {
    const named = /^\(−(\d+) (Donate|Khoáng)\)$/u.exec(payment[2]!);
    const cost = named ? '(' + format('−{0} ' + named[2], named[1]!) + ')' : payment[2]!;
    return word(payment[1]!) + ' ' + cost;
  }
  const summon = /^Triệu hồi (Link|Xyz|Synchro|Nghi lễ|Dung hợp|Pendulum)$/u.exec(raw);
  if (summon) return format('Triệu hồi {0}', word(summon[1]!));
  const scale = /^Đặt Scale (\d+) bên (trái|phải)$/u.exec(raw);
  if (scale) return format('Đặt Scale {0} bên {1}', scale[1]!, word(scale[2]!));
  const zone = /^Ô Extra (trái|phải)$/u.exec(raw);
  if (zone) return format('Ô Extra {0}', word(zone[1]!));
  const phase = /^(Sang )?[Pp]ha (.+)$/u.exec(raw);
  if (phase) return phase[1] ? format('Sang pha {0}', phaseName(phase[2]!)) : phaseName(phase[2]!);
  const ask = /^Kích hoạt trước khi sang (.+)\?$/u.exec(raw);
  if (ask) return format('Kích hoạt trước khi sang {0}?', phrase(ask[1]!));
  const pick = /^(.*)chọn (\d+(?:–\d+)?)\.$/u.exec(raw);
  if (pick) return pick[1] + format('Chọn {0}.', pick[2]!);
  if (raw.includes(' · ') && /^(Quái |Phép |Bẫy |Ô quái )/.test(raw)) return raw.split(' · ').map(phrase).join(' · ');
  if (/^(\[|Quái |Phép |Bẫy )/.test(raw)) return cardType(raw);
  return heading(raw);
}
