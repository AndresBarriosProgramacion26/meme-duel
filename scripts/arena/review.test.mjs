import test from 'node:test'
import assert from 'node:assert/strict'
import { reviews, reviewUrl, verify } from './review.mjs'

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
