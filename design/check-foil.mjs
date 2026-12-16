// Run npm run build:pages first. Verify the actual shipped assets and gesture owners.
import { preview } from 'vite';
import assert from 'node:assert/strict';
import { resolve } from 'node:path';
import { chromium, firefox, webkit } from '@playwright/test';

const root = resolve(import.meta.dirname, '..');
const server = await preview({
  configFile: false, root, base: '/meme-duel/', logLevel: 'error',
  build: { outDir: 'dist-pages' }, preview: { port: 0, host: '127.0.0.1', open: false },
});
try {
  const url = server.resolvedUrls.local[0];
  const cases = [['meo-o-banh-mi', 'N'], ['meo-lich-su', 'R'], ['meo-ha', 'SR'], ['hoang-thuong', 'UR']];
  for (const [label, engine] of Object.entries({ chromium, firefox, webkit })) {
    if (process.env.MD_ENGINE && label !== process.env.MD_ENGINE) continue;
    const browser = await engine.launch({ headless: true });
    try {
      const page = await browser.newPage({ viewport: { width: 1366, height: 768 }, reducedMotion: 'reduce' });
      const requested = [], errors = [];
      page.on('pageerror', e => errors.push(e.message));
      page.on('response', r => {
        const path = new URL(r.url()).pathname;
        if (path.includes('/foil/')) requested.push(path.split('/').at(-1));
        if (r.status() >= 400) errors.push([path, r.status()]);
      });
      await page.goto(url + 'catalog.html');
      await page.locator('#cards .mc').first().waitFor();
      assert.equal(await page.locator('#cards .mc-inspect').count(), 0);
      assert.equal(requested.length, 0);
      for (const [id, grade] of cases) {
        const row = page.locator('#cards .cat-card').filter({ has: page.locator('[data-id="'+id+'"]') });
        const lg = page.locator('#d-card .mc-inspect');
        await row.locator('button').click();
        await lg.waitFor();
        assert.equal(await lg.getAttribute('data-stock'), grade);
        const rich = grade === 'UR' || grade === 'SR';
        if (rich) await lg.locator('.mc-foil--subject').waitFor({ timeout: 6000 });
        assert.equal(await lg.locator('canvas').count(), rich ? 2 : 0);
        if (rich) {
          const layers = await lg.locator('canvas').evaluateAll(nodes => nodes.map(c => {
            const { data } = c.getContext('2d').getImageData(0, 0, c.width, c.height);
            let pixels = 0;
            for (let i = 3; i < data.length; i += 4) if (data[i]) pixels++;
            return pixels;
          }));
          assert(layers.every(n => n > 30 && n < 420 * 420), grade + ' · ' + layers.join(' · '));
        }
        if (process.env.MD_SHOTS && label === 'chromium') await page.screenshot({path:resolve(process.env.MD_SHOTS,'web-'+grade+'.png')});
        // Read the actual varnish, not the pixels of the underlying picture.
        const fingerprint = () => lg.evaluate(el => {
          const layers = [...el.querySelectorAll('canvas')].map(canvas => {
            const pixels = canvas.getContext('2d').getImageData(0, 0, canvas.width, canvas.height).data;
            let h = 0;
            for (let i = 3; i < pixels.length; i += 4) h = (Math.imul(h, 31) + pixels[i]) >>> 0;
            return h;
          });
          return { layers, rim: getComputedStyle(el, '::before').backgroundImage,
            title: getComputedStyle(el.querySelector('.mc-name span')).backgroundImage };
        });
        const idle = await fingerprint();
        if (rich) {
          await page.waitForTimeout(165);
          assert.deepEqual(await fingerprint(), idle, grade + ' · reduced motion');
        }
        const box = await lg.boundingBox();
        const cx = box.x + box.width / 2, cy = box.y + box.height / 2;
        await page.mouse.move(cx, cy);
        await page.mouse.down();
        await page.mouse.move(cx + .35 * box.width, cy - .15 * box.height, {steps:4});
        await page.waitForFunction(() => document.querySelector('#d-card .mc').style.transform.includes('perspective'));
        if (process.env.MD_SHOTS && label === 'chromium' && grade === 'UR') await page.screenshot({path:resolve(process.env.MD_SHOTS,'web-tilted.png')});
        if (rich) {
          const dragged = await fingerprint();
          assert(dragged.layers.every((h, i) => h !== idle.layers[i]), grade+' · separate subject and frame lighting');
          if (grade === 'UR') {
            assert.notEqual(idle.rim, dragged.rim, 'UR · rainbow turn');
            assert.notEqual(idle.title, dragged.title, 'UR · name foil');
          }
        }
        await page.mouse.up();
        await page.waitForFunction(() => !document.querySelector('#d-card .mc').style.transform);
        assert(await page.locator('#detail').isVisible(), 'drag closed the card');
        await lg.focus();
        await page.keyboard.down('ArrowRight');
        await page.waitForFunction(() => !!document.querySelector('#d-card .mc').style.transform);
        await page.keyboard.up('ArrowRight');
        await page.waitForFunction(() => !document.querySelector('#d-card .mc').style.transform);
        if (rich) {
          assert.deepEqual(await fingerprint(), idle, grade + ' · release restores rest');
          await page.emulateMedia({ reducedMotion: 'no-preference' });
          await page.waitForTimeout(330);
          const animated = await fingerprint();
          assert(animated.layers.every((h, i) => h !== idle.layers[i]), grade + ' · automatic glint');
          await page.emulateMedia({ reducedMotion: 'reduce' });
          await page.waitForFunction((expected) => {
            const card = document.querySelector('#d-card .mc');
            return matchMedia('(prefers-reduced-motion: reduce)').matches &&
              getComputedStyle(card.querySelector('.mc-name span')).backgroundImage === expected;
          }, idle.title, {timeout: 3000});
          assert.deepEqual(await fingerprint(), idle, grade + ' · reduced motion restores rest');
        }
        await page.locator('#detail [data-close]').click();
        assert.equal(await page.locator('#detail:visible').count(), 0);
      }
      assert.deepEqual(requested, ['meo-ha.png', 'hoang-thuong.png']);
      assert.deepEqual(errors, []);
      console.log('PASS',label,'4 prints · 2 masks · drag + keys · separate lighting · idle + reduced motion · no grid requests');
    } finally { await browser.close(); }
  }
} finally { await server.close(); }
