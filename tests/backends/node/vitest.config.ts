import { fileURLToPath } from 'node:url'
import { configDefaults, defineConfig } from 'vitest/config'

const builtTimeRecordResponse = 'src/backends/node/dist/api/timeRecords/timeRecordResponse.js'

export default defineConfig({
  root: fileURLToPath(new URL('../../../', import.meta.url)),
  resolve: {
    alias: [{
      // The Node build expands the response mapper for both endpoint and direct mapper tests.
      find: /^.*\/timeRecordResponse\.js$/,
      replacement: fileURLToPath(
        new URL(`../../../${builtTimeRecordResponse}`, import.meta.url),
      ),
    }],
  },
  test: {
    dir: fileURLToPath(new URL('.', import.meta.url)),
    setupFiles: 'tests/should.mts',
    exclude: [...configDefaults.exclude, '**/*.integration.test.ts'],
    coverage: {
      include: ['src/backends/node/**/*.ts', builtTimeRecordResponse],
      exclude: ['**/*.d.ts'],
      reportsDirectory: '.artifacts/coverage/backend-node',
    },
  },
})
