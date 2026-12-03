import { fileURLToPath } from 'node:url'
import { configDefaults, defineConfig } from 'vitest/config'

/** Nodeのビルドで展開した応答変換を、テスト実行とカバレッジの共通対象にするためのパス。 */
const builtTimeRecordResponse = 'src/backends/node/dist/api/timeRecords/timeRecordResponse.js'

export default defineConfig({
  root: fileURLToPath(new URL('../../../', import.meta.url)),
  resolve: {
    alias: [{
      // エンドポイントとマッパー単体のテストは、どちらも Node 側のビルドで展開した応答マッパーを使う。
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
