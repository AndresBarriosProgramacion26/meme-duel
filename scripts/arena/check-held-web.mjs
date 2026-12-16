// Browser smoke test for the older Pages client. Use a fresh Playwright
// profile, then simulate an owner of prints from before the withdrawal.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { chromium, firefox, webkit } from '@playwright/test';
import { createServer, preview } from 'vite';

const root = resolve(import.meta.dirname, '../..');
const json = file => JSON.parse(readFileSync(resolve(root, file), 'utf8'));
const history = [
  ['BR-13', 'ca-ro-cam-dep-lao'],
  ['BR-12', 'banh-mi-ten-lua'],
  ['N22', 'ban-nhau-thieu-mot-nguoi'],
  ['N4', 'hoi-cau-nao-kho-cau-do'],
];
const reviews = json('arena/data/meme-review.json');
const available = Object.values(reviews).filter(item => item.status !== 'held').length;
assert.deepEqual(history.map(([, id]) => id).sort(), Object.keys(json('src/cards/held.json')).sort());
const target = process.env.DUEL_BROWSER || 'chromium';
const engine = { chromium, firefox, webkit }[target];
if (!engine) throw Error('Use chromium, webkit or firefox.');

const opts = { host:'127.0.0.1', port:0, open:false };
const configFile = resolve(root, 'vite.pages.config.ts');
const dist = process.argv[2];
const server = dist ? await preview({
  configFile, appType:'mpa', build:{outDir:resolve(dist)}, preview:opts,
}) : await createServer({
  configFile,
  cacheDir:resolve(root, 'arena/out/qa/held-vite'),
  logLevel:'error',
  server:{...opts, fs:{allow:[root]}},
});
try {
  if (!dist) await server.listen();
  const url = server.resolvedUrls.local[0];
  const local = new URL(url).origin;
  const browser = await engine.launch({headless:true});
  try {
    const page = await browser.newPage({ viewport:{width:1440, height:900} });
    const errors = [];
    page.on('pageerror', e => errors.push(e.message));
    await page.route('**/*', route => new URL(route.request().url()).origin === local ? route.continue() : route.abort());
    page.on('response', res => {
      if (res.status()>=400 && new URL(res.url()).pathname.includes('/cards/')) errors.push(res.url());
    });
    if (dist) {
      for (const route of ['v2/deck.html','v3/moodboard.html','v3/deck.html','v3/duel.html','v3/pack.html']) {
        await page.goto(url+route);
        const urls = await page.locator('img').evaluateAll(items => items.map(i=>i.src));
        assert(!urls.some(u=>u.endsWith('/tat-thong-bao.webp') || u.endsWith('/cards/thi.webp')),route);
        for (const src of urls.filter(u=>u.includes('/cards/'))) {
          assert.equal(new URL(src).origin,local);
          assert.equal((await page.request.head(src)).status(),200,src);
        }
      }
    }
    await page.goto(url+'catalog.html');
    await page.locator('article.cat-card').first().waitFor({state:'attached'});
    assert.equal(await page.locator('article.cat-card').count(), available);
    // Match each front to the exported card, even when the display name is shared.
    const faces = page.locator('article.cat-card:not([hidden]) > .mc');
    const grades = await faces.evaluateAll(items => items.map(el => [el.dataset.id, el.dataset.rim || '']));
    assert.equal(grades.length, available);
    const expected = json('arena/data/source.json').cards.filter(c=>!c.held);
    assert.deepEqual(new Map(grades), new Map(expected.map(c=>[c.id,['SR','UR'].includes(c.rarity) ? c.rarity : ''])));
    for (const rarity of ['N','R','SR','UR']) {
      await page.selectOption('#f-rar',rarity);
      const ids = await faces.evaluateAll(items => items.map(el => el.dataset.id));
      assert.deepEqual(ids.sort(),expected.filter(c=>c.rarity===rarity).map(c=>c.id).sort());
      const band = await faces.first().evaluate(el => {
        const style = getComputedStyle(el, '::before');
        return style.backgroundImage !== 'none' && parseFloat(style.left)<0;
      });
      assert.equal(band,rarity==='SR'||rarity==='UR',rarity+' border');
    }
    await page.selectOption('#f-rar','');
    for (const q of ['TL-02','#tl02']) {
      await page.fill('#q',q);
      await page.waitForFunction(() => document.querySelectorAll('article.cat-card:not([hidden])').length===1);
      assert.equal(await faces.getAttribute('data-id'),'mat-cuoi');
      assert.match(await faces.locator('.mc-setno').textContent(),/TL-02/);
    }
    await page.locator('#reset').click();
    const checkDD1 = async detail => {
      const text = await detail.innerText();
      assert.match(text, /熊猫头表情包/u);
      assert.doesNotMatch(text, /cần pin|\[S1\]|https?:\/\//iu);
      await detail.getByRole('button',{name:'Đóng'}).click();
    };
    if (dist) {
      await page.locator('#q').fill(reviews.DD1.name);
      await page.locator('.cat-card-action').filter({hasText:reviews.DD1.name}).click();
      await checkDD1(page.locator('#detail[open]'));
      await page.locator('#q').fill(reviews.RL8.name);
      await page.locator('.cat-card-action').filter({hasText:reviews.RL8.name}).click();
      const effect = await page.locator('#detail[open] #d-text').innerText();
      assert.match(effect, /bỏ filter/u);
      assert.doesNotMatch(effect, /dedup|khỏi trùng/iu);
    }
    const search = page.locator('[data-tab=coll] input[type=search]');
    const store = async owned => {
      await page.goto(url+'gacha/index.html');
      await page.locator('[data-t=coll]').click();
      if (dist && !owned) {
        await search.fill('DD1');
        await page.locator('[data-tab=coll] .ga-cell[data-id="gau-truc-mat-nguoi"]').click();
        await checkDD1(page.locator('dialog.ga-detail[open]'));
      }
      for (const [code,id] of history) {
        await search.fill(code);
        const cell = page.locator('[data-tab=coll] .ga-cell[data-id="'+id+'"]');
        if (!owned) {
          assert.equal(await cell.count(),0);
          continue;
        }
        await cell.click();
        const detail = page.locator('dialog.ga-detail[open]');
        assert.match(await detail.innerText(),/Tạm rút/);
        assert.match(await detail.innerText(),/Đang có:?\s*2/);
        assert.equal(await detail.locator('[data-craft],[data-dis]').count(),0);
        await detail.getByRole('button',{name:'Đóng'}).click();
        await page.locator('dialog.ga-detail').waitFor({state:'detached'});
      }
      await search.fill('MM-01');
      await page.locator('[data-tab=coll] .ga-cell').first().click();
      assert.equal(await page.locator('dialog.ga-detail[open] [data-craft]').count(),1);
    };
    const deck = async owned => {
      await page.goto(url+'deck.html');
      await page.getByRole('button',{name:'Chỉ lá đã có'}).click();
      for (const [code,id] of history) {
        await page.locator('#q').fill(reviews[code].name);
        const item=page.locator('.lib-item[data-id="'+id+'"]');
        if (!owned) {
          assert.equal(await item.count(),0);
          continue;
        }
        assert.match(await item.innerText(),/Tạm rút/);
        assert(await item.locator('[data-d="1"]').isDisabled());
        await item.press('Enter');
        assert(await item.locator('[data-d="-1"]').isDisabled());
      }
    };
    await store(false);
    await deck(false);
    const save = {
      v:1, likes:1000, dust:50000,
      cards:Object.fromEntries(history.map(([, id]) => [id, {base:2}])),
    };
    await page.evaluate(data => localStorage.setItem('meme-duel:gacha:v1', JSON.stringify(data)), save);
    await store(true);
    await deck(true);
    assert.deepEqual(await page.evaluate(() => JSON.parse(localStorage.getItem('meme-duel:gacha:v1')).cards), save.cards);
    assert.deepEqual(errors, []);
    console.log('OK',target,available,'lá · 4 mã tạm rút · kho, cửa hàng, xây bộ · giữ bản đã có');
  } finally {
    await browser.close();
  }
} finally {
  await server.close();
}
