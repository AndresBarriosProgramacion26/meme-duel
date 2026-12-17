// Run after npm run build:pages. The landing page should not need a network or a sign-in.
import assert from 'node:assert/strict';
import { existsSync } from 'node:fs';
import { resolve } from 'node:path';
import { chromium } from '@playwright/test';
import { preview } from 'vite';

const root = resolve(import.meta.dirname, '../dist-pages');
const server = await preview({
  configFile: false, base: '/meme-duel/', logLevel: 'error',
  preview: { port: 0, host: '127.0.0.1', open: false },
  build: { outDir: root },
});
const base = server.resolvedUrls.local[0];
let browser;
try {
  browser = await chromium.launch();
  for (const width of [320, 390, 768, 1024, 1440]) {
    const page = await browser.newPage({ viewport: { width, height: 850 } });
    const errors = [];
    page.on('pageerror', e => errors.push(e.message));
    page.on('response', r => { if (!r.ok()) errors.push(r.url()); });
    await page.route('**/*', r => {
      if (r.request().url().startsWith(base)) return r.continue();
      errors.push(r.request().url());
      return r.abort();
    });
    await page.goto(base + '?lang=vi');
    for (const lang of ['vi', 'en']) {
      if (lang === 'en') await page.locator('#language').click();
      assert.equal(await page.locator('html').getAttribute('lang'), lang);
      await page.evaluate(() => document.fonts.ready);
      assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth), lang + width);
      const urls = await page.locator('a').evaluateAll(links => links.map(a => a.href));
      for (const url of urls) {
        if (url.startsWith(base)) assert(existsSync(resolve(root, new URL(url).pathname.slice('/meme-duel/'.length))), url);
        else assert(/^https:\/\/(github\.com\/JameSteven404\/meme-duel|discord\.gg\/[\w-]+)(\/|$)/.test(url), url);
      }
      assert.equal(urls.filter(url => url.includes('discord.gg/')).length, 2);
      if (process.env.SHOTS && [390, 1440].includes(width))
        await page.screenshot({ path: resolve(process.env.SHOTS, lang + width + '.png'), fullPage: true });
      for (const id of ['mates', 'duel']) {
        await page.locator('[aria-controls=' + id + ']').click();
        await page.locator('#' + id).evaluate(img => img.decode());
        assert.equal(await page.locator('.screen img:visible').getAttribute('id'), id);
      }
      await page.locator('summary').click();
      assert(await page.locator('details[open]').isVisible());
      await page.locator('summary').click();
      await page.locator('nav a[href="#community"]').click();
      assert.equal(new URL(page.url()).hash, '#community');
    }
    assert.deepEqual(errors, []);
    await page.close();
  }
  console.log('Community · Vietnamese and English · 5 widths · navigation, downloads, images and links OK');
} finally {
  await browser?.close();
  await server.close();
}
