import { spawn } from 'node:child_process';
import { mkdir, mkdtemp, readdir, writeFile } from 'node:fs/promises';
import { createRequire } from 'node:module';
import { join, resolve } from 'node:path';
import { parseArgs } from 'node:util';
import { build, preview } from 'vite';

const root = resolve(import.meta.dirname, '../..');
const { values } = parseArgs({
  options: {
    help: { type: 'boolean' },
    'update-snapshots': { type: 'boolean' },
    page: { type: 'string', multiple: true },
    'fail-on': { type: 'string' },
  },
});
if (values.help) {
  console.log(`npm run design-qa -- [--update-snapshots] [--page <đường dẫn.html>] [--fail-on high|medium|low]
Đường dẫn trang tính từ design/ và có thể lặp --page. Mặc định kiểm mọi trang.
Ảnh chuẩn nằm trong tests/visual/baselines. Báo cáo và ảnh sai khác nằm trong scripts/design-qa/.runs.`);
  process.exit(0);
}
if (values['fail-on'] && !['high', 'medium', 'low'].includes(values['fail-on'])) {
  throw new Error('--fail-on nhận high, medium hoặc low');
}

async function htmlFiles(directory, prefix = '') {
  const entries = await readdir(directory, { withFileTypes: true });
  return (await Promise.all(entries.map((entry) => {
    const name = prefix + entry.name;
    if (entry.isDirectory()) return htmlFiles(join(directory, entry.name), name + '/');
    return entry.isFile() && name.endsWith('.html') ? [name] : [];
  }))).flat().sort();
}

const available = await htmlFiles(join(root, 'design'));
const selected = values.page ? [...new Set(values.page)] : available;
for (const page of selected) {
  if (!available.includes(page)) throw new Error(`Không tìm thấy design/${page}`);
}
if (!selected.length) throw new Error('Không có trang HTML trong design/');

const runsDir = join(import.meta.dirname, '.runs');
await mkdir(runsDir, { recursive: true });
const runDir = await mkdtemp(join(runsDir, 'edge-'));
console.log(`QA giao diện · ${selected.length} trang × 10 cấu hình · ${runDir}`);

const configFile = join(root, 'vite.pages.config.ts');
const outDir = join(runDir, 'site');
const mode = selected.includes('images-review.html') ? 'authoring-local' : 'production';
await build({ configFile, mode, logLevel: 'warn', build: { outDir } });
const built = new Set(await htmlFiles(outDir));
for (const page of selected) {
  if (!built.has(page)) throw new Error(`Bản Pages thiếu ${page}`);
}
const manifest = join(runDir, 'pages.json');
await writeFile(manifest, JSON.stringify(selected));

const server = await preview({
  configFile,
  appType: 'mpa',
  build: { outDir },
  preview: { host: '127.0.0.1', port: 0, strictPort: true, open: false },
});
try {
  const address = server.httpServer.address();
  const baseURL = new URL(server.config.base, `http://127.0.0.1:${address.port}/`).href;
  const require = createRequire(import.meta.url);
  const cli = require.resolve('@playwright/test/cli');
  const args = [cli, 'test', '--config', 'tests/visual/playwright.config.mjs',
    values['update-snapshots'] ? '--update-snapshots=changed' : '--update-snapshots=none'];
  const result = await new Promise((done, reject) => {
    const child = spawn(process.execPath, args, {
      cwd: root,
      stdio: 'inherit',
      env: {
        ...process.env,
        DESIGN_QA_URL: baseURL,
        DESIGN_QA_MANIFEST: manifest,
        DESIGN_QA_OUTPUT: runDir,
        DESIGN_QA_FAIL_ON: values['fail-on'] ?? '',
      },
    });
    child.once('error', reject);
    child.once('exit', (code) => done(code ?? 1));
    // Give the test runner a chance to close browser processes and write the report on Ctrl+C.
    process.once('SIGINT', () => child.kill('SIGINT'));
  });
  process.exitCode = result;
} finally {
  await new Promise((done, reject) => {
    server.httpServer.close((error) => error ? reject(error) : done());
    server.httpServer.closeAllConnections();
  });
}
