import { fileURLToPath } from 'node:url'
import { defineConfig } from 'vitest/config'
import react from '@vitejs/plugin-react'

export default defineConfig({
  root: fileURLToPath(new URL('../../../../', import.meta.url)),
  plugins: [react()],
  test: {
    environment: 'jsdom',
    dir: fileURLToPath(new URL('.', import.meta.url)),
    setupFiles: 'tests/frontends/typescript/react/test/setup.ts',
    coverage: {
      include: ['src/frontends/typescript/react/src/**/*.{ts,tsx}'],
      exclude: ['**/*.d.ts'],
      reportsDirectory: '.artifacts/coverage/frontend-react',
    },
  },
})
