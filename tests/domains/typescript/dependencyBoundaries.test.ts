import { fileURLToPath } from 'node:url'
import { ESLint } from 'eslint'
import { beforeAll, describe, it } from 'vitest'

const lint = new ESLint({ cwd: fileURLToPath(new URL('../../../src/domains/typescript', import.meta.url)) })
const lintOptions = { filePath: 'example.ts' }
const 依存違反の診断 = 'Domain only imports its own modules and the date/time library.'

describe('共有Domainに適用するESLintの依存制約', () => {
  beforeAll(async () => {
    await lint.lintText('export {}', lintOptions)
  }, 30_000)

  it.each([
    ['フロントエンドへの型専用import', "import type { TimeRecordService } from '../../frontends/react/src/presentation/timeRecords/timeRecordService'"],
    ['Reactからの再エクスポート', "export { useState } from 'react'"],
    ['Node固有APIへの未使用のimport', "import { randomUUID } from 'node:crypto'"],
    ['Fastifyへのimport', "import Fastify from 'fastify'"],
    ['日時ライブラリのサブパスへのimport', "export type { Temporal } from 'temporal-polyfill/subpath'"],
    ['日時ライブラリに似た名前のパッケージへのimport', "export type { Temporal } from 'temporal-polyfill-extra'"],
  ])('%sを依存違反として検出します', async (_, code) => {
    const messages = (await reportedDiagnostics(code))
      .filter(diagnostic => diagnostic.ruleId === 'no-restricted-imports')
      .map(diagnostic => diagnostic.message)

    messages.should.have.lengthOf(1)
    messages[0].should.include(依存違反の診断)
  })

  it.each([
    ['React', "export type Example = import('react').ReactNode"],
    ['親ディレクトリ', "export type Example = import('../other.js').Example"],
    ['日時ライブラリのサブパス', "export type Example = import('temporal-polyfill/subpath').Example"],
    ['日時ライブラリに似た名前のパッケージ', "export type Example = import('temporal-polyfill-extra').Example"],
  ])('型importによる%sへの依存を検出します', async (_, code) => {
    const diagnostics = await reportedDiagnostics(code)

    diagnostics.should.deep.include({ ruleId: 'no-restricted-syntax', message: 依存違反の診断 })
  })

  it('fetchによる直接通信を検出します', async () => {
    const diagnostics = await reportedDiagnostics("void fetch('/api/time-records')")

    diagnostics.map(diagnostic => diagnostic.ruleId).should.include('no-restricted-globals')
  })

  it.each([
    ['バックエンド', "void import('../../backends/node/app.js')"],
    ['Domain内のモジュール', "void import('./timeRecord.js')"],
    ['日時ライブラリ', "void import('temporal-polyfill')"],
  ])('%sへの動的importを検出します', async (_, code) => {
    const diagnostics = await reportedDiagnostics(code)

    diagnostics.should.deep.include({ ruleId: 'no-restricted-syntax', message: 'Domain dependencies must be statically inspectable.' })
  })

  it.each([
    ['内部モジュールの参照', "export type { TimeRecord } from './timeRecord.js'"],
    ['日時ライブラリtemporal-polyfillの型の参照', "export type { Temporal } from 'temporal-polyfill'"],
    ['内部モジュールへの型import', "export type Example = import('./timeRecord.js').TimeRecord"],
    ['日時ライブラリtemporal-polyfillへの型import', "export type Example = import('temporal-polyfill').Temporal.Instant"],
  ])('%sを許可します', async (_, code) => {
    const diagnostics = await reportedDiagnostics(code)

    diagnostics.should.deep.equal([])
  })
})

async function reportedDiagnostics(code: string) {
  const [report] = await lint.lintText(code, lintOptions)
  return report.messages.map(({ ruleId, message }) => ({ ruleId, message }))
}
