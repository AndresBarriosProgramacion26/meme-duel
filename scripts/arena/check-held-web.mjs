// Browser smoke test for the older Pages client. Use a fresh Playwright
// profile, then simulate an owner of prints from before the withdrawal.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { chromium, firefox, webkit } from '@playwright/test';
import { createServer } from 'vite';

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

const server = await createServer({
  configFile:resolve(root, 'vite.pages.config.ts'),
  cacheDir:resolve(root, 'arena/out/qa/held-vite'),
  logLevel:'error',
  server:{ host:'127.0.0.1', port:0, open:false, fs:{allow:[root]} },
});
try {
  await server.listen();
  const url = server.resolvedUrls.local[0];
  const local = new URL(url).origin;
  const browser = await engine.launch({headless:true});
  try {
    const page = await browser.newPage({ viewport:{width:1440, height:900} });
    const errors = [];
    page.on('pageerror', e => errors.push(e.message));
    await page.route('**/*', route => new URL(route.request().url()).origin === local ? route.continue() : route.abort());
    await page.goto(url+'catalog.html');
    await page.locator('article.cat-card').first().waitFor({state:'attached'});
    assert.equal(await page.locator('article.cat-card').count(), available);
    const search = page.locator('[data-tab=coll] input[type=search]');
    const store = async owned => {
      await page.goto(url+'gacha/index.html');
      await page.locator('[data-t=coll]').click();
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
