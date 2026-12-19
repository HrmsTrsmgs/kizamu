import { fireEvent, render, screen, within } from '@testing-library/react'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { afterEach, beforeEach, describe, it, vi, type Mock } from 'vitest'
import AuthenticatedTimeRecordsView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/AuthenticatedTimeRecordsView'
import { createProjectGatewayStubWith } from '../../test/createProjectGatewayStub'
import { createTimeRecordGatewayStub } from '../../test/createTimeRecordGatewayStub'

describe('プロジェクトごとの記録画面', () => {
  afterEach(() => vi.useRealTimers())

  it('記録中と待機中のプロジェクトをタブから区別できます', async () => {
    arrangeRecordingAndWaitingProjects({ 記録中: '開発', 待機中: '調査' })

    ;(await screen.findByRole('tab', { name: /開発.*記録中/ })).should.toHaveTextContent('記録中')
    screen.getByRole('tab', { name: /調査/ }).should.not.toHaveTextContent('記録中')
  })

  function arrangeRecordingAndWaitingProjects(projectNames: { 記録中: string; 待機中: string }) {
    const 記録中のプロジェクト = new Project(projectNames.記録中, 'recording')
    const 待機中のプロジェクト = new Project(projectNames.待機中, 'waiting')
    const 記録 = new TimeRecord('record', Temporal.Instant.from('2026-08-01T09:00:00Z'), null, 記録中のプロジェクト)
    arrangeRecordingScreen([記録中のプロジェクト, 待機中のプロジェクト], [記録])
  }

  describe('別々のプロジェクトで1時間重なる2時間の終了済み記録から開発を選んだとき', () => {
    /** 選んだ開発プロジェクトの一覧に表示された唯一の記録の行。 */
    let 開発の行: HTMLElement

    beforeEach(async () => {
      /** 表示対象の記録が所属するプロジェクト。 */
      const 開発 = new Project('開発', 'development')
      /** 開発の記録と重なる別の記録が所属するプロジェクト。 */
      const 調査 = new Project('調査', 'research')
      /** 開発の記録が始まる時刻。 */
      const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
      arrangeRecordingScreen([開発, 調査], [
        new TimeRecord('development-record', 開始時刻, 開始時刻.add({ hours: 2 }), 開発),
        new TimeRecord('research-record', 開始時刻.add({ hours: 1 }), 開始時刻.add({ hours: 3 }), 調査),
      ])

      fireEvent.click(await screen.findByRole('tab', { name: /開発/ }))

      /** 選んだ開発プロジェクトの作業記録一覧。 */
      const 一覧 = await screen.findByRole('list', { name: '作業記録一覧' })
      開発の行 = await within(一覧).findByRole('listitem')
    })

    it('別々のプロジェクトで1時間重なる2時間の記録は開発の行に実質時間1時間30分と表示します', () => {
      開発の行.should.toHaveTextContent(/実質時間\s*1時間30分/)
    })

    it('終了済みの記録の行には作業時間の代わりに実時間を表示します', () => {
      開発の行.should.toHaveTextContent(/実時間\s*2時間0分/)
      開発の行.should.not.toHaveTextContent('作業時間')
    })

    // 実質時間 17: 重なり方が変わる時間帯ごとの割合を時間順に表示する契約です。表示の形や区切り方は未確定です。
    // ViewModelの時間帯取得（実質時間14）と割合整形（実質時間13）ができ、割合の併記を扱うときに解除する。
    it.skip('重なり方が途中で変わる記録の行には時間帯ごとの割合を時間順に表示します', () => {
      開発の行.should.toHaveTextContent(/100%.*50%/)
    })
  })

  describe('開発と調査の両方に進行中の記録があるとき', () => {
    type ProjectStartTimes = { 開発: string; 調査: string }
    let 開発: Project
    let 調査: Project

    beforeEach(() => {
      開発 = new Project('開発', '開発')
      調査 = new Project('調査', '調査')
    })

    it('プロジェクトのタブを選ぶとそのプロジェクトの作業記録だけが一覧に表示されます', async () => {
      arrangeProjectRecords({ 開発: '2026-08-01T09:00:00Z', 調査: '2026-08-01T10:30:00Z' })

      fireEvent.click(await screen.findByRole('tab', { name: /調査/ }))

      const list = await screen.findByRole('list', { name: '作業記録一覧' })
      Array.from(list.querySelectorAll('li time'), it => it.getAttribute('datetime')).should.deep.equal(['2026-08-01T10:30:00.000Z'])
    })

    it('タブを切り替えると選んだプロジェクトの記録中の経過時間が表示されます', async () => {
      arrangeProjectRecordsAt(
        '2026-08-01T11:00:00Z', { 開発: '2026-08-01T09:00:00Z', 調査: '2026-08-01T10:30:00Z' })
      fireEvent.click(await screen.findByRole('tab', { name: /開発/ }))

      fireEvent.click(await screen.findByRole('tab', { name: /調査/ }))

      記録操作欄().getByText('0時間30分').should.toBeInTheDocument()
    })

    function arrangeProjectRecordsAt(
      now: string, startedAt: ProjectStartTimes,
    ) {
      vi.useFakeTimers({ toFake: ['Date'] })
      vi.setSystemTime(Temporal.Instant.from(now).epochMilliseconds)
      arrangeProjectRecords(startedAt)
    }

    describe('既定の開始時刻で記録している画面', () => {
      /** タブ間の移動によって終了要求が送られないことを観測します。 */
      let 終了要求: Mock<ReturnType<typeof createTimeRecordGatewayStub>['endTimeRecord']>

      beforeEach(() => {
        終了要求 = vi.fn(createTimeRecordGatewayStub().endTimeRecord)
        arrangeProjectRecords(
          { 開発: '2026-08-01T09:00:00Z', 調査: '2026-08-01T10:30:00Z' }, { endTimeRecord: 終了要求 })
      })

      it('タブを切り替えるだけでは進行中の記録を終了しません', async () => {
        fireEvent.click(await screen.findByRole('tab', { name: /開発/ }))

        fireEvent.click(await screen.findByRole('tab', { name: /調査/ }))

        終了要求.should.have.callCount(0)
      })

      it('選んだプロジェクト名が記録操作欄の見出しに表示されます', async () => {
        fireEvent.click(await screen.findByRole('tab', { name: /調査/ }))

        記録操作欄().getByRole('heading', { name: '調査' }).should.toBeInTheDocument()
      })
    })

    /** 所属プロジェクトごとに開始時刻を指定して進行中の記録画面を描画します。 */
    function arrangeProjectRecords(
      startedAt: ProjectStartTimes,
      overrides: Parameters<typeof createTimeRecordGatewayStub>[0] = {},
    ) {
      arrangeRecordingScreen([開発, 調査], [
        new TimeRecord('record-開発', Temporal.Instant.from(startedAt.開発), null, 開発),
        new TimeRecord('record-調査', Temporal.Instant.from(startedAt.調査), null, 調査),
      ], overrides)
    }
  })

  function 記録操作欄() {
    const 操作欄 = screen.getByRole('button', { name: /記録を開始|記録を終了/ }).closest('section')
    if (!操作欄) throw new Error('記録操作欄が見つかりません')
    return within(操作欄)
  }

  /** 指定したプロジェクトと作業記録を返す取得先を使って画面を描画します。 */
  function arrangeRecordingScreen(
    projects: readonly Project[],
    records: readonly TimeRecord[],
    overrides: Parameters<typeof createTimeRecordGatewayStub>[0] = {},
  ) {
    render(<AuthenticatedTimeRecordsView
      projectGateway={createProjectGatewayStubWith({ getProjects: async () => [...projects] })}
      timeRecords={createTimeRecordGatewayStub({ getTimeRecords: async () => [...records], ...overrides })}
      onSignOut={vi.fn()}
      onAuthenticationRequired={vi.fn()}
    />)
  }
})
