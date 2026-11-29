import { fileURLToPath } from 'node:url'
import { configDefaults, defineConfig } from 'vitest/config'

export default defineConfig({
  resolve: {
    alias: [{
      // The Node build expands the response mapper for both endpoint and direct mapper tests.
      find: /^.*\/timeRecordResponse\.js$/,
      replacement: fileURLToPath(
        new URL('../../../src/backends/node/dist/api/timeRecords/timeRecordResponse.js', import.meta.url),
      ),
    }],
  },
  test: { setupFiles: '../../should.mts', exclude: [...configDefaults.exclude, '**/*.integration.test.ts'] },
})
