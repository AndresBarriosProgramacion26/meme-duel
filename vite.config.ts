import { defineConfig } from 'vitest/config';

export default defineConfig({
  // The root landing page needs no public directory. The playable Pages
  // bundle selects verified files separately in vite.pages.config.ts.
  build: { copyPublicDir: false },
  test: { globals: true, include: ['tests/**/*.test.ts'] },
});
