// Local cross-reference only. A citation and a matching file are separate facts.
import assert from 'node:assert/strict'
import { createHash } from 'node:crypto'
import { existsSync, mkdirSync, readdirSync, readFileSync, writeFileSync } from 'node:fs'
import { resolve, join } from 'node:path'
import { fileURLToPath } from 'node:url'
import { pageUrl } from './credits.mjs'
import { labels, reviews } from './review.mjs'

const root = fileURLToPath(new URL('../../', import.meta.url))
const read = path => readFileSync(join(root, path), 'utf8').replace(/^\uFEFF/, '')
const json = path => JSON.parse(read(path))
const data = key => json('arena/data/' + key + '.json')
const unique = items => [...new Set(items.filter(Boolean))]
const cards = data('source').cards
const byCode = new Map(cards.map(c => [c.code, c]))
const inbox = data('art-inbox')
const requests = new Map(inbox.rows.map(r => [r.code, r]))
const art = data('illustrations'), files = data('originals'), byline = data('attribution')
const credits = json('public/cards/credits.json')
const excluded = json('public/cards/rejected.json')
const folder = 'public/cards/_candidates/'

assert.equal(byCode.size, cards.length, 'Mã trong kho phải duy nhất')
assert.equal(requests.size, inbox.rows.length, 'Trùng mã ở đợt nhận ảnh')
const rules = read('arena/data/rules.tsv').trimEnd().split(/\r?\n/).slice(1)
assert.equal(rules.length, cards.length)
assert.equal(new Set(rules.map(line => line.split('\t')[0])).size, cards.length, 'Trùng mã bảng luật')
for (const line of rules) {
  const [code, , , , , , id, name] = line.split('\t')
  assert.ok(byCode.get(code)?.id === id && byCode.get(code)?.name === name, 'Lệch bảng luật ' + code)
}

// The two historic tables include retired cards. Join only on active codes.
function table(file, width, key) {
  const map = new Map()
  for (const [n, line] of read('docs/cards/' + file).split(/\r?\n/).entries()) {
    if (!line.startsWith('|')) continue
    const row = line.slice(1, -1).split(/(?<!\\)\|/).map(s => s.trim().replaceAll('\\|', '|'))
    const code = row[key]
    if (row.length !== width || !byCode.has(code)) continue
    assert.ok(!map.has(code), 'Dòng trùng ' + file + ' ' + code)
    map.set(code, { row, line: n + 1 })
  }
  return map
}
const registry = table('meme-registry.md', 5, 1)
const audit = table('MEME-AUDIT.md', 7, 0)

const urlPattern = /https?:\/\/[^\s<>“”"|\[\]]+/gu
function links(text = '') {
  return unique((text.match(urlPattern) || []).map(raw => {
    let url = raw.replace(/[.,;:]+$/, '')
    while (url.endsWith(')') && url.split(')').length > url.split('(').length) url = url.slice(0, -1)
    return pageUrl(url)
  }))
}
function directory(url) {
  const { hostname, pathname } = new URL(url)
  if (hostname.includes('pinterest.')) return !pathname.startsWith('/pin/')
  return /\/(?:search|memesearch|memetemplates)(?:\/|$)|\/videos\/?$/i.test(pathname)
}
const refs = new Map()
function background(file, idea, code) {
  const found = links(idea)
  // CE1 refers back to two earlier sets for the Ngọt and VTuber references.
  if (file === 'expansion-ce1.md' && code.startsWith('CE1-NG')) file = 'expansion-07.md'
  if (file === 'expansion-ce1.md' && code.startsWith('CE1-VT')) file = 'expansion-17.md'
  if (!/^expansion-(?:\d\d|ce1)\.md$/.test(file)) return found
  if (!refs.has(file)) {
    const items = new Map()
    for (const line of read('docs/cards/' + file).split(/\r?\n/)) {
      const m = line.match(/^[-*]\s+\[([A-Z]\d+)\]\s+(.*)/)
      if (m) items.set(m[1], links(m[2]))
    }
    refs.set(file, items)
  }
  for (const [, key] of idea.matchAll(/\[(?:expansion-\d\d )?([A-Z]\d+)\b[^\]]*\]/g)) {
    found.push(...(refs.get(file).get(key) || []))
  }
  return unique(found)
}

// Multiple manifests can describe the same candidate. Never take the first
// search result as the source of the selected picture.
const pool = new Map()
const descriptions = new Map()
for (const file of readdirSync(join(root, folder)).filter(f => /^manifest.*\.json$/.test(f)).sort()) {
  for (const c of json(folder + file).cards) {
    if (!pool.has(c.id)) pool.set(c.id, [])
    pool.get(c.id).push(...c.candidates)
    if (c.origin && !links(c.origin).length && !descriptions.has(c.id)) descriptions.set(c.id, c.origin)
  }
}

