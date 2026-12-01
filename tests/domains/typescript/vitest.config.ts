import { fileURLToPath } from 'node:url'
import { defineConfig } from 'vitest/config'

export default defineConfig({
  root: fileURLToPath(new URL('../../../', import.meta.url)),
  test: {
    dir: fileURLToPath(new URL('.', import.meta.url)),
    setupFiles: 'tests/should.mts',
    coverage: {
      // Tests use the built package; source maps report coverage on the original TypeScript.
      include: ['src/domains/typescript/dist/**/*.js'],
      reportsDirectory: '.artifacts/coverage/domain-typescript',
    },
  },
})
