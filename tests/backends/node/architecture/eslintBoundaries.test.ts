// @vitest-environment node
import { fileURLToPath } from 'node:url'
import { ESLint } from 'eslint'
import { beforeAll, describe, it } from 'vitest'

const lint = new ESLint({ cwd: fileURLToPath(new URL('../../../../src/backends/node', import.meta.url)) })

describe('Nodeに適用するESLintの依存制約', () => {
  beforeAll(async () => {
    await lint.lintText('export {}', { filePath: 'application/example.ts' })
  }, 30_000)

  it.each([
    "import { timeProvider } from '../infrastructure/timeRecords/timeProvider.js'; void timeProvider",
    "import type { GoogleIdTokenVerifier } from '../infrastructure/authentication/googleIdTokenVerifier.js'; export type Verifier = GoogleIdTokenVerifier",
  ])('ApplicationからInfrastructureへの静的参照（%s）を依存違反として検出します', async code => {
    const [report] = await lint.lintText(code, { filePath: 'application/example.ts' })

    report.messages.map(message => message.ruleId).should.include('no-restricted-imports')
  })
})
