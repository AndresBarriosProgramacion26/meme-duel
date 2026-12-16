// Sau npm run build:pages, chạy node design/check-languages.mjs [thư-mục-Pages].
// Kiểm đúng trang đã đóng gói, kể cả các tệp ngôn ngữ chỉ nạp khi được chọn.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { chromium } from '@playwright/test';
import { preview } from 'vite';

const root = resolve(import.meta.dirname, '..');
const { locales } = JSON.parse(readFileSync(resolve(root, 'arena/data/i18n/common.json'), 'utf8'));
const server = await preview({
  root, configFile: false, base: '/meme-duel/', logLevel: 'error',
  preview: { port: 0, host: '127.0.0.1', open: false },
  build: { outDir: resolve(process.argv[2] || resolve(root, 'dist-pages')) },
});
let browser;
try {
  const url = server.resolvedUrls.local[0];
  browser = await chromium.launch({ headless: true });
  for (const [width, height] of [[320, 568], [1280, 720]]) {
    const page = await browser.newPage({
      viewport: { width, height }, isMobile: width < 600, hasTouch: width < 600,
      reducedMotion: 'reduce', serviceWorkers: 'block',
    });
    page.setDefaultTimeout(9000);
    const errors = [];
    page.on('pageerror', e => errors.push(e.message));
    page.on('response', r => { if (r.status() >= 400) errors.push([r.status(), r.url()]); });
    await page.route('**/*', route => route.request().url().startsWith(url) ? route.continue() : route.abort());
    const wait = code => page.waitForFunction(lang => document.documentElement.lang === lang, code);
    const select = page.locator('.topnav select');
    const open = async (path, lang) => {
      await page.goto(url + path, { waitUntil: 'domcontentloaded' });
      await select.waitFor();
      await wait(lang);
    };
    const change = async code => { await select.selectOption(code); await wait(code); };
    await open('home.html', 'vi');
    assert.deepEqual(await select.locator('option').evaluateAll(items => items.map(o => o.value)), locales);
    await page.locator('#join-code').fill('AB12');
    for (const lang of locales) {
      await change(lang);
      assert.equal(await page.inputValue('#join-code'), 'AB12');
      assert(await page.evaluate(() => {
        const bounds = document.querySelector('.home').getBoundingClientRect();
        return [...document.querySelectorAll('.home-actions :is(button,input,a,small)')].every(el => {
          const rect = el.getBoundingClientRect();
          return !rect.width || (rect.right <= bounds.right + 1 && rect.left >= bounds.left - 1);
        });
      }), 'Nút ở trang chủ vượt khung · ' + lang);
    }
    await open('catalog.html?q=AH-01', locales.at(-1));
    await change('vi');
    let title, source;
    for (const lang of [...locales, 'vi']) {
      await change(lang);
      assert.equal(await page.inputValue('#q'), 'AH-01');
      const button = page.locator('.cat-card:not([hidden]) button');
      assert.equal(await button.count(), 1);
      await button.click();
      const report = await page.locator('#detail[open]').evaluate(dialog => {
        const body = dialog.querySelector('.d-body');
        const original = dialog.querySelector('.md-original');
        return {
          name: dialog.querySelector('#d-name').textContent,
          wording: dialog.querySelector('#d-text').textContent,
          print: dialog.querySelector('#d-card .mc-eff').textContent,
          vietnamese: original.querySelector('div').textContent,
          visible: !!original.offsetWidth,
          fits: !body.scrollTop && body.scrollWidth === body.clientWidth &&
            dialog.querySelector('[data-close]').getBoundingClientRect().bottom <= innerHeight,
        };
      });
      title ??= report.name;
      source ??= report.wording;
      assert.equal(report.name, title);
      assert.equal(report.vietnamese, source);
      assert.equal(report.wording, report.print);
      assert.equal(report.visible, lang !== 'vi');
      assert.equal(report.wording === source, lang === 'vi');
      assert(report.fits, 'Chi tiết mở sai vị trí · ' + lang);
      await page.locator('#detail [data-close]').click();
    }
    assert.deepEqual(errors, []);
    console.log(width + '×' + height, locales.length + ' ngôn ngữ · trang chủ, bộ lọc, tên lá, mặt in và lời gốc OK');
    await page.close();
  }
} finally {
  await browser?.close();
  await server.close();
}
