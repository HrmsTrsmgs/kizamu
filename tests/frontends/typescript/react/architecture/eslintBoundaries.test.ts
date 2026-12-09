// @vitest-environment node
import { fileURLToPath } from 'node:url'
import { ESLint } from 'eslint'
import { beforeAll, describe, it } from 'vitest'

/** 製品のフロントエンドと同じ依存規則でサンプルコードを解析する ESLint。 */
const lint = new ESLint({ cwd: fileURLToPath(new URL('../../../../../src/frontends/typescript/react', import.meta.url)) })

describe('Reactに適用するESLintの依存制約', () => {
  beforeAll(async () => {
    // 依存境界の検査を計測する前に、TypeScript・React 用の ESLint 設定を読み込む。
    await lint.lintText('export {}', { filePath: 'src/presentation/timeRecords/example.ts' })
  }, 30_000)

  it.each([
    {
      /** 依存元として検査する画面の層。 */
      from: 'Presentation',
      /** インポート先として検査する層。 */
      to: 'Infrastructure',
      /** 検証するインポート文を置く仮想ファイルのパス。 */
      file: 'src/presentation/timeRecords/example.ts',
      /** 依存境界を越えるかどうかを ESLint に検査させるソース。 */
      code: "import { createTimeRecordApiClient } from '../../infrastructure/timeRecords/timeRecordApiClient'"
    },
    { from: 'Presentation', to: '画面', file: 'src/presentation/timeRecords/example.ts', code: "import { TimeRecorderView } from '../../components/timeRecords/TimeRecorderView'" },
    { from: 'Presentation', to: '画面', file: 'src/presentation/timeRecords/example.ts', code: "export { default } from '../../App.js'" },
    { from: 'Presentation', to: 'プロジェクト画面', file: 'src/presentation/timeRecords/example.ts', code: "export { default } from '../../components/projects/ProjectTabs'" },
    { from: 'プロジェクト画面', to: 'Infrastructure', file: 'src/components/projects/Example.tsx', code: "import { createTimeRecordApiClient } from '../../infrastructure/timeRecords/timeRecordApiClient'" },
    { from: 'Infrastructure', to: '画面', file: 'src/infrastructure/timeRecords/example.ts', code: "import HealthStatusView from '../../components/health/HealthStatusView'" },
    { from: '画面', to: 'Infrastructure', file: 'src/components/timeRecords/Example.tsx', code: "import { createTimeRecordApiClient } from '../../infrastructure/timeRecords/timeRecordApiClient'" },
  ])('$from から $to への静的参照（$code）を依存違反として検出します', async ({ file, code }) => {
    /** 禁止された層間参照を含むコードの解析結果。 */
    const [report] = await lint.lintText(code, { filePath: file })

    report.messages.map(
      /** @param message アクセス規則の検査で ESLint が返した診断。 */
      message => message.ruleId).should.include('no-restricted-imports')
  })

  it.each([
    "void fetch('/api/time-records')",
    "void window.fetch('/api/time-records')",
  ])('Presentationでfetchを使った直接通信（%s）を依存違反として検出します', /** @param code 依存規則の検査に渡す TypeScript のソース。 */ async code => {
    /** 表示状態の層から直接通信した場合の解析結果。 */
    const [report] = await lint.lintText(code, { filePath: 'src/presentation/timeRecords/example.ts' })

    report.messages.map(
      /** @param message アクセス規則の検査で ESLint が返した診断。 */
      message => message.ruleId).should.include('no-restricted-globals')
  })

  it('PresentationからInfrastructureを動的にimportすると依存違反になります', async () => {
    /** 動的 import で依存制約を越えるサンプルの解析結果。 */
    const [report] = await lint.lintText("void import('../../infrastructure/timeRecords/timeRecordApiClient')", { filePath: 'src/presentation/timeRecords/example.ts' })

    report.messages.map(
      /** @param message アクセス規則の検査で ESLint が返した診断。 */
      message => message.ruleId).should.include('no-restricted-syntax')
  })

  it.each([
    {
      /** 依存元として検査する画面の層。 */
      from: 'Presentation',
      /** インポート先として検査する層。 */
      to: 'Domain',
      /** 検証するインポート文を置く仮想ファイルのパス。 */
      file: 'src/presentation/timeRecords/example.ts',
      /** 依存境界を越えるかどうかを ESLint に検査させるソース。 */
      code: "import type { TimeRecord } from 'kizamu-domain-typescript'; export type Record = TimeRecord"
    },
    { from: 'Infrastructure', to: 'Presentation', file: 'src/infrastructure/timeRecords/example.ts', code: "import type { TimeRecordGateway } from '../../presentation/timeRecords/timeRecordGateway'; export type Service = TimeRecordGateway" },
    { from: '画面', to: 'Presentation', file: 'src/components/timeRecords/Example.tsx', code: "export { useTimeRecorder } from '../../presentation/timeRecords/useTimeRecorder'" },
    { from: '起動処理', to: 'Infrastructure', file: 'src/main.tsx', code: "export { createTimeRecordApiClient } from './infrastructure/timeRecords/timeRecordApiClient'" },
  ])('$from から $to への静的参照（$code）を許可します', async ({ file, code }) => {
    /** 許可される依存方向を使うサンプルの解析結果。 */
    const [report] = await lint.lintText(code, { filePath: file })

    report.messages.should.deep.equal([])
  })
})
