// Bắt tay lúc vào phòng, giống nhau cho host và khách: gửi hello, nhận hello, duyệt lá tự tạo của bên kia (spec mục 9).
import { HELD } from '../cards/identity';
import type { CardDef } from '../cards/schema';
import type { DeckList } from '../engine';
import { heldInDeck } from '../engine/setup';
import type { Conn, Msg } from './protocol';

type HelloMsg = Extract<Msg, { t: 'hello' }>;
export interface Hello { name: string; deck: DeckList; custom: CardDef[] }
/** Hỏi người chơi có chấp nhận lá tự tạo của đối thủ không (UI hiện danh sách + nút Chấp nhận/Từ chối). */
export type ConfirmCustom = (cards: CardDef[], opponentName: string) => Promise<boolean>;

/** Hàng đợi message theo loại: message tới trước khi có ai chờ vẫn được giữ. 'error' và đóng kết nối làm mọi lần chờ thất bại. */
export function inbox(conn: Conn) {
  const buf: Msg[] = [];
  const waiters: { t: Msg['t']; res: (m: Msg) => void; rej: (e: Error) => void }[] = [];
  let dead: Error | null = null;
  const failAll = (e: Error) => { dead = e; waiters.splice(0).forEach(w => w.rej(e)); };
  conn.onMessage(m => {
    if (m.t === 'error') return failAll(new Error(m.message));
    const i = waiters.findIndex(w => w.t === m.t);
    if (i >= 0) waiters.splice(i, 1)[0].res(m);
    else if (m.t === 'hello' || m.t === 'verdict') buf.push(m);
  });
  conn.onClose(r => failAll(new Error(r)));
  return {
    next<T extends Msg['t']>(t: T): Promise<Extract<Msg, { t: T }>> {
      const i = buf.findIndex(m => m.t === t);
      if (i >= 0) return Promise.resolve(buf.splice(i, 1)[0] as Extract<Msg, { t: T }>);
      if (dead) return Promise.reject(dead);
      return new Promise((res, rej) => waiters.push({ t, res: res as (m: Msg) => void, rej }));
    },
  };
}

/** Cho message vừa gửi kịp đi trước khi đóng kênh. */
export const closeSoon = (conn: Conn) => setTimeout(() => conn.close(), 300);

/** Trả hello của đối thủ khi cả hai đã chấp nhận lá tự tạo của nhau; ném lỗi (đã báo bên kia) nếu bị từ chối. */
export async function handshake(conn: Conn, mine: Hello, confirm: ConfirmCustom, box = inbox(conn)): Promise<Hello> {
  // Khách không chạy createGame. Kiểm cả hai phía khi bên kia dùng bản web cũ.
  const check = ({ deck, custom }: Hello) => {
    if (!heldInDeck(deck) && !custom.some(c => HELD.has(c.id))) return;
    const message = 'Có mã lá đang tạm rút. Hãy đổi lá rồi vào lại phòng.';
    conn.send({ v: 1, t: 'error', message });
    closeSoon(conn);
    throw new Error(message);
  };
  check(mine);
  conn.send({ v: 1, t: 'hello', ...mine });
  const other: HelloMsg = await box.next('hello');
  check(other);
  const accept = other.custom.length === 0 || await confirm(other.custom, other.name);
  conn.send({ v: 1, t: 'verdict', accept });
  if (!accept) { closeSoon(conn); throw new Error('Bạn đã từ chối lá tự tạo của đối thủ.'); }
  const verdict = await box.next('verdict');
  if (!verdict.accept) { closeSoon(conn); throw new Error('Đối thủ từ chối lá tự tạo của bạn.'); }
  return { name: other.name, deck: other.deck, custom: other.custom };
}
