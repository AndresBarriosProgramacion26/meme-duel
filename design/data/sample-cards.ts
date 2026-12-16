// ~28 lá chép tay từ docs/card-list-v1.md để soát khung. Dữ liệu giả cho mockup, không phải nguồn dữ liệu thật.
import type { CardView } from '../../src/ui/card';

const AH = { attribute: 'light', race: 'Người Hóng', tags: ['ai-hoi'] } as const;
const LK = { attribute: 'dark', race: 'Dân Quay Xe', tags: ['lat-keo'] } as const;
const CK = { attribute: 'fire', race: 'Anh Hùng Bàn Phím', tags: ['ca-khia'] } as const;
const TG = { attribute: 'water', race: 'Dân Văn Phòng', tags: ['toang'] } as const;
const AE = { attribute: 'earth', race: 'Anh Em Xã Hội', tags: ['hoi-ae'] } as const;
const NT = { attribute: 'wind', race: 'Dân Mạng', tags: [] as string[] } as const;

export const CARDS: CardView[] = [
  // ---- quái thường / hiệu ứng ----
  { id: 'hoi-gi-noi-nay', name: 'Hỏi gì nói nấy', kind: 'monster', monsterType: 'normal', level: 4, atk: 1900, def: 1200, ...AH, tags: ['ai-hoi'], flavor: 'Người duy nhất trả lời khi không ai hỏi.' },
  { id: 'vo-tri', name: 'Vô tri', kind: 'monster', monsterType: 'normal', level: 4, atk: 1900, def: 0, ...TG, tags: ['toang'], flavor: 'Không nghĩ gì cả.' },
  { id: 'ai-hoi-q', name: 'Ai hỏi?', kind: 'monster', monsterType: 'effect', level: 4, atk: 1700, def: 1000, ...AH, tags: ['ai-hoi'], text: 'Khi được triệu hồi: chọn 1 lá úp của đối thủ; lá đó không thể kích hoạt cho tới hết lượt kế tiếp.' },
  { id: 'thi', name: 'Thì?', kind: 'monster', monsterType: 'effect', level: 4, atk: 1000, def: 2000, ...CK, tags: ['ca-khia'], text: 'Nếu có thể tấn công, quái đối thủ phải tấn công lá này. Nếu bạn điều khiển lá :) — lá này +2000 ATK.' },
  { id: 'chan-luon', name: 'Chặn luôn', kind: 'monster', monsterType: 'effect', level: 5, atk: 2100, def: 1200, ...AH, tags: ['ai-hoi'], text: 'Khi được triệu hồi: loại bỏ 1 lá trong mộ đối thủ; lượt này đối thủ không thể kích hoạt hiệu ứng trong mộ.' },
  { id: 'toang-roi', name: 'Toang rồi', kind: 'monster', monsterType: 'effect', tuner: true, level: 2, atk: 800, def: 400, ...TG, tags: ['toang'], text: 'Khi lá này vào mộ: bốc 1 lá.' },
  { id: 'mat-cuoi', name: 'Mặt cười :)', kind: 'monster', monsterType: 'effect', tuner: true, level: 1, atk: 300, def: 300, ...NT, tags: ['mat-cuoi'], text: 'Khi được triệu hồi: thêm 1 lá nhắc tới :) từ bộ lên tay.' },
  { id: 'cheems', name: 'Cheems', kind: 'monster', monsterType: 'effect', level: 3, atk: 500, def: 500, ...AE, tags: ['hoi-ae'], text: 'Khi bị phá: triệu hồi đặc biệt 1 "Swole Doge" từ bộ. "Bonk."' },
  { id: 'phong-an-dau', name: 'Vũ Công Người Brazil', kind: 'monster', monsterType: 'effect', level: 3, atk: 1000, def: 1000, attribute: 'divine', race: 'Dân Mạng', tags: [], text: 'Nếu bạn có lá này cùng "Tay Phải", "Tay Trái", "Chân Phải", "Chân Trái", "Phần Giữa" của Vũ Công Người Brazil trên tay: bạn thắng ván đấu.' },

  // ---- Pendulum ----
  { id: 'quay-xe', name: 'Quay xe', kind: 'monster', monsterType: 'effect', pendulum: true, pendulumScale: 2, level: 4, atk: 1500, def: 1500, ...LK, tags: ['lat-keo'], pendulumText: '1 lần/lượt: nếu LP bạn thấp hơn đối thủ, chọn 1 quái ngửa và hoán đổi ATK/DEF gốc của nó cho tới hết lượt.', text: 'Khi bị phá: đặt lá này vào ô Pendulum.' },
  { id: 'uno-reverse', name: 'Uno Reverse', kind: 'monster', monsterType: 'effect', pendulum: true, pendulumScale: 8, level: 5, atk: 2000, def: 1800, ...LK, tags: ['lat-keo'], pendulumText: '1 lần/lượt: lần đầu bạn nhận sát thương hiệu ứng mỗi lượt, đối thủ nhận thay.', text: 'Khi bạn nhận sát thương chiến đấu, gây cùng lượng đó cho đối thủ (1 lần/lượt).' },
  { id: 'sau-bay', name: '6-7', kind: 'monster', monsterType: 'effect', pendulum: true, pendulumScale: 6, level: 7, atk: 2500, def: 2000, ...NT, tags: [], pendulumText: 'Scale bên phải của lá này tính là 7.', text: 'Khi được triệu hồi, tung 1 xúc xắc. Ra 6: phá 1 lá của đối thủ. Ra 1: phá lá này.' },

  // ---- Extra Deck + Nghi lễ ----
  { id: 'thi-max-cap', name: 'Thì? Max cấp', kind: 'monster', monsterType: 'fusion', level: 7, atk: 2500, def: 2000, ...CK, tags: ['ca-khia'], text: '"Thì?" + 1 quái Cà Khịa. Quái đối thủ phải tấn công lá này. Khi gây sát thương chiến đấu: gây thêm 1000.' },
  { id: 'thi-cuoi', name: 'Thì? :)', kind: 'monster', monsterType: 'fusion', level: 8, atk: 3000, def: 3000, ...NT, tags: ['ca-khia', 'mat-cuoi'], text: '"Thì?" + "Mặt cười :)". Quái đối thủ phải tấn công lá này. Không bị phá bởi hiệu ứng.' },
  { id: 'cot-song', name: 'Cột sống của team', kind: 'monster', monsterType: 'ritual', level: 8, atk: 2800, def: 2600, ...TG, tags: ['toang'], text: 'Triệu hồi bằng "Lễ cúng deadline". 1 lần/lượt: triệu hồi đặc biệt 1 quái Toang từ mộ.' },
  { id: 'toang-toan-tap', name: 'Toang Toàn Tập', kind: 'monster', monsterType: 'synchro', level: 8, atk: 2800, def: 2200, ...TG, tags: ['toang'], text: '1 Tuner + 1+ quái không phải Tuner. Khi được Synchro Summon: triệu hồi đặc biệt 1 quái Toang từ mộ.' },
  { id: 'deadline-vo-tan', name: 'Deadline Vô Tận', kind: 'monster', monsterType: 'synchro', level: 10, atk: 3300, def: 3000, ...TG, tags: ['toang'], text: '1 Tuner + 2+ quái Toang. Nhận +100 ATK cho mỗi quái trong mộ của bạn.' },
  { id: 'quay-xe-180', name: 'Quay xe 180°', kind: 'monster', monsterType: 'synchro', level: 8, atk: 2700, def: 2200, ...LK, tags: ['lat-keo'], text: '1 Tuner + 1+ quái Pendulum. 1 lần/lượt: hoán đổi ATK hiện tại của lá này với 1 quái của đối thủ.' },
  { id: 'dong-nhu-kien', name: 'Đông như kiến', kind: 'monster', monsterType: 'xyz', rank: 4, atk: 2200, def: 1800, ...AE, tags: ['hoi-ae'], text: '2 quái 4 sao. +300 ATK cho mỗi nguyên liệu. Tháo 1 nguyên liệu: phá 1 lá.' },
  { id: 'gigachad', name: 'Gigachad', kind: 'monster', monsterType: 'xyz', rank: 4, atk: 2700, def: 2200, ...NT, tags: [], text: '2 quái 4 sao. Tháo 1 nguyên liệu: lá này không bị ảnh hưởng bởi hiệu ứng của đối thủ cho tới hết lượt.' },
  { id: 'seen-9-gio', name: 'Seen 9 giờ trước', kind: 'monster', monsterType: 'link', linkRating: 1, linkArrows: ['b'], atk: 800, ...AH, tags: ['ai-hoi'], text: '1 quái Ai Hỏi từ 4 sao trở xuống. Khi được Link Summon: thêm 1 Bẫy Ai Hỏi từ bộ lên tay.' },
  { id: 'khong-ai-hoi', name: 'Không Ai Hỏi', kind: 'monster', monsterType: 'link', linkRating: 3, linkArrows: ['l', 'b', 'r'], atk: 2400, ...AH, tags: ['ai-hoi'], text: '2+ quái hiệu ứng. Ô của đối thủ bị mũi tên lá này chỉ vào thì không dùng được.' },
  { id: 'hoi-dong-kah', name: 'Hội Đồng Không Ai Hỏi', kind: 'monster', monsterType: 'link', linkRating: 4, linkArrows: ['tl', 'tr', 'bl', 'br'], atk: 3000, ...AH, tags: ['ai-hoi'], text: '3+ quái, có ít nhất 1 quái Link Ai Hỏi. Khi được Link Summon: trả tối đa 2 lá của đối thủ về tay.' },

  // ---- Phép ----
  { id: 'block', name: 'Block', kind: 'spell', subtype: 'quickplay', tags: ['ai-hoi'], text: 'Chọn 1 quái ngửa của đối thủ; vô hiệu hiệu ứng của nó cho tới hết lượt.' },
  { id: 'phong-chat-khoa', name: 'Phòng chat bị khoá', kind: 'spell', subtype: 'field', tags: ['ai-hoi'], text: 'Quái Ai Hỏi +300 ATK. Khi quái Link Ai Hỏi được triệu hồi (1 lần/lượt): bốc 1 lá.' },
  { id: 'le-cung-deadline', name: 'Lễ cúng deadline', kind: 'spell', subtype: 'ritual', tags: ['toang'], text: 'Nghi lễ triệu hồi 1 quái Nghi lễ Toang. Có thể loại bỏ quái Toang trong mộ để dùng làm nguyên liệu tế.' },
  { id: 'cuoi-trong-dau-kho', name: 'Cười trong đau khổ', kind: 'spell', subtype: 'continuous', tags: ['toang'], text: 'Mỗi lần quái Toang bị phá: hồi 500 LP.' },
  { id: 'tuyet-doi-dien-anh', name: 'Tuyệt đối điện ảnh', kind: 'spell', subtype: 'normal', tags: [], text: 'Bốc 2 lá, rồi bỏ 1 lá.' },

  // ---- Bẫy ----
  { id: 'ai-hoi-trap', name: 'Ai hỏi', kind: 'trap', subtype: 'counter', tags: ['ai-hoi'], text: 'Khi đối thủ kích hoạt Phép: vô hiệu và phá lá đó.' },
  { id: 'doi-trang-thay-den', name: 'Đổi trắng thay đen', kind: 'trap', subtype: 'normal', tags: ['lat-keo'], text: 'Nếu LP bạn thấp hơn đối thủ từ 3000 trở lên: hoán đổi LP hai bên. Mỗi trận chỉ kích hoạt được 1 lá có tên này.' },
  { id: 'tat-thong-bao', name: 'Tắt thông báo', kind: 'trap', subtype: 'continuous', tags: ['ai-hoi'], text: 'Đối thủ không thể kích hoạt hiệu ứng của lá trong mộ.' },
];

export const byId = (id: string): CardView => {
  const c = CARDS.find((x) => x.id === id);
  if (!c) throw new Error(`Không có lá mẫu "${id}"`);
  return c;
};