// Compare the local WebP bytes, not titles, links or rendered Unity frames.
const hashes = new Map()
for (const { code, art: key } of cards) {
  if (!key || art[code]?.mode === 'pending') continue
  const path = join(root, 'public/cards', key + '.webp')
  if (existsSync(path)) hashes.set(code, createHash('sha256').update(readFileSync(path)).digest('hex'))
}
const sameFile = Map.groupBy(hashes.keys(), code => hashes.get(code))

function picture(card, flags) {
  const { code, id } = card, key = card.art || id
  const cr = credits[key] || {}, original = files[code]
  const page = pageUrl(byline[code]?.page || cr.page)
  const context = pageUrl(cr.context)
  const candidates = (pool.get(key) || []).filter(c => !excluded[key]?.includes(c.file))
  const matched = candidates.filter(c => (original ? c.file === original.file : Boolean(cr.url || cr.page))
    && c.page === cr.page && c.url === cr.url)
  const noted = re => matched.some(c => re.test(c.note))
  const pending = art[code]?.mode === 'pending'
  const req = requests.get(code)
  const state = card.held ? 'Tạm rút' : pending ? 'Chờ ảnh' : req?.category === 'replacement' ? 'Đang dùng, xin thay' : 'Đang dùng'
  const submitted = /người dùng gửi trong chat/i.test(cr.context)
  let origin = original && matched.length ? 'Có tệp đối chiếu' : page ? 'Có trang, thiếu tệp đối chiếu' : 'Thiếu trang ảnh'
  if (submitted) origin = 'Ảnh người dùng gửi theo ghi công'
  if (code === 'NG3' && !page && candidates.some(c => /Người dùng cung cấp trực tiếp/i.test(c.note))) {
    origin = 'Hồ sơ ghi ảnh người gửi, chưa đối chiếu tệp'
  }
  if (original && original.printed !== hashes.get(code)) origin = 'Ảnh in khác hồ sơ tệp'
  if (pending) origin = page ? 'Chỉ là trang của ảnh cũ' : 'Chưa có ảnh'
  if (code === 'GI10' && noted(/shows Venti/i)) flags.push('Đối soát ghi Nahida, ghi chú ứng viên ghi Venti')
  if (noted(/generated pun|re-rendered art/i)) flags.push('Chữ được dựng lại')
  if (noted(/audit-reject/i)) flags.push('Ứng viên từng bị đánh dấu cần xem lại')
  if (noted(/khái niệm|fill-concept|fill-related|thay thế/i)) flags.push('Ghi chú có ảnh minh họa hoặc thay thế')
  if (page && directory(page)) flags.push('Trang ảnh là danh sách hoặc tìm kiếm')
  if (page === cr.url && /\.(jpg|webp|png)$/i.test(page) && !/\/File:/i.test(page)) {
    flags.push('Trường trang ảnh trỏ thẳng tới tệp')
  }
  if (cr.code && cr.code !== code && !(cr.name === card.name && code.endsWith('-' + cr.code.padStart(2, '0')))) {
    flags.push('Đối chiếu mã ghi công và mã đang dùng')
  }
  if (original && !matched.length) flags.push('Nguồn không khớp tệp trong danh sách ứng viên')
  if (!pending && !hashes.has(code)) flags.push('Thiếu tệp ảnh trong kho')
  const leads = !page && !submitted ? unique(candidates.filter(c => /^fill-exact:/i.test(c.note))
    .map(c => pageUrl(c.page))) : []
  if (leads.length) flags.push('Trang ứng viên chưa gắn với ảnh in')
  return { state, origin, page, context: context !== page ? context : '', leads, req }
}

