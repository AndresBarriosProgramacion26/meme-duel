// Offline end-to-end test. Outputs go to the OS temp directory, never the game.
import {chromium} from '@playwright/test';
import {execFileSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {createRequire} from 'node:module';
import {existsSync, mkdirSync, mkdtempSync, readFileSync, rmSync, statSync, writeFileSync} from 'node:fs';
import {tmpdir} from 'node:os';
import {join, resolve, dirname} from 'node:path';
import {fileURLToPath, pathToFileURL} from 'node:url';
import assert from 'node:assert/strict';
import {reviews, labels} from '../review.mjs';
import {crc32, zip} from './zip.mjs';
import {readCredit,printMark} from './credit.mjs';
import {fileHints, movieContainer, position} from './files.mjs';

for (const [text, ms] of [['00:00', 0],['05:01',301000],['01:05:01,250',3901250],['99:59:59,999',359999999]]) {
    assert.equal(readCredit('',text).atMs, ms);
    assert.equal(printMark(ms),text);
}
assert.equal(readCredit('  ',' '),undefined);
assert.deepEqual(readCredit(' A\u0301nh 🎞 ', '1.02'), {source:'Ánh 🎞',atMs:1020});
for (const source of ['Ảnh “Tú” · O’Neil', 'https://www.youtube.com/@gamethaudem',
    'Bản gốc (https://example.org/watch?v=abc&t=301s)', 'https://example.org?author=@Minh'])
    assert.deepEqual(readCredit(source,'05:01'), {source,atMs:301000});
for (const invalid of ['-1','60:00','07:61','1h02','24:60:00','2.0009','25:','360000','NaN'])
    assert.throws(()=>readCredit('',invalid));
for (const invalid of ['C:\\user\\secret.jpg','https://x:private@site.tld','file:///drive','https://site.tld/?token=no',
    '"D:\\Anh\\anh-01.jpg"', 'Ảnh “D:/Anh/anh-01.jpg”', 'Nguồn:«\\\\share\\01.png»',
    "(file:///temp/01.jpg)", "Nguồn:'E:\\Anh\\02.webp'", '[C:/Anh/03.png]',
    'x\n','\tx','a\u202eb','\ud800','Đ'.repeat(257)])
    assert.throws(()=>readCredit(invalid,''));
const here = dirname(fileURLToPath(import.meta.url));
const root = resolve(here, '../../..');
const catalog = JSON.parse(readFileSync(join(root, 'arena/data/art-inbox.json'), 'utf8'));
const available = new Set(catalog.rows.map(r => r.no));
const hints = fileHints(catalog.rows);
for (const {no, code} of catalog.rows) {
    assert.equal(position(no + '_' + code + '.jpg', available, hints).no, no);
    assert.equal(position(no + '/' + code.toLowerCase() + '.png', available, hints).no, no);
    const wrong = (no === '01' ? '02' : '01') + '-' + code + '_photo.png';
    assert.equal(position(wrong, available, hints).hint, no);
}
assert.equal(position('100-nguoi-dau-1-khi-dot.webp', available, hints).hint, '108');
assert.equal(position('100 Người Đấu 1 Khỉ Đột (1).png', available, hints).hint, '108');
for (const [stem, no] of [['100 Người Đấu 1 Khỉ Đột - Copy', '108'], ['80 Chữ Ký, 35 Sinh Viên_bản gốc', '29']]) {
    const name = stem.normalize('NFD') + '.png';
    const pending = position(name, available, hints);
    assert.equal(pending.hint, no);
    assert.equal(pending.no, undefined);
    assert.equal(position('01_' + name, available, hints).conflict, true);
    assert.equal(position(no + '/' + name, available, hints).no, no);
    assert.equal(position(no + '_' + name, available, hints).no, no);
}
assert.equal(position('100_nguoi_dau_1_khi_dotx.png', available, hints).no, '100');
assert.equal(position('80_TN13 - Copy.jpg', available, hints).no, '80');
assert.equal(position('01_HY8(2).jpg', available, hints).hint, '12');
assert.equal(position('01 (1).png', available, hints).no, '01');
assert.equal(position('29/80 Chữ Ký, 35 Sinh Viên.png', available, hints).no, '29');
assert.equal(position('01_n19a.jpg', available, hints).no, '01');
assert.equal(crc32(new TextEncoder().encode('123456789')), 0xcbf43926);
assert.equal(position('MD-01/1/01_a.JPG', available).no, '01');
assert.equal(position('03/abc.PNG', available).no, '03');
assert(position('04/02.png', available).reason);
const end = catalog.rows.at(-1).no;
assert(Number(end) >= 100);
assert.equal(position(end + '/00' + end + '-large.webp', available).no, end);
assert.equal(position('MD-01/0100/100.png', available).no, '100');
assert(position(end + '/02.jpg', available).reason);
assert(position('999.png', available).reason);
assert(position('mèo2.png', available).unnamed);
assert.throws(() => zip([{name: '../bad', data: ''}]));
assert.throws(() => zip([{name: 'a.PNG', data: ''}, {name: 'A.png', data: ''}]));

const lab = mkdtempSync(join(tmpdir(), 'md-inbox-'));
const guide = join(lab, 'guide');
const executablePath = [
    process.env.MEME_CHROMIUM, chromium.executablePath(), 'C:/Program Files/Google/Chrome/Application/chrome.exe',
    'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'
].find(p => p && existsSync(p));
const run = (exe, args) => execFileSync(exe, args, {cwd: root, encoding: 'utf8', windowsHide: true,
    env: {...process.env, PYTHONUTF8: '1', PYTHONDONTWRITEBYTECODE: '1'}});
const py = (...args) => run(process.env.PYTHON || 'python', ['-B', ...args]);
const build = () => run(process.execPath, [join(here, 'build.mjs'), '--output', guide]);
const sha = bytes => createHash('sha256').update(bytes).digest('hex');
const fixture = name => readFileSync(join(root, name));
const png = fixture('arena/assets/mark.png');
const award = n => fixture('arena/assets/award-' + n + '.png');
const jpeg = fixture('tests/visual/evidence/card-qa-frames-mobile-before-after.jpg');
const webp = fixture('public/cards/server-lau-doi-nhat.webp');
function file(name, buffer = png) {
    const mimeType = /\.webp$/i.test(name) ? 'image/webp' : /\.jpe?g$/i.test(name) ? 'image/jpeg' : 'image/png';
    return {name, buffer, mimeType};
}

let context;
try {
    console.log(build().trim());
    const pack = readFileSync(join(guide, 'Gom-anh.zip'));
    build();
    assert.deepEqual(readFileSync(join(guide, 'Gom-anh.zip')), pack);
    const html = readFileSync(join(guide, 'Gom-anh.html'), 'utf8');
    assert(!/(?:[A-Z]:[\\/]{1,2}Users[\\/]|file:\/\/\/|localhost|https?:\/\/[^\s"]+\.m?js\b)/i.test(html));
    py('-c', [
        'import csv, json, zipfile, sys',
        'from pathlib import Path',
        'base = Path(sys.argv[1])',
        'rows = json.loads(Path("arena/data/art-inbox.json").read_text(encoding="utf-8"))["rows"]',
        'with zipfile.ZipFile(base / "Gom-anh.zip") as z:',
        '    assert z.testzip() is None',
        '    assert set(z.namelist()) == {"Gom-anh.html", "Danh-sach-anh.csv", "Thu-muc-anh.zip"}',
        '    for name in z.namelist(): assert z.read(name) == (base / name).read_bytes()',
        'with zipfile.ZipFile(base / "Thu-muc-anh.zip") as z:',
        '    assert z.testzip() is None',
        '    assert z.namelist() == ["HUONG-DAN.txt"] + [r["no"] + "/" for r in rows]',
        '    assert all(z.getinfo(r["no"] + "/").is_dir() for r in rows)',
        'csv_path = base / "Danh-sach-anh.csv"',
        'assert csv_path.read_bytes().startswith(bytes([239, 187, 191]))',
        'with csv_path.open(encoding="utf-8-sig", newline="") as f: entries = list(csv.reader(f))',
        'assert [e[:2] for e in entries[1:]] == [[r["no"], r["code"]] for r in rows]',
    ].join('\n'), guide);
    // Only the one HTML file is present beside the browser entry point.
    const pageFile = join(lab, 'standalone', 'Gom-anh.html');
    mkdirSync(dirname(pageFile));
    writeFileSync(pageFile, html);
    context = await chromium.launchPersistentContext(join(lab, 'profile'), {
        executablePath, headless: true, offline: true, acceptDownloads: true, serviceWorkers: 'block',
        downloadsPath: join(lab, 'downloads'), reducedMotion: 'reduce', locale: 'vi-VN',
        args: ['--disk-cache-dir=' + join(lab, 'cache'), '--crash-dumps-dir=' + join(lab, 'dumps'),
            '--disable-crash-reporter', '--disable-metrics', '--disable-background-networking',
            '--disable-component-update', '--disable-sync', '--disable-default-apps', '--no-first-run']
    });
    const page = await context.newPage();
    const errors = [];
    page.setDefaultTimeout(7000);
    page.on('pageerror', err => errors.push(err.message));
    page.on('console', msg => { if (msg.type() === 'error') errors.push(msg.text().slice(0, 160)); });
    page.on('request', req => {
        if (!/^(?:data:|blob:)/.test(req.url()) && req.url() !== pathToFileURL(pageFile).href)
            errors.push('Unexpected request: ' + req.url().slice(0, 60));
    });
    const loc = selector => page.locator(selector);
    const click = selector => loc(selector).first().click();
    const filled = async () => loc('#rows .filled').evaluateAll(nodes => nodes.map(n => n.dataset.no));
    const idle = () => page.waitForFunction(() => !document.querySelector('#pick').disabled);
    // Probe registration without navigating away. A real reload and dismissal
    // below also exercise the native, activation-gated Chromium prompt.
    const guarded = async expected => assert.equal(await page.evaluate(() =>
        !window.dispatchEvent(new Event('beforeunload', {cancelable:true}))), expected);
    const pick = async entries => { await loc('#files').setInputFiles(entries); await idle(); };
    const clear = async () => { await click('#clear'); await click('#confirm'); await loc('#clear').waitFor({state: 'hidden'}); };
    const focused = selector => page.waitForFunction(s => document.activeElement?.matches(s), selector);
    async function openNumber(opener = loc('#queue .assign').first()) {
        assert.equal(await loc('#queue select, #queue option').count(), 0);
        assert.equal(await opener.getAttribute('aria-haspopup'), 'dialog');
        const label = await opener.getAttribute('aria-label');
        const reason = await opener.getAttribute('aria-describedby');
        assert.ok(reason && await loc('#' + reason).innerText());
        await opener.press('Enter');
        await focused('#dialog[open] #content select');
        const menu = loc('#content select');
        assert.equal(await menu.getAttribute('aria-label'), label);
        assert.equal(await menu.inputValue(), '');
        assert.equal(await menu.locator('option[value="03"]').count(), 0);
        assert.equal(await loc('#content [role="status"]').count(), 1);
        assert(await loc('#confirm').isDisabled());
        return menu;
    }
    async function measure(width, height, label) {
        await page.setViewportSize({width, height});
        const [body, dialog] = await page.evaluate(async () => {
            await document.fonts.ready;
            const modal = document.querySelector('dialog[open]');
            const overflow = el => el ? el.scrollWidth - el.clientWidth : 0;
            return [overflow(document.documentElement), overflow(modal)];
        });
        assert(body <= 1 && dialog <= 1, label + ' horizontal overflow ' + [width, body, dialog].join(', '));
        if (process.env.MEME_INBOX_KEEP) await page.screenshot({path: join(lab, label + '-' + width + '.png')});
    }
    await page.goto(pathToFileURL(pageFile).href);
    await loc('#row-01').waitFor();
    await guarded(false);
    assert.equal(await loc('script[src], link[rel=stylesheet], iframe').count(), 0);
    const axeSource = readFileSync(createRequire(import.meta.url).resolve('axe-core/axe.min.js'), 'utf8');
    await page.evaluate(axeSource);
    async function checkA11y(label) {
        const violations = await page.evaluate(async () => (await window.axe.run(document, {
            runOnly: {type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']}
        })).violations.map(v => [v.id, v.nodes.slice(0, 3).map(n => n.target)]));
        assert.deepEqual(violations, [], label + ' · ' + JSON.stringify(violations));
    }
    await checkA11y('empty');
    assert.equal(await loc('#rows li').count(), catalog.rows.length);
    for (const r of catalog.rows) {
        if (r.category === 'missing' || r.preview === false) assert.equal(await loc('#row-' + r.no + ' img').count(), 0);
    }
    await page.evaluate(() => Promise.all([...document.querySelectorAll('#rows img')].map(img => { img.loading = 'eager'; return img.decode(); })));
    for (const [w, h] of [[1450, 940], [1024, 768], [820, 1180], [390, 844], [320, 640]])
        await measure(w, h, 'empty');
    await click('#guide');
    await measure(320, 640, 'rules');
    await page.keyboard.press('Escape');
    assert.equal(await loc('#row-03 .origin-open').count(), 0);
    assert.equal(await loc('#rows .origin-open').count(), catalog.rows.filter(r => r.category !== 'reserved').length);
    await page.fill('#search', 'sparkle best wingwoman');
    assert.deepEqual(await loc('#rows .code').allTextContents(), ['HY8']);
    await click('#row-12 .origin-open');
    assert.equal(await loc('.origin h3').innerText(), 'Sparkle Best Wingwoman');
    assert.ok((await loc('.origin').innerText()).includes(labels.status[reviews.HY8.status]));
    const targets = await loc('.origin a').evaluateAll(nodes => nodes.map(a => [a.protocol, a.target, a.rel]));
    assert(targets.length && targets.every(t => t.join('|') === 'https:|_blank|noreferrer noopener'));
    await checkA11y('origin');
    await measure(320, 640, 'origin');
    await page.keyboard.press('Escape');
    assert.equal(await loc('#row-12 .origin-open:focus').count(), 1);
    await page.fill('#search', 'tat thong bao');
    assert.equal(await loc('#rows li').count(), 1);
    for (const code of ['n1', 'BD1', 'F1-2']) {
        await page.fill('#search', code);
        assert.deepEqual(await loc('#rows .code').allTextContents(), [code.toUpperCase()]);
    }
    await page.fill('#search', '');
    await measure(1366, 780, 'home');

    await pick([file('1.JPEG', jpeg), file('03_ảnh riêng.PNG'), file('11_tên.WebP', webp)]);
    assert.deepEqual(await filled(), ['01', '03', '11']);
    assert.equal(await loc('#queue li').count(), 0);
    assert.equal(await loc('#rows .warning').count(), 2);
    await click('[data-mode=warn]');
    assert.deepEqual(await filled(), ['03', '11']);
    await click('[data-mode=all]');
    await click('#row-01 .thumb');
    assert.match(await loc('#content').innerText(), /1424 × 810/);
    await click('#close');
    assert(await loc('#save').isEnabled());
    await guarded(true);
    await page.evaluate(() => {
        document.addEventListener('click', function cancelOne(event) {
            if (!event.target.matches('a[download]')) return;
            document.removeEventListener('click', cancelOne);
            event.preventDefault();
        });
    });
    await click('#save');
    assert.match(await loc('#notice').innerText(), /không tạo được ZIP/);
    assert.equal(await loc('a[download]').count(), 0);
    await guarded(true);
    const pendingDownload = page.waitForEvent('download', {timeout:25000});
    await click('#save');
    const transfer = await pendingDownload;
    const expected = 'Meme-Duel-' + catalog.batch + '.zip';
    assert.equal(transfer.suggestedFilename(), expected);
    const path = join(lab, expected);
    await transfer.saveAs(path);
    await guarded(false);
    const report = JSON.parse(py('scripts/arena/ingest.py', path, '--json'));
    assert(report.ok && report.manifest && !report.staged);
    assert.deepEqual(report.rows.map(r => r.no), ['01', '03', '11']);
    assert.deepEqual(report.rows.map(r => r.sha256), [jpeg, png, webp].map(sha));
    assert.deepEqual(report.rows.map(r => r.file), ['01.jpg', '03.png', '11.webp']);
    assert(!readFileSync(path).includes('ảnh riêng'));
    py('-c', [
        'import sys, zipfile, pathlib, json',
        'sys.path.insert(0, "scripts/arena")',
        'import ingest',
        'ingest.LOCAL = pathlib.Path(sys.argv[2]) / "received"',
        'r = ingest.inspect_zip(sys.argv[1], save=True)',
        'assert r["ok"] and r["manifest"] and r["staged"]',
        'with zipfile.ZipFile(sys.argv[1]) as z:',
        '    assert z.testzip() is None and z.namelist() == ["01.jpg", "03.png", "11.webp", "manifest.json"]',
        '    d = ingest.LOCAL / "anh-den" / pathlib.Path(r["staged"]).name',
        '    for row in r["rows"]: assert (d / row["file"]).read_bytes() == z.read(row["file"])',
    ].join('\n'), path, lab);
    await measure(390, 844, 'picked');
    await pick([file('01_other.png', award(1)), file('02_broken.png', jpeg), file('600.png', award(3))]);
    assert.equal(await loc('#queue li').count(), 3);
    await guarded(true);
    assert(await loc('#save').isDisabled());
    assert.match(await loc('#queue').innerText(), /đã có ảnh/);
    assert.match(await loc('#queue').innerText(), /không đúng định dạng/);
    assert.match(await loc('#queue').innerText(), /ngoài danh sách/);
    await measure(320, 640, 'conflict');
    await checkA11y('conflicts');
    await measure(1366, 830, 'conflict');
    assert.equal(await loc('#queue .assign').count(), 2);
    const freeBytes = async () => Number(await loc('#capacity').getAttribute('data-free-bytes'));
    assert(await loc('#capacity').isVisible());
    assert.match(await loc('#capacity').innerText(), /Còn /);
    const unassignedFree = await freeBytes();
    assert(unassignedFree < 256 * 1024 * 1024);
    const replace = page.getByRole('button', {name: 'Chọn số cho 01_other.png', exact: true});
    await openNumber(replace);
    await page.keyboard.press('Escape');
    await focused('#queue .assign[aria-label="Chọn số cho 01_other.png"]');
    await (await openNumber(replace)).selectOption('01');
    assert.match(await loc('#content [role="status"]').innerText(), /đã có ảnh/);
    await checkA11y('choose number');
    await measure(320, 640, 'number');
    await click('#confirm');
    await focused('#queue .assign[aria-label="Chọn số cho 1.JPEG"]');
    assert.equal(await loc('#queue li').count(), 3);
    assert.match(await loc('#row-01').innerText(), /01_other/);
    assert.match(await loc('#queue').innerText(), /1.JPEG/);
    assert.equal(await freeBytes(), unassignedFree);
    await measure(320, 640, 'space');
    await clear();

    await pick([file('01.png'), file('03.webp', webp), file('mèo10.png', award(3)), file('mèo2.png', award(4))]);
    assert.deepEqual(await filled(), ['01', '03']);
    await click('#suggest');
    assert.match(await loc('.proposals li').first().innerText(), /mèo2\.png/);
    assert.match(await loc('.proposals li').first().innerText(), /02 ·/);
    await measure(390, 844, 'review');
    await checkA11y('natural order');
    await click('#cancel');
    assert.deepEqual(await filled(), ['01', '03']);
    await click('#suggest');
    await click('#confirm');
    assert.deepEqual(await filled(), ['01', '02', '03', '04']);
    assert.match(await loc('#row-04').innerText(), /mèo10\.png/);
    await pick([file('05.png')]);
    assert.match(await loc('#queue').innerText(), /Trùng nội dung/);
    assert(await loc('#save').isDisabled());
    await click('#queue button.muted');
    assert(await loc('#save').isEnabled());
    await page.getByRole('button', {name: 'Đổi số ảnh 02', exact: true}).click();
    await focused('#content select');
    await loc('#content select').selectOption('07');
    await click('#confirm');
    await focused('#row-07');
    assert.deepEqual(await filled(), ['01', '03', '04', '07']);
    await clear();

    const folder = join(lab, 'Album');
    for (const no of ['01', '03']) mkdirSync(join(folder, no), {recursive: true});
    writeFileSync(join(folder, '01', 'sample.PNG'), png);
    writeFileSync(join(folder, '03', 'chiếc lá.webp'), webp);
    writeFileSync(join(folder, 'HUONG-DAN.txt'), 'hướng dẫn');
    await loc('#folders').setInputFiles(folder);
    await idle();
    assert.deepEqual(await filled(), ['01', '03']);
    assert.equal(await loc('#queue li').count(), 0);
    await clear();

    // Native Chromium directory drop, with two independent parent folders.
    const cdp = await context.newCDPSession(page);
    const data = {items: [], files: [join(folder, '01'), join(folder, '03')], dragOperationsMask: 1};
    for (const type of ['dragEnter', 'dragOver', 'drop']) {
        await cdp.send('Input.dispatchDragEvent', {type, x: 145, y: 210, data});
    }
    await loc('#row-01.filled').waitFor();
    await idle();
    assert.deepEqual(await filled(), ['01', '03']);
    await clear();

    await pick([file('không số.png'), file('02.png', award(8)), file('03.jpg', Buffer.alloc(0))]);
    await (await openNumber()).selectOption('05');
    await click('#confirm');
    await focused('#queue li');
    assert.deepEqual(await filled(), ['02', '05']);
    await click('#queue button.muted');
    assert(await loc('#save').isEnabled());
    const picker = page.waitForEvent('filechooser');
    await click('#row-08 button.chooser');
    await (await picker).setFiles(file('khác.webp', webp));
    await idle();
    assert.deepEqual(await filled(), ['02', '05', '08']);
    const leaving = page.waitForEvent('dialog');
    await page.evaluate(() => { setTimeout(() => location.reload(), 0); });
    const prompt = await leaving;
    assert.equal(prompt.type(), 'beforeunload');
    await prompt.dismiss();
    assert.deepEqual(await filled(), ['02', '05', '08']);
    await guarded(true);
    await clear();
    await guarded(false);
    await page.reload();
    await page.evaluate(axeSource);
    await loc('#row-01').waitFor();
    assert.deepEqual(await filled(), []);
    assert.equal(await page.evaluate(() => localStorage.length + sessionStorage.length), 0);

    // Old manually numbered files remain readable, but automatic placement must skip 03.
    await pick([file('a.png'), file('b.png',award(6)), file('c.webp',webp)]);
    await click('#suggest');
    await click('#confirm');
    assert.deepEqual(await filled(), ['01','02','04']);
    await clear();
    await pick([file('03.png')]);
    assert.match(await loc('#row-03 .fileinfo').innerText(), /giữ chỗ/);
    assert.equal(await loc('#meter').getAttribute('value'), '0');
    await click('#row-03 .credit');
    await loc('#credit-source').fill('"D:\\Anh\\anh-03.jpg"');
    await click('#confirm');
    assert(await loc('#dialog').isVisible());
    assert.match(await loc('#credit-error').innerText(), /đường dẫn/);
    await loc('#credit-source').fill('Kênh mẫu · tập 3');
    await loc('#credit-stamp').fill('01:60');
    await click('#confirm');
    assert(await loc('#dialog').isVisible());
    assert.match(await loc('#credit-error').innerText(), /phút/);
    await loc('#credit-stamp').fill('05:01,125');
    await measure(320, 640, 'credit');
    await checkA11y('credit');
    await click('#confirm');
    await focused('#row-03 .credit');
    assert.match(await loc('#row-03 .credit-hint').innerText(),/05:01,125/);
    await page.getByRole('button', {name: 'Đổi số ảnh 03', exact: true}).click();
    await loc('#content select').selectOption('01');
    await click('#confirm');
    assert.doesNotMatch(await loc('#row-01 .fileinfo').innerText(), /giữ chỗ/);
    await click('#row-01 .credit');
    assert.equal(await loc('#credit-source').inputValue(), 'Kênh mẫu · tập 3');
    await loc('#credit-stamp').fill('00:09');
    await page.keyboard.press('Escape');
    const annotated = join(lab,'annotated.zip');
    const withCredit = page.waitForEvent('download');
    await click('#save');
    await (await withCredit).saveAs(annotated);
    const note = JSON.parse(py('scripts/arena/ingest.py',annotated,'--json'));
    assert(note.ok && note.manifest && note.rows[0].no==='01' && note.rows[0].sha256===sha(png));
    assert.deepEqual(note.rows[0].credit,{source:'Kênh mẫu · tập 3', atMs:301125});
    await guarded(false);
    for (const [from, to, dirty] of [['01','02',true],['02','01',false]]) {
        await page.getByRole('button', {name:'Đổi số ảnh ' + from, exact:true}).click();
        await loc('#content select').selectOption(to);
        await click('#confirm');
        await guarded(dirty);
    }
    await click('#row-01 .credit');
    await loc('#credit-stamp').fill('00:01');
    await guarded(true);
    await click('#cancel');
    await loc('#credit-stamp').waitFor({state:'detached'});
    await guarded(false);
    await click('#row-01 .credit');
    await loc('#credit-source').fill('');
    await loc('#credit-stamp').fill('');
    await click('#confirm');
    assert.equal(await loc('#row-01 .credit-hint').count(),0);
    await guarded(true);
    await clear();
    await guarded(false);
    // A number at the start of a title or another card's code is ambiguous.
    // The person preparing the ZIP must decide, even if filenames sort neatly.
    await pick([file('80 Chữ Ký, 35 Sinh Viên_bản gốc.png'), file('100 Người Đấu 1 Khỉ Đột - Copy.png', award(1)),
        file('01_HY8.png', award(2)), file('PK12.png', award(3))]);
    assert.deepEqual(await filled(), []);
    assert(await loc('#save').isDisabled() && await loc('#suggest').isHidden());
    for (const no of ['29', '108', '12', '66']) {
        const menu = await openNumber();
        assert.equal(await menu.locator('option').nth(1).getAttribute('value'), no);
        await menu.selectOption(no);
        await click('#confirm');
    }
    assert.deepEqual(await filled(), ['12','29','66','108']);
    assert(await loc('#save').isEnabled());
    const sources = {29:'Tác giả “Tú”',108:'https://example.org/watch?v=xyz&t=301s'};
    for (const [no, source] of Object.entries(sources)) {
        await click('#row-' + no + ' .credit');
        await loc('#credit-source').fill(source);
        await click('#confirm');
    }
    const corrected = join(lab, 'corrected.zip');
    const fixedDownload = page.waitForEvent('download');
    await click('#save');
    await (await fixedDownload).saveAs(corrected);
    const fixed = JSON.parse(py('scripts/arena/ingest.py', corrected, '--json'));
    assert.deepEqual(fixed.rows.map(r => [r.code, r.sha256]), [
        ['HY8',sha(award(2))],['SV-04',sha(png)],['PK12',sha(award(3))],['N19',sha(award(1))]]);
    assert.deepEqual(fixed.rows.map(r => r.credit?.source), [undefined, sources[29], undefined, sources[108]]);
    await guarded(false);
    await click('#row-12 .credit');
    await loc('#credit-source').fill('  ');
    await guarded(false);
    await click('#confirm');
    await focused('#row-12 .credit');
    await guarded(false);
    await click('#row-29 .credit');
    await loc('#credit-source').fill('Nguồn mới');
    await guarded(true);
    await page.keyboard.press('Escape');
    await loc('#credit-source').waitFor({state:'detached'});
    await guarded(false);
    for (const source of ['Nguồn mới', sources[29]]) {
        await click('#row-29 .credit');
        await loc('#credit-source').fill(source);
        await click('#confirm');
        await focused('#row-29 .credit');
        await guarded(source !== sources[29]);
        if (source !== sources[29]) assert.notEqual(await loc('#size').innerText(), 'Đã tạo ZIP');
    }
    await clear();
    console.log('OK · nhắc rời trang khi chưa xuất · giữ số và nguồn · bỏ qua khi hoàn tác hoặc đã xuất ZIP');
    const hiddenFolder = join(lab, 'sparse', '05', '.thumbnails');
    mkdirSync(hiddenFolder, {recursive:true});
    writeFileSync(join(hiddenFolder, 'preview.png'), png);
    await loc('#folders').setInputFiles(join(lab, 'sparse'));
    await idle();
    assert.deepEqual(await filled(), []);
    assert.equal(await loc('#queue img').count(), 0);
    assert.match(await loc('#queue').innerText(), /thư mục ẩn/);
    await clear();
    for (const num of ['1','01','100',end]) {
        await loc('#search').fill(num);
        assert.equal(await loc('#rows li').count(), 1);
        assert.equal(await loc('#rows li').first().getAttribute('id'),'row-'+num.padStart(2,'0'));
    }
    await loc('#search').fill('');
    // MP4 is preserved as separate, never numbered, never autoplayed media.
    // Only the envelope is tested here. check-film.ps1 exercises real frames.
    const film = Buffer.from('000000106674797069736f6d30303030000000096d6f6f767a000000096d6461746b', 'hex');
    assert(movieContainer(film));
    assert(!movieContainer(film.subarray(0, -1)));
    assert(!movieContainer(Buffer.concat([film, Buffer.from('x')])));
    const otherBrand = Buffer.from(film);
    otherBrand.write('avif', 8);
    assert(!movieContainer(otherBrand));
    const clip = (name = 'X1.mp4', buffer = film) => ({name, buffer, mimeType: 'video/mp4'});
    await loc('#video').setInputFiles(clip('146.mp4'));
    await idle();
    assert(await loc('#save').isDisabled());
    assert.match(await loc('#queue').innerText(), /khăn đỏ/);
    await clear();
    await pick([clip('unrelated.mp4'), file('01.png')]);
    assert(await loc('#save').isDisabled());
    assert(await loc('#add-film').isVisible());
    await click('#queue button.muted');
    await loc('#video').setInputFiles(clip('clip gốc.MP4'));
    await idle();
    assert(await loc('#remove-film').isVisible());
    assert.equal(await freeBytes(), 256 * 1024 * 1024 - film.length - png.length);
    assert(await loc('#save').isEnabled());
    await pick([clip()]);
    assert(await loc('#save').isDisabled());
    await click('#queue button.muted');
    for (const imageCount of [1, 0]) {
        const pendingFilm = page.waitForEvent('download', {timeout:25000});
        await click('#save');
        const packet = join(lab, 'movie' + imageCount + '.zip');
        await (await pendingFilm).saveAs(packet);
        const record = JSON.parse(py('scripts/arena/ingest.py', packet, '--json'));
        assert(record.ok && record.manifest && record.film.sha256 === sha(film));
        assert.equal(record.rows.length, imageCount);
        assert(!readFileSync(packet).includes('clip gốc'));
        await clear();
        if (imageCount) await pick([clip()]);
    }
    await pick([clip('X1.mp4', png)]);
    assert(await loc('#save').isDisabled());
    await clear();
    await pick([clip('X1.mp4', film.subarray(0, -1)),file('01.png')]);
    assert(await loc('#save').isDisabled());
    assert.match(await loc('#queue').innerText(), /chưa tải đủ/);
    await clear();
    await pick([clip()]);
    await click('#remove-film');
    assert(await loc('#save').isDisabled());

    if (process.argv.includes('--timing')) {
        const clock = join(lab,'clock.mp4');
        run('ffmpeg',['-hide_banner','-nostdin','-loglevel','error','-f','lavfi','-i',
          'testsrc=size=320x180:rate=30:duration=10','-an','-pix_fmt','yuv420p','-vcodec','libx264','-threads','2',clock]);
        const calibration=readFileSync(clock);
        await loc('#video').setInputFiles(clock);
        await idle();
        assert.equal(await loc('video').count(),0);
        await click('#show-timing');
        await loc('#adjust').waitFor();
        assert.equal(await loc('video').evaluate(v=>v.paused&&v.muted),true);
        const seek=async v=>loc('#time-film').evaluate((el,n)=>{
            el.value=String(n);el.dispatchEvent(new Event('input'));
        },v);
        await seek(200);
        assert(await loc('#mark-film').isDisabled());
        await seek(1200);
        await click('#mark-film');
        assert.match(await loc('#clock-note').innerText(),/6,800/);
        await click('#test-film');
        await page.waitForFunction(()=>document.querySelector('video').currentTime>=.25);
        await page.waitForFunction(()=>document.querySelector('video').paused);
        assert(Math.abs(await loc('video').evaluate(v=>v.currentTime)-1.34)<.02);
        await click('#reset-film');
        assert(await loc('#reset-film').isDisabled());
        await seek(9999);
        await click('#mark-film');
        assert.match(await loc('#clock-note').innerText(), /9,999.*0,14 giây/);
        assert(await loc('#save').isEnabled());
        const late = page.waitForEvent('download');
        await click('#save');
        const lastFrame = join(lab,'last-frame.zip');
        await (await late).saveAs(lastFrame);
        const tail = JSON.parse(py('scripts/arena/ingest.py',lastFrame,'--json'));
        assert(tail.ok && tail.film.impactMs === 9999 && tail.film.sha256 === sha(calibration));
        await guarded(false);
        await click('#reset-film');
        await guarded(true);
        await seek(9999);
        await click('#mark-film');
        await guarded(false);
        await seek(8200);
        await guarded(false);
        await click('#back-film');
        assert.equal(await loc('#time-film').inputValue(),'8167');
        await click('#next-film');
        await click('#mark-film');
        assert.match(await loc('#clock-note').innerText(),/8,200.*3,000.*8,340/);
        await guarded(true);
        await measure(320,740,'clock');
        await checkA11y('timing');
        await measure(1440,900,'clock');
        await click('#show-timing');
        assert.equal(await loc('video').count(),0);
        await click('#show-timing');
        await loc('#adjust').waitFor();
        assert.equal(await loc('#time-film').inputValue(),'8200');
        const out = page.waitForEvent('download', {timeout:25000});
        await click('#save');
        const packet=join(lab,'clock.zip');
        await (await out).saveAs(packet);
        const report=JSON.parse(py('scripts/arena/ingest.py',packet,'--json'));
        assert(report.ok&&report.film.impactMs===8200&&report.film.sha256===sha(calibration));
        await guarded(false);
        await click('#remove-film');
        await guarded(false);
        assert.equal(await loc('video').count(),0);
        assert(await loc('#timing').isHidden());
        console.log('OK · các mốc 1.200, 8.200 và 9.999 ms · MP4 giữ nguyên SHA-256');
    }

    // A full batch should also survive reversed input order. Read only
    // public fixtures, never user-supplied, pending or unapproved pictures.
    const source = JSON.parse(fixture('arena/data/source.json')).cards;
    const edits = JSON.parse(fixture('arena/data/illustrations.json'));
    const hidden = new Set(catalog.rows.filter(r => r.category === 'missing' || r.preview === false).map(r => r.code));
    const fixtures = [], hashes = new Set();
    for (const card of source) {
        if (edits[card.code]?.mode === 'pending' || hidden.has(card.code)) continue;
        const path = join(root, 'public/cards', (card.art || card.id) + '.webp');
        if (!existsSync(path) || statSync(path).size > 64000) continue;
        const bytes = readFileSync(path), digest = sha(bytes);
        if (hashes.has(digest)) continue;
        fixtures.push(file(catalog.rows[fixtures.length].no + '.WeBP', bytes));
        hashes.add(digest);
        if (fixtures.length === catalog.rows.length) break;
    }
    assert.equal(fixtures.length, catalog.rows.length);
    await pick(fixtures.reverse());
    assert.equal(await loc('#queue li').count(), 0);
    assert.deepEqual(await filled(), catalog.rows.map(r => r.no));
    const pendingAll = page.waitForEvent('download', {timeout:25000});
    await click('#save');
    const all = join(lab, 'full.zip');
    await (await pendingAll).saveAs(all);
    const complete = JSON.parse(py('scripts/arena/ingest.py', all, '--json'));
    assert(complete.ok && complete.manifest);
    assert.deepEqual(complete.rows.map(r => r.sha256), [...hashes]);
    assert.ok(complete.rows.find(r=>r.no==='03').warnings.some(x=>x.includes('giữ chỗ')));
    assert.equal(complete.rows.at(-1).no, end);
    assert.equal(complete.rows[99].file,'100.webp');
    const wanted = catalog.rows.filter(r => r.category !== 'reserved');
    assert.equal(await loc('#meter').evaluate(x => x.value), wanted.length);
    assert.equal(await loc('#meter').evaluate(x => x.max), wanted.length);
    assert.deepEqual(complete.rows.map(r => r.code), catalog.rows.map(r => r.code));
    await clear();
    const priority = wanted.filter(r=>r.category==='missing');
    await pick(fixtures.slice(0,priority.length).map((f, i)=>({...f,name:'Anh_' + (i+1) + '.webp'})));
    await click('#suggest');
    const proposed = () => loc('.proposals li').evaluateAll(nodes=>nodes.map(el=>el.dataset.no));
    assert.deepEqual(await proposed(),priority.map(r=>r.no));
    await loc('#suggest-scope').selectOption('replacement');
    assert.deepEqual(await proposed(),wanted.filter(r=>r.category==='replacement').map(r=>r.no));
    await loc('#suggest-scope').selectOption('all');
    assert.deepEqual(await proposed(),wanted.slice(0,priority.length).map(r=>r.no));
    await loc('#suggest-scope').selectOption('missing');
    await click('#confirm');
    assert.deepEqual(await filled(),priority.map(r=>r.no));
    assert(await loc('#save').isEnabled());
    await clear();
    // A full camera roll must not instantiate a separate catalog for each file.
    await pick(fixtures.map((f, i) => ({...f, name: 'IMG_' + (1001 + i) + '.webp'})));
    assert.equal(await loc('#queue .assign').count(), fixtures.length);
    assert.equal(await loc('#queue option').count(), 0);
    const row = loc('#queue li').nth(9);
    const one = await openNumber(row.locator('.assign'));
    assert.equal(await loc('select').count(), 1);
    assert.equal(await one.locator('option').count(), 1 + catalog.rows.filter(r => r.category !== 'reserved').length);
    await click('#cancel');
    await focused('#queue .assign[aria-label="Chọn số cho IMG_1010.webp"]');
    await loc('#content select').waitFor({state:'detached'});
    const next = await openNumber(row.locator('.assign'));
    await next.press('ArrowDown');
    assert.equal(await next.inputValue(), '01');
    await page.keyboard.press('Tab');
    await focused('#cancel');
    await page.keyboard.press('Tab');
    await focused('#confirm');
    await page.keyboard.press('Enter');
    await focused('#queue .assign[aria-label="Chọn số cho IMG_1011.webp"]');
    assert.deepEqual(await filled(), ['01']);
    assert.equal(await loc('#queue select').count(), 0);
    await loc('#queue button[aria-label="Bỏ IMG_1011.webp"]').click();
    await focused('#queue .assign[aria-label="Chọn số cho IMG_1012.webp"]');
    assert(await loc('#save').isDisabled());
    await clear();
    assert(await loc('#save').isDisabled());
    assert.deepEqual(errors, []);
    console.log('OK · ' + catalog.rows.length + ' số · 6 cỡ màn hình · thả hai thư mục · không gọi mạng · ZIP → kiểm tra → lưu trùng SHA-256');
} finally {
    if (context) await context.close();
    if (process.env.MEME_INBOX_KEEP) console.log('QA · ' + lab);
    else rmSync(lab, {recursive: true, force: true, maxRetries: 3});
}
