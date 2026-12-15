// Leave the original wording of each source sheet in place. Some sheets
// derive IDs from it. Keep the executable definitions consistent by ID.
import { readFileSync, writeFileSync, readdirSync } from 'node:fs'
import { fileURLToPath } from 'node:url'
import { join } from 'node:path'
import assert from 'node:assert/strict'

const root = fileURLToPath(new URL('../../', import.meta.url))
const read = p => readFileSync(join(root, p), 'utf8').replaceAll('\r\n', '\n')
const labels = new Map(Object.entries(JSON.parse(read('src/cards/meme-titles.json'))))
const source = JSON.parse(read('arena/data/source.json')).cards
const ids = new Map(source.map(c => [c.id, c.code]))
const codes = new Map()
for (const [id, label] of labels) {
  assert.ok(ids.has(id), 'Unknown title ID ' + id)
  assert.ok(typeof label === 'string' && label.trim() === label && label && !/[\u0000-\u001f]/u.test(label), id)
  codes.set(ids.get(id), label)
}

const changes = new Map()
const stage = (file, next) => {
  if (read(file) !== next) changes.set(file, next)
}
const effects = 'docs/balance/effects-expansion/'
const seen = new Set()
for (const file of ['docs/balance/effects-v1.json',
  ...readdirSync(join(root, effects)).filter(f => f.endsWith('.json')).map(f => effects + f)]) {
  const original = read(file)
  const expected = JSON.parse(original)
  for (const c of expected) {
    if (!labels.has(c.id)) continue
    seen.add(c.id)
    c.name = labels.get(c.id)
  }
  // Preserve whitespace, text, references to other cards and token names.
  // Verify the whole result so future changes to indentation cannot silently drop a name.
  let i = 0
  const next = original.replace(/^(    "name":\s*)"(?:\\.|[^"\\])*"/gm,
    (m, prefix) => prefix + JSON.stringify(expected[i++].name))
  assert.deepEqual(JSON.parse(next), expected, file)
  stage(file, next)
}
assert.deepEqual(seen, new Set(labels.keys()), 'Title with no executable definition')
const table = 'arena/data/rules.tsv'
const synchronized = new Set()
stage(table, read(table).split('\n').map(row => {
  const cells = row.split('\t')
  if (!labels.has(cells[6])) return row
  const id = cells[6]
  assert.equal(ids.get(id), cells[0], 'Card code/ID mismatch ' + id)
  synchronized.add(id)
  cells[7] = labels.get(id)
  return cells.join('\t')
}).join('\n'))
assert.deepEqual(synchronized, seen, 'Missing rules')
const inbox = 'arena/data/art-inbox.json'
const orders = JSON.parse(read(inbox))
for (const row of orders.rows) row.title = codes.get(row.code) ?? row.title
stage(inbox, JSON.stringify(orders, null, 2) + '\n')
if (process.argv.includes('--check')) {
  assert.equal(changes.size, 0, 'Run node scripts/arena/titles.mjs, then node scripts/arena/export.mjs. Out of date ' + [...changes.keys()])
} else {
  for (const [file, next] of changes) writeFileSync(join(root, file), next)
}
console.log(labels.size, 'tên đã đối chiếu ·', changes.size, 'tệp cập nhật')
