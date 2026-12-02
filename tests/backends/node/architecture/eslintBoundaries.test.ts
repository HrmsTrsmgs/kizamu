// @vitest-environment node
import { fileURLToPath } from 'node:url'
import { ESLint } from 'eslint'
import { beforeAll, describe, it } from 'vitest'

/** Nodeの実際のESLint設定に対して依存関係の例を検査するインスタンス。 */
const lint = new ESLint({ cwd: fileURLToPath(new URL('../../../../src/backends/node', import.meta.url)) })

describe('Nodeに適用するESLintの依存制約', () => {
  beforeAll(async () => {
    await lint.lintText('export {}', { filePath: 'application/timeRecords/example.ts' })
  }, 30_000)

  it.each([
    "import { timeProvider } from '../../infrastructure/timeRecords/timeProvider.js'; void timeProvider",
    "import type { GoogleIdTokenVerifier } from '../../infrastructure/authentication/googleIdTokenVerifier.js'; export type Verifier = GoogleIdTokenVerifier",
  ])('ApplicationからInfrastructureへの静的参照（%s）を依存違反として検出します', /** @param code ApplicationからInfrastructureを参照する検査用ソース。 */ async code => {
    /** 禁止した静的参照を検査した結果。 */
    const [report] = await lint.lintText(code, { filePath: 'application/timeRecords/example.ts' })

    report.messages.map(/** @param message ESLintが検出した診断。 */ message => message.ruleId).should.include('no-restricted-imports')
  })
  it.each([
    { from: 'Application', to: 'API', file: 'application/timeRecords/example.ts', code: "import type { IdTokenVerifier } from '../../api/authentication/bearerAuthentication.js'; export type Verifier = IdTokenVerifier" },
    { from: 'Infrastructure', to: 'API', file: 'infrastructure/timeRecords/example.ts', code: "import type { IdTokenVerifier } from '../../api/authentication/bearerAuthentication.js'; export type Verifier = IdTokenVerifier" },
    { from: 'API', to: 'Infrastructure', file: 'api/timeRecords/example.ts', code: "import { timeProvider } from '../../infrastructure/timeRecords/timeProvider.js'; void timeProvider" },
  ])('$from から $to への静的参照を依存違反として検出します', async ({ file, code }) => {
    /** ケースの層とソースで依存違反が検出されたかを確認する結果。 */
    const [report] = await lint.lintText(code, { filePath: file })

    report.messages.map(/** @param message ESLintが検出した診断。 */ message => message.ruleId).should.include('no-restricted-imports')
  })

  it.each([
    { file: 'application/timeRecords/example.ts', code: "import type { User } from 'kizamu-domain-typescript'; export type CurrentUser = User" },
    { file: 'infrastructure/timeRecords/example.ts', code: "import type { TimeRecordRepository } from '../../application/timeRecords/timeRecordRepository.js'; export type Repository = TimeRecordRepository" },
    { file: 'api/timeRecords/example.ts', code: "import type { TimeRecordOperationsFactory } from '../../application/timeRecords/timeRecordOperationsFactory.js'; export type Factory = TimeRecordOperationsFactory" },
    { file: 'app.ts', code: "import { timeProvider } from './infrastructure/timeRecords/timeProvider.js'; void timeProvider" },
  ])('正方向または組み立て役の参照（$file）を許可します', async ({ file, code }) => {
    /** 許可された依存関係で診断が発生しないことを確認する結果。 */
    const [report] = await lint.lintText(code, { filePath: file })

    report.messages.should.deep.equal([])
  })
})
