// node design/check-play.mjs · dùng Chromium của Playwright và máy luật web thật.
// Không kết nối ngang hàng. Từng khung xuất phát được tạo bằng các lệnh hợp lệ.
import assert from 'node:assert/strict';
import { tmpdir } from 'node:os';
import { resolve } from 'node:path';
import { chromium } from '@playwright/test';
import { createServer } from 'vite';

const root = resolve(import.meta.dirname, '..');
const server = await createServer({
  root, configFile: false, logLevel: 'error', cacheDir: resolve(tmpdir(), 'meme-duel-play-vite'),
  server: { host: '127.0.0.1', port: 0, watch: null, hmr: false },
  optimizeDeps: { noDiscovery: true, include: ['peerjs'] },
});
let browser;
try {
  await server.listen();
  const url = server.resolvedUrls.local[0];
  browser = await chromium.launch({ headless: true });
  for (const [width, height, touch, direct] of [[1280, 720, false, false], [320, 568, true, false], [844, 390, true, true]]) {
    const page = await browser.newPage({
      viewport: { width, height }, isMobile: touch, hasTouch: touch,
      reducedMotion: 'reduce', serviceWorkers: 'block',
    });
    page.setDefaultTimeout(8000);
    const errors = [];
    page.on('pageerror', err => errors.push(err.message));
    await page.route('**/*', route => route.request().url().startsWith(url) ? route.continue() : route.abort());
    await page.goto(url + 'design/play.html', { waitUntil: 'domcontentloaded' });
    await page.locator('#start').waitFor();
    assert.equal(await page.getAttribute('html', 'lang'), 'vi');

    // Hết lượt thứ hai. Lá 1 trên tay có thể triệu hồi bằng cách tế lá 2.
    // Bản dọc có lá 52 úp ở bên kia, bản ngang có thể đánh trực tiếp.
    await page.evaluate(async setMonster => {
      const { createMatch } = await import('/src/game/match.ts');
      const { CARD_DB, DECKS } = await import('/src/game/decks.ts');
      const { startDuel } = await import('/design/play.ts');
      const m = createMatch({ decks: [DECKS[0].list, DECKS[2].list], seed: 1, players: [{ kind: 'local' }, { kind: 'local' }] });
      const act = (type = 'nextPhase', args = {}) => m.submit(m.actor(), { type, ...args });
      act(); act(); act('normalSummon', { uid: 2, tributes: [] });
      act(); act(); act(); act();
      if (setMonster) act('set', { uid: 52, tributes: [] });
      act('nextPhase', { to: 'end' }); act(); act(); act();
      window.sent = [];
      const match = {
        subscribe: m.subscribe, dispose: m.dispose,
        submit(p, a) { window.sent.push(a); m.submit(p, a); },
      };
      startDuel({ match, me: 0, names: ['A', 'Bạn{0}$&'], db: CARD_DB });
    }, !direct);
    const calm = () => page.waitForFunction(() =>
      !document.querySelector('#stage').inert && document.querySelector('#hand-me').childElementCount > 0);
    const point = sel => page.locator(sel).first().evaluate(el => {
      const r = el.getBoundingClientRect();
      return { x: r.left + r.width / 2, y: (Math.max(0, r.top) + Math.min(innerHeight, r.bottom)) / 2 };
    });
    const cdp = touch ? await page.context().newCDPSession(page) : null;
    const finger = (event, p) => cdp.send('Input.dispatchTouchEvent', {
      type: 'touch' + event, touchPoints: p ? [{ ...p, id: 12 }] : [],
    });
    const press = sel => touch ? page.locator(sel).tap() : page.locator(sel).click();
    const card = '#stage .mc[data-uid="1"]';
    const zone = '#board .row--me .z--m:nth-child(5)';
    const hidden = '#board .row--opp .mc.mc--back[data-uid="52"]';
    const drag = async (target, cancel = false) => {
      const a = await point(card), b = await point(target);
      if (touch) await finger('Start', a);
      else { await page.mouse.move(a.x, a.y); await page.mouse.down(); }
      for (let i = 1; i <= 6; i++) {
        const p = { x: a.x + i * (b.x - a.x) / 6, y: a.y + i * (b.y - a.y) / 6 };
        if (touch) await finger('Move', p);
        else await page.mouse.move(p.x, p.y);
      }
      assert.equal(await page.locator('.drag-card').count(), 1);
      if (touch) await finger(cancel ? 'Cancel' : 'End');
      else { if (cancel) await page.keyboard.press('Escape'); await page.mouse.up(); }
      assert.equal(await page.locator('.drag-card,.drop-allowed,.drop-over').count(), 0);
    };
    const sent = () => page.evaluate(() => window.sent);
    const choice = '#ch-picks .pick-wrap';
    const selected = page.locator('#ch-picks button[aria-pressed=true]');
    const confirm = '#ch-actions .pbtn--ok';
    const pay = async () => {
      await press('#menu button:first-child');
      await page.locator('#choice[open]').waitFor();
      assert.equal(await selected.count(), 0);
      assert(await page.locator(confirm).isDisabled());
      assert.deepEqual(await sent(), []);
    };
    await calm();

    // Hủy, thả sai vùng, rồi chọn bằng cách bấm như cũ.
    await drag(zone, true);
    await drag('#board .row--opp .z--m:nth-child(5)');
    assert(await page.locator('#menu').isHidden());
    await press(card + ' .card-action-hit');
    await pay();
    await press('#ch-actions .pbtn--ghost');

    // Chuyển sang kéo. Không được tự chọn chi phí hay tự gửi lệnh.
    await drag(zone);
    await pay();
    await press(choice);
    await page.locator('#choice select').selectOption('en');
    await page.waitForFunction(() => document.documentElement.lang === 'en');
    assert.equal(await selected.count(), 1);
    assert.deepEqual(await sent(), []);
    assert(await page.locator('#log-list').evaluate(el => el.textContent.includes('Bạn{0}$&')));
    assert(await page.evaluate(() => !window.dispatchEvent(new Event('beforeunload', { cancelable: true }))));
    await press(confirm);
    await page.locator('#board .mc[data-uid="1"]').waitFor();
    await calm();
    assert.deepEqual(await sent(), [{ type: 'normalSummon', uid: 1, tributes: [2] }]);

    // Bấm chuyển pha, kéo chọn đích, bấm xác nhận. Lá đối thủ úp vẫn kín.
    await press('#phase-btn');
    await page.waitForFunction(() => document.querySelector('#phase-name').textContent === 'Battle');
    await calm();
    if (!direct) assert(await page.locator(hidden).evaluate(el =>
      !el.matches('[data-id],[data-rim],[data-rarity]') && !el.querySelector('.mc-face,img,[data-id],[data-rim],[data-rarity]')));
    await drag(direct ? '#p-opp' : hidden);
    assert.equal((await sent()).length, 2);
    await press('#menu button:first-child');
    const moves = await sent();
    assert.equal(moves[1].type, 'nextPhase');
    assert.deepEqual(moves[2], { type: 'attack', attacker: 1, target: direct ? null : 52 });
    assert.deepEqual(errors, []);
    console.log(width + '×' + height, touch ? 'cảm ứng' : 'chuột', direct ? 'đánh trực tiếp' : 'đánh lá úp', 'OK');
    await page.close();
  }
} finally {
  await browser?.close();
  await server.close();
}
