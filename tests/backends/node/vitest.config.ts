import { fileURLToPath } from 'node:url'
import { configDefaults, defineConfig } from 'vitest/config'

/** Nodeのビルドで展開した応答変換を、テスト実行とカバレッジの共通対象にするためのパス。 */
const builtTimeRecordResponse = 'src/backends/node/dist/api/timeRecords/timeRecordResponse.js'

/** Nodeのビルドで展開したプロジェクト応答変換のパス。 */
const builtProjectResponse = 'src/backends/node/dist/api/projects/projectResponse.js'

/** Nodeのビルドで保存用マッピングを展開した変換モジュールのパス。 */
const builtStoredTimeRecordMapping = 'src/backends/node/dist/infrastructure/timeRecords/storedTimeRecordMapping.js'

export default defineConfig({
  root: fileURLToPath(new URL('../../../', import.meta.url)),
  resolve: {
    alias: [{
      // エンドポイントとマッパー単体のテストは、どちらも Node 側のビルドで展開した応答マッパーを使う。
      find: /^.*\/timeRecordResponse\.js$/,
      replacement: fileURLToPath(
        new URL(`../../../${builtTimeRecordResponse}`, import.meta.url),
      ),
    }, {
      find: /^.*\/projectResponse\.js$/,
      replacement: fileURLToPath(
        new URL('../../../' + builtProjectResponse, import.meta.url),
      ),
    }, {
      find: /^.*\/storedTimeRecordMapping\.js$/,
      replacement: fileURLToPath(
        new URL(`../../../${builtStoredTimeRecordMapping}`, import.meta.url),
      ),
    }],
  },
  test: {
    dir: fileURLToPath(new URL('.', import.meta.url)),
    setupFiles: 'tests/should.mts',
    exclude: [...configDefaults.exclude, '**/*.integration.test.ts'],
    coverage: {
      include: ['src/backends/node/**/*.ts', builtTimeRecordResponse, builtProjectResponse, builtStoredTimeRecordMapping],
      exclude: ['**/*.d.ts'],
      reportsDirectory: '.artifacts/coverage/backend-node',
    },
  },
})
