// Build bản chơi thử (thư mục design/) để đưa lên GitHub Pages.
import { defineConfig } from 'vite';
import { publishedCards, publishedCoatings } from './scripts/arena/pages-art.mjs';
import { publishedCatalog } from './scripts/arena/pages-catalog.ts';
import { readdirSync, statSync } from 'node:fs';
import { join, relative, resolve } from 'node:path';

const root = resolve(import.meta.dirname, 'design');

// Mọi trang .html trong design/ (kể cả design/fx, design/gacha khi có) đều được build.
function htmlPages(dir: string): Record<string, string> {
  const out: Record<string, string> = {};
  for (const name of readdirSync(dir)) {
    const p = join(dir, name);
    if (statSync(p).isDirectory()) Object.assign(out, htmlPages(p));
    else if (name.endsWith('.html')) out[relative(root, p).replace(/\\/g, '/').replace(/\.html$/, '')] = p;
  }
  return out;
}

export default defineConfig(({ mode }) => {
  // Only the local review tool needs access to unpublished candidates.
  const reviewing = mode === 'authoring-local';
  const input = htmlPages(root);
  if (!reviewing) delete input['images-review'];
  return {
    root,
    base: process.env.PAGES_BASE ?? '/meme-duel/',
    publicDir: resolve(import.meta.dirname, 'public'),
    plugins: reviewing ? [] : [publishedCards(import.meta.dirname), publishedCoatings(import.meta.dirname), publishedCatalog(import.meta.dirname)],
    worker: { plugins: () => reviewing ? [] : [publishedCatalog(import.meta.dirname)] },
    build: {
      copyPublicDir: reviewing,
      outDir: resolve(import.meta.dirname, reviewing ? 'arena/out/authoring-local' : 'dist-pages'),
      emptyOutDir: true,
      rollupOptions: { input },
    },
  };
});
