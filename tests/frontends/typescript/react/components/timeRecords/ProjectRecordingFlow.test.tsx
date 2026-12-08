import { fireEvent, render, screen, within } from '@testing-library/react'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { afterEach, describe, it, vi } from 'vitest'
import AuthenticatedTimeRecordsView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/AuthenticatedTimeRecordsView'
import { createProjectGatewayStubWith } from '../../test/createProjectGatewayStub'
import { createTimeRecordGatewayStub } from '../../test/createTimeRecordGatewayStub'

describe('プロジェクトごとの記録画面', () => {
  afterEach(() => vi.useRealTimers())

  it('記録中と待機中のプロジェクトをタブから区別できます', async () => {
    ArrangeFor記録中と待機中のプロジェクトをタブから区別できます({ 記録中: '開発', 待機中: '調査' })

    ;(await screen.findByRole('tab', { name: /開発.*記録中/ })).should.toHaveTextContent('記録中')
    screen.getByRole('tab', { name: /調査/ }).should.not.toHaveTextContent('記録中')
  })

  function ArrangeFor記録中と待機中のプロジェクトをタブから区別できます(projectNames: { 記録中: string; 待機中: string }) {
    const 記録中のプロジェクト = new Project(projectNames.記録中, 'recording')
    const 待機中のプロジェクト = new Project(projectNames.待機中, 'waiting')
    const 記録 = new TimeRecord('record', Temporal.Instant.from('2026-08-01T09:00:00Z'), null, 記録中のプロジェクト)
    render(<AuthenticatedTimeRecordsView
      projectGateway={createProjectGatewayStubWith({ getProjects: async () => [記録中のプロジェクト, 待機中のプロジェクト] })}
      timeRecords={createTimeRecordGatewayStub({ getTimeRecords: async () => [記録] })}
      onSignOut={vi.fn()}
      onAuthenticationRequired={vi.fn()}
    />)
  }

  it(
    'プロジェクトのタブを選ぶとそのプロジェクトの作業記録だけが一覧に表示されます',
    async function プロジェクトのタブを選ぶとそのプロジェクトの作業記録だけが一覧に表示されます() {
      Arrangeプロジェクトごとの記録画面([
        { projectName: '開発', startedAt: '2026-08-01T09:00:00Z' },
        { projectName: '調査', startedAt: '2026-08-01T10:30:00Z' },
      ])

      fireEvent.click(await screen.findByRole('tab', { name: /調査/ }))

      const list = await screen.findByRole('list', { name: '作業記録一覧' })
      Array.from(list.querySelectorAll('li time'), it => it.getAttribute('datetime')).should.deep.equal(['2026-08-01T10:30:00.000Z'])
    },
  )

  it('タブを切り替えると選んだプロジェクトの記録中の経過時間が表示されます', async () => {
    ArrangeForタブを切り替えると選んだプロジェクトの記録中の経過時間が表示されます('2026-08-01T11:00:00Z')
    Arrangeプロジェクトごとの記録画面([
      { projectName: '開発', startedAt: '2026-08-01T09:00:00Z' },
      { projectName: '調査', startedAt: '2026-08-01T10:30:00Z' },
    ])
    fireEvent.click(await screen.findByRole('tab', { name: /開発/ }))

    fireEvent.click(await screen.findByRole('tab', { name: /調査/ }))

    const 操作欄 = screen.getByRole('button', { name: /記録を開始|記録を終了/ }).closest('section')
    if (!操作欄) throw new Error('記録操作欄が見つかりません')
    within(操作欄).getByText('0時間30分').should.toBeInTheDocument()
  })

  function ArrangeForタブを切り替えると選んだプロジェクトの記録中の経過時間が表示されます(now: string) {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(Temporal.Instant.from(now).epochMilliseconds)
  }

  it('タブを切り替えるだけでは進行中の記録を終了しません', async () => {
    const 終了要求 = ArrangeForタブを切り替えるだけでは進行中の記録を終了しません([
      { projectName: '開発', startedAt: '2026-08-01T09:00:00Z' },
      { projectName: '調査', startedAt: '2026-08-01T10:30:00Z' },
    ])
    fireEvent.click(await screen.findByRole('tab', { name: /開発/ }))

    fireEvent.click(await screen.findByRole('tab', { name: /調査/ }))

    終了要求.should.have.callCount(0)
  })

  function ArrangeForタブを切り替えるだけでは進行中の記録を終了しません(
    entries: readonly { projectName: string; startedAt: string }[],
  ) {
    const 終了要求 = vi.fn(createTimeRecordGatewayStub().endTimeRecord)
    Arrangeプロジェクトごとの記録画面(entries, { endTimeRecord: 終了要求 })
    return 終了要求
  }

  it('選んだプロジェクト名が記録操作欄の見出しに表示されます', async () => {
    Arrangeプロジェクトごとの記録画面([
      { projectName: '開発', startedAt: '2026-08-01T09:00:00Z' },
      { projectName: '調査', startedAt: '2026-08-01T10:30:00Z' },
    ])

    fireEvent.click(await screen.findByRole('tab', { name: /調査/ }))

    const 操作欄 = screen.getByRole('button', { name: /記録を開始|記録を終了/ }).closest('section')
    if (!操作欄) throw new Error('記録操作欄が見つかりません')
    within(操作欄).getByRole('heading', { name: '調査' }).should.toBeInTheDocument()
  })

  /** @param entries プロジェクトごとの進行中の記録を用意するための所属名と開始時刻。 */
  function Arrangeプロジェクトごとの記録画面(
    entries: readonly { projectName: string; startedAt: string }[],
    overrides: Parameters<typeof createTimeRecordGatewayStub>[0] = {},
  ) {
    const records = entries.map(({ projectName, startedAt }) => {
      const project = new Project(projectName, projectName)
      return { project, record: new TimeRecord(`record-${projectName}`, Temporal.Instant.from(startedAt), null, project) }
    })
    render(<AuthenticatedTimeRecordsView
      projectGateway={createProjectGatewayStubWith({ getProjects: async () => records.map(({ project }) => project) })}
      timeRecords={createTimeRecordGatewayStub({ getTimeRecords: async () => records.map(({ record }) => record), ...overrides })}
      onSignOut={vi.fn()}
      onAuthenticationRequired={vi.fn()}
    />)
  }
})
