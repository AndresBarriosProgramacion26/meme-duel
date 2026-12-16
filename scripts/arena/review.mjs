// Pin the printed name, the published WebP and the independent review separately.
// This check stays offline. A URL proves neither matching pixels nor distribution rights.
import assert from 'node:assert/strict'
import { createHash } from 'node:crypto'
import { existsSync, readFileSync, writeFileSync } from 'node:fs'
import { resolve, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = fileURLToPath(new URL('../../', import.meta.url))
const read = key => JSON.parse(readFileSync(join(root, 'arena/data/' + key + '.json'), 'utf8'))
// Historical printed names are search terms only. They never enter the Rust
// catalogue, game IDs, deck lists, or proposal validation.
export const printAliases = Object.freeze(read('print-aliases'))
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
// Group identical files and separately encoded copies inspected by a person.
// A newly replaced image must never inherit the previous comparison.
export function samePicture(rows = reviews, pins = read('art-pairs')) {
  const buckets = new Map()
  for (const [code, row] of Object.entries(rows)) {
    if (!row.sha256) continue
    if (!buckets.has(row.sha256)) buckets.set(row.sha256, [])
    buckets.get(row.sha256).push(code)
  }
  const paired = new Set()
  for (const pin of pins) {
    const entries = Object.entries(pin)
    assert.equal(entries.length, 2, 'Cần hai mã trong mỗi cặp ảnh đã đối chiếu')
    for (const [, hash] of entries) assert.match(hash, /^[a-f0-9]{64}$/)
    if (!entries.every(([code, hash]) => rows[code]?.sha256 === hash)) continue
    const [[,left],[,right]] = entries
    assert.ok(left !== right && !paired.has(left) && !paired.has(right), 'Cặp đối chiếu trùng')
    paired.add(left)
    paired.add(right)
    buckets.get(left).push(...buckets.get(right))
    buckets.delete(right)
  }
  return [...buckets.values()].filter(group => group.length > 1)
    .map(group => group.sort()).sort(([a],[b]) => a.localeCompare(b, 'en', {numeric:true}))
}

// Unity receives no external URLs. A local, optional HTML guide owns the source
// links. Unresolved claims stay visible as such, including on old replays.
export function identityTable(rows = reviews, inbox = read('art-inbox')) {
  const tickets = new Map(inbox.rows.filter(r => r.category !== 'reserved').map(r => [r.code, r]))
  return Object.entries(rows).map(([code, r]) => {
    const task = tickets.get(code)
    const sites = [...new Set(r.sources.map(u => new URL(u).hostname.replace(/^(?:www|m)\./, '')))]
    const domains = sites.slice(0, 2).map(v => v.length > 29 ? v.slice(0, 28) + '…' : v).join('   ·   ')
    return {code, domains, status:r.status, art:r.art, meme:r.meme, alias:printAliases[code] ?? '', note:r.note, refs:r.sources.length,
      ticket:task ? inbox.batch + ' / ' + task.no : '', need:task?.need || ''}
  })
}

// Keep the compact app index and the public, pinned review in agreement.
// List membership uses the original IDs from the Rust catalogue.
export function verifyCurated(variants, cards = catalog, rows = reviews, pins) {
  const ids = new Map(cards.map(c => [c.id, c.code])), seen = new Map()
  for (const { deck } of variants) {
    for (const id of [...deck.main, ...deck.extra]) {
      const code = ids.get(id), row = rows[code]
      assert.ok(row && row.status === 'confirmed' && row.art === 'match' && row.sources.length && row.sha256,
        deck.id + ' · cần xác nhận meme và hình của ' + (code || id))
      assert.ok(!seen.has(row.sha256) || seen.get(row.sha256) === code, 'Trùng ảnh ' + code + ' và ' + seen.get(row.sha256))
      seen.set(row.sha256, code)
    }
  }
  for (const group of samePicture(rows, pins)) {
    const chosen = group.filter(code => seen.has(rows[code].sha256))
    assert.ok(new Set(chosen.map(code => rows[code].sha256)).size <= 1,
      'Cùng hình, khác tệp ' + chosen.join(' và '))
  }
  return seen.size
}

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const count = verifyCurated(read('curated'))
  console.log('Bộ đủ ảnh · ' + count + ' mã riêng đã đối chiếu')
  if (process.argv.includes('--unity')) {
    const path = join(root, 'unity/MemeDuel/Assets/Resources/GameArt/memes.json')
    const content = JSON.stringify({items:identityTable()}) + '\n'
    if (!existsSync(path) || readFileSync(path,'utf8') !== content) writeFileSync(path, content)
  }
  for (const key of ['status', 'art']) {
    console.log(Object.entries(labels[key]).map(([k, v]) =>
      v + ' ' + Object.values(reviews).filter(r => r[key] === k).length).join(' · '))
  }
}
