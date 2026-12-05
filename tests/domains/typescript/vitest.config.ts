import { fileURLToPath } from 'node:url'
import { defineConfig } from 'vitest/config'

export default defineConfig({
  root: fileURLToPath(new URL('../../../', import.meta.url)),
  test: {
    dir: fileURLToPath(new URL('.', import.meta.url)),
    setupFiles: 'tests/should.mts',
    coverage: {
      // テストはビルド済みパッケージを使い、カバレッジはソースマップで元の TypeScript に対応付ける。
      include: ['src/domains/typescript/dist/**/*.js'],
      reportsDirectory: '.artifacts/coverage/domain-typescript',
    },
  },
})
