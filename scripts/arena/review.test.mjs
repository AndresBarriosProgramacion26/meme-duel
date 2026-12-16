import test from 'node:test'
import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import { reviews, reviewUrl, verify, verifyCurated, identityTable, samePicture, printAliases } from './review.mjs'

test('same picture uses file digests and pinned visual matches, never just a similar name', () => {
  const groups = samePicture()
  assert.ok(groups.every(g => g.every(code => reviews[code].sha256 && !/^X[1-6]$/.test(code))))
  const hashes = {A:'a'.repeat(64), B:'b'.repeat(64)}
  const rows = {A:{sha256:hashes.A}, B:{sha256:hashes.B}, C:{sha256:hashes.A}, D:{sha256:null}}
  assert.deepEqual(samePicture(rows, [hashes]), [['A','B','C']])
  rows.B.sha256 = 'c'.repeat(64)
  assert.deepEqual(samePicture(rows, [hashes]), [['A','C']])
  assert.throws(() => samePicture(rows, [{A:'unknown'}]))
  const cards = [{id:'first', code:'A'}, {id:'second', code:'B'}]
  const decks = [{deck:{main:['first'], extra:['second'], id:'check'}}]
  const approved = Object.fromEntries(['A','B'].map(k => [k,{...reviews.X1,sha256:hashes[k]}]))
  assert.throws(() => verifyCurated(decks,cards,approved,[hashes]), /Cùng hình/)
  approved.B.sha256='c'.repeat(64)
  assert.equal(verifyCurated(decks,cards,approved,[hashes]),2)
})

test('only audited HTTPS links enter the public lookup', () => {
  for (const value of ['data:text/html,x', 'javascript:alert(0)', 'https://x.local', 'https://127.0.0.1/',
    'https://www.example.org/?token=1', 'https://u:p@example.com', 'https://x.org\\@example.com', 'https://x.org/<x>']) {
    assert.equal(reviewUrl(value), '')
  }
  const watch = 'https://www.youtube.com/watch?v=zIGbnt-3HIg&t=22s'
  assert.equal(reviewUrl(watch), watch)
})
test('a live card cannot inherit an old decision after art or title changes', () => {
  const {name, sha256} = reviews.X1
  const run = patch => verify([{code:'X1', name}], {X1:{...reviews.X1, ...patch}}, {}, () => sha256)
  assert.doesNotThrow(() => run({}))
  for (const patch of [{name:'Other'}, {sha256:'7'.repeat(64)}, {art:'held'}, {sources:[]},
    {sources:['http://example.com']}, {sources:[...reviews.X1.sources, reviews.X1.sources[0]]}, {status:'held'},
    {note:'abc'}, {foo:1}, {meme:''}]) assert.throws(() => run(patch))
})
test('the old printed names only resolve to the six original cards', () => {
  const known = identityTable().filter(row=>row.alias)
  for (const [code, alias] of Object.entries(printAliases)) {
    assert.ok(reviews[code] && typeof alias === 'string' && alias.length > 0 && alias.length <= 120)
    assert.equal(alias, alias.normalize('NFC').trim())
    assert.doesNotMatch(alias, /[<>\x00-\x1f]/)
  }
  assert.deepEqual(known.map(row=>row.code).sort(),Object.keys(printAliases).sort())
  const rows = known.filter(row=>row.alias.includes('Kẻ Nhảy Múa'))
  assert.deepEqual(rows.map(row=>row.code), ['X1','X2','X3','X4','X5','X6'])
  assert.equal(new Set(rows.map(row=>row.alias)).size, 6)
  assert.equal(rows[0].alias, 'Kẻ Nhảy Múa Bị Phong Ấn')
  for (const row of rows) {
    assert.equal(row.alias, printAliases[row.code])
    assert.match(row.alias,/Kẻ Nhảy Múa/)
    assert.match(reviews[row.code].name,/Vũ Công Người Brazil/)
  }
})
test('the six seals refer to the same meme and two specific frames', () => {
  for (let n=1; n<=6; n++) {
    const row=reviews['X'+n]
    assert.equal(row.meme,'Ricardo Milos')
    assert.equal(row.art,'match')
    assert.equal(row.status,'confirmed')
    assert.ok(row.sources.includes('https://www.youtube.com/watch?v=zIGbnt-3HIg&t=22s'))
    assert.ok(row.sources.includes('https://www.youtube.com/watch?v=pyo1KyCpa0Y&t=301s'))
  }
})
test('the player-selected Dancin reference belongs to X1 alone', () => {
  const clip = 'https://www.youtube.com/watch?v=S45D56BgOxI'
  const linked = Object.keys(reviews).filter(code => reviews[code].sources.includes(clip))
  assert.deepEqual(linked, ['X1'])
  const local = identityTable().find(row => row.code === 'X1')
  assert.equal(local.refs, reviews.X1.sources.length)
  assert.match(local.note, /người chơi chọn.*Dancin.*tham chiếu/i)
})
test('retired and pending records cannot silently restore a printed asset', () => {
  const card = {code:'T1',name:'Test'}
  const plan = {T1:{mode:'pending'}}
  const check = (held, art, sha256) => verify([{...card,held}], {T1:{
    name:card.name, meme:'', note:'Không dùng ảnh cũ.', sources:[], status:held?'held':'unresolved', art, sha256
  }}, plan, () => assert.fail('should not read a hidden picture'))
  assert.doesNotThrow(() => check(true,'held',null))
  assert.doesNotThrow(() => check(false,'pending',null))
  assert.throws(() => check(true,'pending',null))
  assert.throws(() => check(false,'match','f'.repeat(64)))
  assert.throws(() => check(false,'pending','b'.repeat(64)))
})

test('private and unconfirmed pictures cannot enter the four complete lists', () => {
  const sets = JSON.parse(readFileSync(new URL('../../arena/data/curated.json',import.meta.url),'utf8'))
  assert.equal(sets.length,4)
  assert.equal(verifyCurated(sets),96)
  const first = sets[0].deck.main[0]
  const demo = [{deck:{id:'trial',main:[first, first],extra:[]}}]
  const cards = [{id:first,code:'X1'},{id:'other',code:'X2'}]
  assert.equal(verifyCurated(demo,cards),1)
  for(const patch of [{status:'unresolved'}, {status:'partial'}, {art:'unclear'}, {art:'pending'}, {sha256:null}, {sources:[]}]){
    assert.throws(() => verifyCurated(demo,cards,{X1:{...reviews.X1,...patch}}))
  }
  demo[0].deck.extra.push('other')
  assert.throws(()=>verifyCurated(demo,cards,{X1:reviews.X1, X2:reviews.X1}))
})
test('the local inspector includes the inbox number and never interprets a URL', () => {
  const list=identityTable()
  assert.equal(list.length,933)
  assert.equal(list.find(e=>e.code==='X1').meme,'Ricardo Milos')
  assert.equal(list.find(e=>e.code==='X1').ticket,'')
  assert.equal(list.find(e=>e.code==='RL-E1').ticket,'MD-01 / 133')
  assert.equal(list.filter(e=>e.art==='pending' && !e.ticket).length,0)
  assert.doesNotMatch(JSON.stringify(list),/https?:\/\//i)
})
