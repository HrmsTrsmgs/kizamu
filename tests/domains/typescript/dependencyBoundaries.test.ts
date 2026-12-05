import { fileURLToPath } from 'node:url'
import { ESLint } from 'eslint'
import { beforeAll, describe, it } from 'vitest'

/** 共有Domainの実際の設定で、入力したソースの依存違反を検査します。 */
const lint = new ESLint({ cwd: fileURLToPath(new URL('../../../src/domains/typescript', import.meta.url)) })
/** 入力をDomain配下のTypeScriptファイルとして扱うための仮想パス。 */
const lintOptions = {
  /** ESLint が適用する設定を選ぶための仮想ファイル名。 */
  filePath: 'example.ts'
}
/** 静的importや型importでDomainの許可範囲を外れたときに照合する診断文。 */
const 依存違反の診断 = 'Domain only imports its own modules and the date/time library.'

describe('共有Domainに適用するESLintの依存制約', () => {
  beforeAll(async () => {
    await lint.lintText('export {}', lintOptions)
  }, 30_000)

  it.each([
    ['フロントエンドへの型専用import', "import type { TimeRecordGateway } from '../../frontends/typescript/react/src/presentation/timeRecords/timeRecordGateway'"],
    ['Reactからの再エクスポート', "export { useState } from 'react'"],
    ['Node固有APIへの未使用のimport', "import { randomUUID } from 'node:crypto'"],
    ['Fastifyへのimport', "import Fastify from 'fastify'"],
    ['日時ライブラリのサブパスへのimport', "export type { Temporal } from 'temporal-polyfill/subpath'"],
    ['日時ライブラリに似た名前のパッケージへのimport', "export type { Temporal } from 'temporal-polyfill-extra'"],
  ])('%sを依存違反として検出します', async (
    /** テスト名に表示するケースの説明。 */
    _,
    /** 依存規則の検査に渡す TypeScript のソース。 */
    code
  ) => {
    /** import制限の診断だけに絞り、件数と文面の両方を確認します。 */
    const messages = (await reportedDiagnostics(code))
      .filter(
        /** @param diagnostic 依存境界の検査で ESLint が報告した診断。 */
        diagnostic => diagnostic.ruleId === 'no-restricted-imports')
      .map(
        /** @param diagnostic 依存境界の検査で ESLint が報告した診断。 */
        diagnostic => diagnostic.message)

    messages.should.have.lengthOf(1)
    messages[0].should.include(依存違反の診断)
  })

  it.each([
    ['React', "export type Example = import('react').ReactNode"],
    ['親ディレクトリ', "export type Example = import('../other.js').Example"],
    ['日時ライブラリのサブパス', "export type Example = import('temporal-polyfill/subpath').Example"],
    ['日時ライブラリに似た名前のパッケージ', "export type Example = import('temporal-polyfill-extra').Example"],
  ])('型importによる%sへの依存を検出します', async (
    /** テスト名に表示するケースの説明。 */
    _,
    /** 依存規則の検査に渡す TypeScript のソース。 */
    code
  ) => {
    /** 型を介した禁止モジュールへの依存を、規則の識別子と診断文で確認します。 */
    const diagnostics = await reportedDiagnostics(code)

    diagnostics.should.deep.include({
      /** 違反したときに ESLint が報告する規則の識別子。 */
      ruleId: 'no-restricted-syntax',
      /** 依存規則に違反したときに期待する診断メッセージ。 */
      message: 依存違反の診断
    })
  })

  it('fetchによる直接通信を検出します', async () => {
    /** 直接通信が禁止されたグローバル名の参照として検出されたかを調べます。 */
    const diagnostics = await reportedDiagnostics("void fetch('/api/time-records')")

    diagnostics.map(
      /** @param diagnostic 依存境界の検査で ESLint が報告した診断。 */
      diagnostic => diagnostic.ruleId).should.include('no-restricted-globals')
  })

  it.each([
    ['バックエンド', "void import('../../backends/node/app.js')"],
    ['Domain内のモジュール', "void import('./timeRecord.js')"],
    ['日時ライブラリ', "void import('temporal-polyfill')"],
  ])('%sへの動的importを検出します', async (
    /** テスト名に表示するケースの説明。 */
    _,
    /** 依存規則の検査に渡す TypeScript のソース。 */
    code
  ) => {
    /** 動的importの依存先にかかわらず、静的に検査できないことが報告されるかを確認します。 */
    const diagnostics = await reportedDiagnostics(code)

    diagnostics.should.deep.include({
      /** 違反したときに ESLint が報告する規則の識別子。 */
      ruleId: 'no-restricted-syntax',
      /** 依存規則に違反したときに期待する診断メッセージ。 */
      message: 'Domain dependencies must be statically inspectable.'
    })
  })

  it.each([
    ['内部モジュールの参照', "export type { TimeRecord } from './timeRecord.js'"],
    ['日時ライブラリtemporal-polyfillの型の参照', "export type { Temporal } from 'temporal-polyfill'"],
    ['内部モジュールへの型import', "export type Example = import('./timeRecord.js').TimeRecord"],
    ['日時ライブラリtemporal-polyfillへの型import', "export type Example = import('temporal-polyfill').Temporal.Instant"],
  ])('%sを許可します', async (
    /** テスト名に表示するケースの説明。 */
    _,
    /** 依存規則の検査に渡す TypeScript のソース。 */
    code
  ) => {
    /** 許可された依存の例で、余計な診断が出ないことを確かめます。 */
    const diagnostics = await reportedDiagnostics(code)

    diagnostics.should.deep.equal([])
  })
})

/**
 * TypeScriptの断片を検査し、各診断の規則名と文面に絞って返します。
 * @param code 依存規則の検査に渡す TypeScript のソース。
 */
async function reportedDiagnostics(code: string) {
  /** 仮想ファイル1件に対応する検査結果。ここから各規則の診断を取り出します。 */
  const [report] = await lint.lintText(code, lintOptions)
  return report.messages.map(({ ruleId, message }) => ({
    /** 違反したときに ESLint が報告する規則の識別子。 */
    ruleId,
    /** 依存規則に違反したときに期待する診断メッセージ。 */
    message
  }))
}
