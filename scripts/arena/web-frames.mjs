// Use the exact reviewed Windows print when the artist chose a different
// source, crop or extension. Never show the contents outside a reviewed area.
import assert from 'node:assert/strict'
import { createHash } from 'node:crypto'
import { existsSync, mkdirSync, readFileSync, writeFileSync, readdirSync } from 'node:fs'
import { join } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = fileURLToPath(new URL('../../', import.meta.url))
const index = join(root, 'src/cards/web-frames.json')
const folder = join(root, 'public/cards/frames')
const output = join(root, 'unity/MemeDuel/Assets/StreamingAssets/Art')
const read = file => JSON.parse(readFileSync(file, 'utf8'))
const data = key => read(join(root, 'arena/data', key + '.json'))
const hash = raw => createHash('sha256').update(raw).digest('hex')
const publish = process.argv.includes('--publish')
const local = process.argv.includes('--rendered')
const specs = data('illustrations'), origins = data('originals'), reviewed = data('studio-art')
const previous = existsSync(index) ? read(index) : {}
const files = new Map(), frames = {}
for (const { code, art, held } of data('source').cards) {
  const spec = specs[code]
  if (held || !spec || spec.mode === 'pending') continue
  assert.match(art, /^[a-z0-9-]+$/)
  assert.ok(!Object.hasOwn(frames, art), 'Trùng ảnh ' + code)
  const { memo, ...settings } = spec
  const input = hash(JSON.stringify([settings, origins[code]]))
  const target = join(folder, art + '.jpg')
  const bytes = readFileSync(publish || local ? join(output, art + '.jpg') : target)
  assert.ok(bytes.length > 100 && bytes.readUInt16BE() === 0xffd8, code + ' · JPEG')
  const image = hash(bytes)
  assert.equal(image, reviewed[code]?.jpeg, code + ' · Chỉ dùng đúng bản in đã duyệt')
  frames[art] = { code, input, image }
  if (publish) files.set(target, bytes)
  else if (local) assert.ok(bytes.equals(readFileSync(target)), code + ' · Khung web khác bản Windows')
}
const keys = Object.keys(frames)
if (publish) {
  assert.ok(keys.length, 'Chưa tìm thấy vùng cần duyệt')
  mkdirSync(folder, { recursive:true })
  for (const [path, content] of files) if (!existsSync(path) || !content.equals(readFileSync(path))) writeFileSync(path, content)
  writeFileSync(index, JSON.stringify(frames, null, 2) + '\n')
} else {
  assert.deepEqual(frames, previous, 'Kiểm tra lại các vùng in trước khi công bố')
}
assert.deepEqual(readdirSync(folder).sort(), keys.map(k => k + '.jpg').sort(), 'Ảnh thừa hoặc thiếu trong public/cards/frames')
console.log(keys.length, 'khung in khớp Windows ·', keys.filter(k => specs[frames[k].code].sourceRegion).length, 'vùng giới hạn')