function evidence(code) {
  const card = byCode.get(code)
  assert.ok(card, 'Mã ngoài kho ' + code)
  const reg = registry.get(code), old = audit.get(code)
  const [idea = '', , title, , file] = reg?.row || []
  const [, , , status = '', why = '', sources] = old?.row || []
  const cited = links(sources), extra = background(file, idea, code)
  const flags = []
  if (!reg || !old) flags.push('Thiếu dòng hồ sơ cũ')
  if (status === 'Loại') flags.push('Kho còn dùng mã từng được đề nghị loại')
  if (/lá sáng tác/i.test(idea)) flags.push('Hồ sơ ghi lá sáng tác')
  if (/khái niệm theo tên/i.test(idea) && status === 'Chưa xác nhận') flags.push('Mới có khái niệm theo tên')
  if (/\[KĐ\]/u.test(idea) && status === 'Chưa xác nhận') flags.push('Nhãn KĐ chưa chứng minh việc dùng lại')
  const pic = picture(card, flags)
  const rename = status.match(/^Đổi tên → “(.+)”$/)?.[1]
  if (rename && rename !== card.name) flags.push('Đối chiếu tên được đề nghị')
  let group
  if (status === 'Loại') group = 'Xét lại tiêu chí meme'
  else if (cited.length && (status === 'Đạt' || rename === card.name)) group = 'Đối soát cũ có dẫn chứng'
  else if (cited.length) group = 'Đầu mối đối soát'
  else if (extra.some(url => !directory(url))) group = 'Trang trong hồ sơ'
  else if (pic.context && !directory(pic.context)) group = 'Chỉ có trang ngữ cảnh'
  else if (pic.page && !directory(pic.page)) group = 'Chỉ có trang ảnh'
  else if (extra.length || pic.context || pic.page) group = 'Chỉ có danh sách hoặc tìm kiếm'
  else group = 'Chỉ có mô tả'
  let label = idea.replace(urlPattern, '').replace(/\*/g, '')
    .replace(/\(\d[\d,. ]*(nghìn|triệu)[^)]*\)\.?/ig, '').replace(/[:\s]+$/, '').trim()
  if (!label) {
    label = descriptions.get(card.art) || card.name
    if (status === 'Chưa xác nhận') flags.push('Hồ sơ chủ yếu dẫn trang, cần đúng câu chế')
  }
  const related = sameFile.get(hashes.get(code)) || []
  const r = reviews[code]
  return {
    'Mã': code, 'Tên hiện tại': card.name, 'Tình trạng meme': labels.status[r.status],
    'Mẫu đối chiếu': r.meme, 'Khớp ảnh': labels.art[r.art], 'Nhận xét hiện tại': r.note,
    'Tư liệu mới': r.sources.join(' | '), 'SHA-256 bản WebP': r.sha256,
    'Ý hoặc meme ghi trong hồ sơ': label || card.name,
    'Dạng tư liệu': group, 'Điểm cần rà': flags.join(' · '),
    'Trang đối soát': cited[0], 'Trang đối soát khác': cited.slice(1).join(' | '),
    'Trang trong hồ sơ': extra.join(' | '), 'Trang ngữ cảnh riêng': pic.context,
    'Kết luận cũ': status, 'Lý do ghi trước đây': why,
    'Tên cũ nếu khác': title !== card.name ? title : '',
    'Tệp ý tưởng': file, 'Dòng trong MEME-AUDIT.md': old?.line,
    'Trạng thái ảnh': pic.state, 'Nguồn ảnh': pic.origin, 'Trang ảnh ghi công': pic.page,
    'Ứng viên chưa đối chiếu': pic.leads.join(' | '),
    'Trùng tệp WebP với': related.filter(other => other !== code).join(', '),
    'Mã nhận ảnh': pic.req ? inbox.batch + '/' + pic.req.no : '', 'Ảnh cần bổ sung': pic.req?.need,
  }
}

// Keep the existing inbox order at the top. Quote every cell, including
// captions that a spreadsheet might otherwise interpret as formulas.
const rows = unique([...requests.keys(), ...byCode.keys()]).map(evidence)
export const evidenceRecords = new Map(rows.map(r => [r['Mã'], r]))

if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const cell = value => {
    const text = String(value ?? '').replace(/\s+/gu, ' ').trim()
    return '"' + (/^[=+\-@]/.test(text) ? "'" : '') + text.replaceAll('"', '""') + '"'
  }
  const csv = '\uFEFF' + [Object.keys(rows[0]), ...rows.map(Object.values)]
    .map(cols => cols.map(cell).join(',')).join('\r\n') + '\r\n'
  const out = join(root, 'arena/out/guide')
  const target = join(out, 'Doi-chieu-meme.csv')
  if (process.argv.includes('--check')) assert.equal(readFileSync(target, 'utf8') === csv, true, 'Cần tạo lại CSV')
  else {
    mkdirSync(out, { recursive: true })
    writeFileSync(target, csv)
  }
  console.log(rows.length, 'mã ·', target)
  for (const key of ['Tình trạng meme', 'Khớp ảnh', 'Trạng thái ảnh', 'Nguồn ảnh']) {
    for (const [label, list] of Map.groupBy(rows, r => r[key])) console.log(label, list.length)
  }
}
