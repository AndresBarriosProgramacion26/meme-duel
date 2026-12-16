import type { ArtSettings } from './art-adjustment';

// Dữ liệu tối thiểu để vẽ 1 lá. Trùng tên trường với `CardDef` của engine (src/cards/schema.ts, spec mục 7),
// cộng thêm vài trường mà engine chưa có (rank, linkRating, linkArrows, pendulumScale, pendulumText, text).
// shortcut: kiểu đứng riêng vì nhánh này chưa có src/cards/schema.ts; khi gộp, đổi thành `CardDef & {...}` hoặc import trực tiếp.

export type CardKind = 'monster' | 'spell' | 'trap';
export type MonsterType = 'normal' | 'effect' | 'fusion' | 'ritual' | 'synchro' | 'xyz' | 'link';
/** Mũi tên Link dạng ngắn. Dữ liệu engine dùng dạng dài ('bottomLeft'…): chuyển bằng `fromCardDef()`. */
export type LinkArrow = 'tl' | 't' | 'tr' | 'l' | 'r' | 'bl' | 'b' | 'br';
/** Thuộc tính: dữ liệu engine dùng slug tiếng Việt ('anh-sang'…); bản mockup cũ dùng tiếng Anh. Nhận cả hai. */
export type Attribute =
  | 'light' | 'dark' | 'fire' | 'water' | 'earth' | 'wind' | 'divine'
  | 'anh-sang' | 'bong-toi' | 'lua' | 'nuoc' | 'dat' | 'gio' | 'than';

export interface CardView {
  id: string;
  name: string;
  kind: CardKind;
  /** spell: normal|continuous|equip|field|quickplay|ritual · trap: normal|continuous|counter */
  subtype?: string;
  monsterType?: MonsterType;
  /** Token có khung riêng, kể cả khi dữ liệu triệu hồi dùng id riêng. */
  token?: boolean;
  tuner?: boolean;
  pendulum?: boolean;
  attribute?: Attribute | string;
  race?: string;
  level?: number;
  rank?: number;
  linkRating?: number;
  linkArrows?: LinkArrow[];
  pendulumScale?: number;
  /** Chữ hiệu ứng Pendulum (ô trên). */
  pendulumText?: string;
  atk?: number;
  def?: number;
  tags: string[];
  /** Đường dẫn ảnh meme (public/cards/...) hoặc URL. Trống = ô ảnh tạm. */
  image?: string;
  /** Cùng ảnh và cùng tỉ lệ cắt. width/height là số pixel thật của từng nguồn. */
  imageSources?: readonly { src: string; width: number; height: number }[];
  flavor?: string;
  /** Mã lá theo registry (AH-01, BR-E2…): in nhỏ dưới ảnh. Không có thì dùng id. */
  code?: string;
  /** Tên meme gốc: hiện trong ô ảnh tạm khi lá chưa có ảnh. */
  meme?: string;
  /** Chữ hiệu ứng hiển thị. Engine sinh từ `effects` hoặc lấy từ card-list. Trống thì hiện `flavor`. */
  text?: string;
}

/** Trạng thái lá khi nằm trên sân / tay — engine cung cấp từ góc nhìn đã lọc. */
export interface CardState {
  faceDown?: boolean;
  position?: 'atk' | 'def';
  /** ATK/DEF hiện tại (sau hiệu ứng). Khác chỉ số gốc thì tô xanh/đỏ. */
  atk?: number;
  def?: number;
  /** Số nguyên liệu Xyz đang gắn. */
  materials?: number;
  counters?: number;
  selected?: boolean;
  /** Đang là mục tiêu hợp lệ của prompt chọn mục tiêu. */
  targetable?: boolean;
  negated?: boolean;
}

export type CardSize = 'sm' | 'md' | 'lg';

/** Cách hiển thị (theo Master Duel): field = ô trên sân (ảnh vuông + dải ATK/DEF), hand = bản thu nhỏ đúng tỉ lệ của lá lớn, detail = lá lớn đọc được. */
export type CardMode = 'field' | 'hand' | 'detail';

export interface RenderOpts extends CardState {
  /** Ưu tiên dùng `mode`. field ↔ sm, hand ↔ md, detail ↔ lg. */
  mode?: CardMode;
  /** sm = trên sân, md = tay bài / kho bài, lg = xem chi tiết (tên cũ của `mode`, vẫn dùng được). */
  size?: CardSize;
  /** Nghiêng thẻ khi đang xem lớn. Các vùng ra bài và sửa ảnh tự xử lý con trỏ. */
  inspect?: boolean;
  /** Xem trước một bản đang chỉnh. null dùng cách hiển thị mặc định của lá. */
  artAdjustment?: Readonly<ArtSettings> | null;
}
