import { fileURLToPath } from 'node:url'
import { defineConfig } from 'vitest/config'

export default defineConfig({
  root: fileURLToPath(new URL('../../../', import.meta.url)),
  test: {
    environment: 'jsdom',
    dir: fileURLToPath(new URL('.', import.meta.url)),
    setupFiles: 'tests/should.mts',
    coverage: {
      include: ['src/libraries/web-ui/**/*.js'],
      exclude: ['**/eslint.config.*'],
      reportsDirectory: '.artifacts/coverage/web-ui',
    },
  },
})
