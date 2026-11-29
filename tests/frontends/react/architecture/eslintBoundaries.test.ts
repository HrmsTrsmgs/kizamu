// @vitest-environment node
import { fileURLToPath } from 'node:url'
import { ESLint } from 'eslint'
import { beforeAll, describe, it } from 'vitest'

const lint = new ESLint({ cwd: fileURLToPath(new URL('../../../../src/frontends/react', import.meta.url)) })

describe('Reactに適用するESLintの依存制約', () => {
  beforeAll(async () => {
    // Load the TypeScript/React lint configuration before timing individual boundary checks.
    await lint.lintText('export {}', { filePath: 'src/presentation/timeRecords/example.ts' })
  }, 30_000)

  it.each([
    { from: 'Presentation', to: 'Infrastructure', file: 'src/presentation/timeRecords/example.ts', code: "import { createTimeRecordApiClient } from '../../infrastructure/timeRecords/timeRecordApiClient'" },
    { from: 'Presentation', to: '画面', file: 'src/presentation/timeRecords/example.ts', code: "import { TimeRecorderView } from '../../components/timeRecords/TimeRecorderView'" },
    { from: 'Presentation', to: '画面', file: 'src/presentation/timeRecords/example.ts', code: "export { default } from '../../App.js'" },
    { from: 'Presentation', to: 'プロジェクト画面', file: 'src/presentation/timeRecords/example.ts', code: "export { default } from '../../components/projects/ProjectTabs'" },
    { from: 'プロジェクト画面', to: 'Infrastructure', file: 'src/components/projects/Example.tsx', code: "import { createTimeRecordApiClient } from '../../infrastructure/timeRecords/timeRecordApiClient'" },
    { from: 'Infrastructure', to: '画面', file: 'src/infrastructure/timeRecords/example.ts', code: "import HealthStatusView from '../../components/health/HealthStatusView'" },
    { from: '画面', to: 'Infrastructure', file: 'src/components/timeRecords/Example.tsx', code: "import { createTimeRecordApiClient } from '../../infrastructure/timeRecords/timeRecordApiClient'" },
  ])('$from から $to への静的参照（$code）を依存違反として検出します', async ({ file, code }) => {
    const [report] = await lint.lintText(code, { filePath: file })

    report.messages.map(message => message.ruleId).should.include('no-restricted-imports')
  })

  it.each([
    "void fetch('/api/time-records')",
    "void window.fetch('/api/time-records')",
  ])('Presentationでfetchを使った直接通信（%s）を依存違反として検出します', async code => {
    const [report] = await lint.lintText(code, { filePath: 'src/presentation/timeRecords/example.ts' })

    report.messages.map(message => message.ruleId).should.include('no-restricted-globals')
  })

  it('PresentationからInfrastructureを動的にimportすると依存違反になります', async () => {
    const [report] = await lint.lintText("void import('../../infrastructure/timeRecords/timeRecordApiClient')", { filePath: 'src/presentation/timeRecords/example.ts' })

    report.messages.map(message => message.ruleId).should.include('no-restricted-syntax')
  })

  it.each([
    { from: 'Presentation', to: 'Domain', file: 'src/presentation/timeRecords/example.ts', code: "import type { TimeRecord } from 'kizamu-domain-typescript'; export type Record = TimeRecord" },
    { from: 'Infrastructure', to: 'Presentation', file: 'src/infrastructure/timeRecords/example.ts', code: "import type { TimeRecordGateway } from '../../presentation/timeRecords/timeRecordGateway'; export type Service = TimeRecordGateway" },
    { from: '画面', to: 'Presentation', file: 'src/components/timeRecords/Example.tsx', code: "export { useTimeRecorder } from '../../presentation/timeRecords/useTimeRecorder'" },
    { from: '起動処理', to: 'Infrastructure', file: 'src/main.tsx', code: "export { createTimeRecordApiClient } from './infrastructure/timeRecords/timeRecordApiClient'" },
  ])('$from から $to への静的参照（$code）を許可します', async ({ file, code }) => {
    const [report] = await lint.lintText(code, { filePath: file })

    report.messages.should.deep.equal([])
  })
})
