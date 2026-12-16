// Chạy bằng node design/gacha/check-opening.mjs với Chromium của Playwright.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { resolve } from 'node:path';
import { chromium } from '@playwright/test';
import { createServer } from 'vite';

const root = resolve(import.meta.dirname, '../..');
const { cards } = JSON.parse(readFileSync(resolve(root, 'arena/data/source.json'), 'utf8'));
const available = cards.filter(c => c.kind === 'monster' && !c.held);
const pulls = [
  ...available.filter(c => c.rarity === 'UR').slice(0, 2),
  ...available.filter(c => c.rarity !== 'UR').slice(0, 6),
].map(c => ({ card: { ...c, monsterType: c.style }, finish: 'base', isNew: true }));
assert.equal(pulls.length, 8);

const server = await createServer({
  root, configFile: false, logLevel: 'error', cacheDir: resolve(tmpdir(), 'meme-duel-opening-vite'),
  server: { host: '127.0.0.1', port: 0, watch: null, hmr: false }, optimizeDeps: { noDiscovery: true },
});
let browser;
try {
  await server.listen();
  const url = server.resolvedUrls.local[0];
  browser = await chromium.launch({ headless: true });
  const page = await browser.newPage({ reducedMotion: 'no-preference', serviceWorkers: 'block' });
  page.setDefaultTimeout(6000);
  const errors = [];
  page.on('pageerror', e => errors.push(e.message));
  await page.route('**/*', route => route.request().url().startsWith(url) ? route.continue() : route.abort());
  await page.goto(url + 'design/gacha/index.html');
  const button = action => page.locator(`.go [data-act="${action}"]`);
  const preview = page.locator('.go-spot');
  async function deal(skip = false) {
    await page.evaluate(async draws => {
      const { playOpening } = await import('/src/ui/gacha/open.ts');
      const { PACKS } = await import('/src/ui/gacha/gacha.ts');
      window.result = playOpening(PACKS[0], undefined, draws, () => true);
    }, pulls);
    await button(skip ? 'skip' : 'tear').click();
    if (skip) return;
    await page.waitForSelector('.go-grid .gf');
    const backs = await page.locator('.gf').evaluateAll(cells => cells.map(c => c.innerHTML));
    assert.equal(backs.length, pulls.length);
    assert.equal(new Set(backs).size, 1);
    assert.doesNotMatch(backs[0], /gf-front|data-rarity|gf-new/);
  }
  async function summary() {
    await button('done').waitFor();
    assert.equal(await preview.count(), 0);
    assert.equal(await page.locator('.gf.is-flipped .gf-front').count(), pulls.length);
    assert(await button('done').evaluate(el => document.activeElement === el));
  }
  async function result(expected) {
    await page.locator('dialog.go').waitFor({ state: 'detached' });
    assert.equal(await page.evaluate(() => window.result), expected);
  }

  // Bỏ qua trong lúc UR đang lật. Chờ đủ một nhịp để bắt lỗi nút bị dựng lại.
  await deal();
  const stable = await page.evaluate(async () => {
    const { motionTime } = await import('/design/tokens/runtime.ts');
    document.querySelector('.gf').click();
    document.querySelector('.go [data-act="skip"]').click();
    const done = document.querySelector('.go [data-act="done"]');
    await new Promise(resolve => setTimeout(resolve, motionTime('event') + 50));
    return done?.isConnected;
  });
  assert(stable);
  await summary();
  await page.keyboard.press('Escape');
  await result('done');

  // Hai lần bấm cùng nhịp, phóng to lần lượt hoặc bỏ qua cả hàng đợi bằng Esc.
  for (const viewBoth of [true, false]) {
    await deal();
    await page.locator('.gf').evaluateAll((cells, lastTwo) => {
      if (lastTwo) for (const cell of cells.slice(2)) cell.click();
      cells[0].click();
      cells[1].click();
    }, viewBoth);
    await preview.waitFor();
    assert.equal(await preview.count(), 1);
    assert.equal(await button('done').count(), 0);
    assert(await preview.evaluate(el => document.activeElement === el));
    assert.equal(await preview.locator('.gc').getAttribute('data-id'), pulls[0].card.id);
    if (viewBoth) {
      await page.keyboard.press('Enter');
      await page.locator(`.go-spot .gc[data-id="${pulls[1].card.id}"]`).waitFor();
      assert.equal(await button('done').count(), 0);
    }
    await page.keyboard.press('Escape');
    await summary();
    await button('again').click();
    await result('again');
  }
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await deal(true);
  await summary();
  await page.keyboard.press('Escape');
  await result('done');
  assert.deepEqual(errors, []);
  console.log('Gacha OK · Bỏ qua, Esc, hai UR liên tiếp, Mở tiếp và giảm chuyển động.');
} finally {
  await browser?.close();
  await server.close();
}
