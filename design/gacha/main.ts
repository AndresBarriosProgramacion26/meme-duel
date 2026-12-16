// Trang demo gacha: nạp toàn bộ kho bài thật từ docs/ (Markdown, qua `?raw` của Vite), gắn ảnh lá rồi gắn ứng dụng.
import { mountNav } from '../shared';
import { buildCatalog, systemNames } from '../../src/ui/gacha/catalog';
import { mountGachaApp } from '../../src/ui/gacha/app';
import { attachCardImages } from '../../src/ui/gacha/images';
import v1 from '../../docs/card-list-v1.md?raw';
import s1 from '../../docs/balance/scores-v1.md?raw';
import s2 from '../../docs/balance/scores-expansion.md?raw';

const exp = import.meta.glob<string>('../../docs/cards/expansion-*.md', { query: '?raw', import: 'default', eager: true });
const files = [
  { set: 'v1', md: v1 },
  ...Object.keys(exp).sort().map((p) => ({ set: p.replace(/.*expansion-(.+)\.md$/, 'exp-$1'), md: exp[p]! })),
];
const catalog = buildCatalog(files, [s1, s2]);
attachCardImages(catalog, import.meta.env.BASE_URL);
mountGachaApp(document.getElementById('app')!, catalog, systemNames(files.map((f) => f.md)));
mountNav('gacha');
