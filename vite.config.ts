import { defineConfig } from 'vitest/config';
import { publishedCoatings } from './scripts/arena/pages-art.mjs';

export default defineConfig({
  // The root landing page needs no public directory. The playable Pages
  // bundle selects verified files separately in vite.pages.config.ts.
  plugins: [{ ...publishedCoatings(import.meta.dirname), apply: 'serve' }],
  build: { copyPublicDir: false },
  test: { globals: true, include: ['tests/**/*.test.ts'] },
});
