// Pin the printed name, the published WebP and the independent review separately.
// This check stays offline. A URL proves neither matching pixels nor distribution rights.
import assert from 'node:assert/strict'
import { createHash } from 'node:crypto'
import { readFileSync } from 'node:fs'
import { resolve, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = fileURLToPath(new URL('../../', import.meta.url))
const read = key => JSON.parse(readFileSync(join(root, 'arena/data/' + key + '.json'), 'utf8'))
export const labels = {
  status: { confirmed: 'Có nguồn đối chiếu', partial: 'Còn thiếu căn cứ', unresolved: 'Chưa nhận diện', held: 'Tạm rút' },
  art: { match: 'Khớp hình', unclear: 'Cần xem lại ảnh', pending: 'Chờ ảnh', held: 'Đã lưu riêng' }
}

export function reviewUrl(value) {
  if (typeof value !== 'string' || value.length > 1300 || !/^https:\/\//.test(value) ||
      /[\s<>"\\\u0000-\u001f\u007f]/.test(value)) return ''
  let u
  try { u = new URL(value) } catch { return '' }
  if (u.username || u.password || u.port || !/\.[a-z]{2,}$/i.test(u.hostname) ||
     /\.(local|internal|invalid|test|example|localhost)$/i.test(u.hostname) ||
     [...u.searchParams.keys()].some(k => /^(?:utm_.+|gclid|fbclid|signature|access_token|token|lwsing|auth|password|session|api_key)$/i.test(k))) return ''
  return u.href
}

export function verify(catalog, reviews, plan, digest) {
  const order = catalog.map(c => c.code).sort()
  assert.equal(new Set(order).size, order.length, 'Trùng mã trong kho')
  assert.deepEqual(Object.keys(reviews), order, 'Mỗi mã cần đúng một dòng đã xếp theo mã in')
  for (const card of catalog) {
    const { code, name, held } = card, r = reviews[code]
    const required = (yes, message) => assert.ok(yes, code + ' · ' + message)
    const text = (s, limit) => typeof s === 'string' && s === s.trim() && s === s.normalize('NFC') &&
      s.length <= limit && !/[\u0000-\u001f\u007f\u202a-\u202e\u2066-\u2069]/.test(s)
    required(r && Object.hasOwn(labels.status, r.status) && Object.hasOwn(labels.art, r.art), 'Sai nhãn')
    required(Object.keys(r).sort().join() === 'art,meme,name,note,sha256,sources,status', 'Sai cột hồ sơ')
    required(name === r.name, 'Tên in đổi, cần duyệt lại')
    required(text(r.meme, 140) && text(r.note, 450) && r.note.length > 6, 'Cần ghi chú rõ ràng bằng văn bản')
    required(Array.isArray(r.sources) && r.sources.length <= 8 && r.sources.every(reviewUrl) &&
      r.sources.length === new Set(r.sources.map(reviewUrl)).size, 'Nguồn trùng hoặc URL chưa hợp lệ')
    if (['confirmed', 'partial'].includes(r.status)) required(r.sources.length, 'Thiếu trang đối chiếu')
    if (r.status === 'confirmed') required(r.meme.length, 'Thiếu tên meme')
    const pending = plan[code]?.mode === 'pending'
    required(!!held === (r.status === 'held'), 'Sai trạng thái tạm rút')
    if (held || pending) {
      required(pending && r.art === (held ? 'held' : 'pending') && r.sha256 === null, 'Đã ẩn thì không gắn tệp in')
    } else {
      required(r.art === 'unclear' || r.art === 'match', 'Thiếu nhận xét ảnh đang dùng')
      required(/^[a-f0-9]{64}$/.test(r.sha256) && r.sha256 === digest(card), 'Ảnh đã thay, cần đối chiếu lại')
    }
  }
  return reviews
}

function hashWebP(card) {
  if (!/^[a-z0-9_-]+$/.test(card.art)) throw Error('Tên ảnh không hợp lệ ' + card.code)
  return createHash('sha256').update(readFileSync(join(root, 'public/cards', card.art + '.webp'))).digest('hex')
}
const catalog = read('source').cards
export const reviews = verify(catalog, read('meme-review'), read('illustrations'), hashWebP)
if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  for (const key of ['status', 'art']) {
    console.log(Object.entries(labels[key]).map(([k, v]) =>
      v + ' ' + Object.values(reviews).filter(r => r[key] === k).length).join(' · '))
  }
}
