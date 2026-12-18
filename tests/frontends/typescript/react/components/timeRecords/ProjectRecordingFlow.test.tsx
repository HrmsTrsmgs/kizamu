import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { afterEach, beforeEach, describe, it, vi, type Mock } from 'vitest'
import AuthenticatedTimeRecordsView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/AuthenticatedTimeRecordsView'
import { createProjectGatewayStubWith } from '../../test/createProjectGatewayStub'
import { createTimeRecordGatewayStub } from '../../test/createTimeRecordGatewayStub'

describe('プロジェクトごとの記録画面', () => {
  afterEach(() => vi.useRealTimers())

  describe('ログイン時の初回取得', () => {
    /** 初回のプロジェクト一覧に応答する操作と、作業記録一覧の取得要求の観測先。 */
    let 初回取得: ReturnType<typeof arrangePendingProjectList>

    beforeEach(async () => {
      初回取得 = arrangePendingProjectList()
      await waitFor(() => 初回取得.プロジェクト一覧要求.mock.calls.should.not.be.empty)
    })

    // 07-初回取得-02 初回の一覧取得順は未検証です。Reactでプロジェクト一覧の成功後に記録を取得することを確認するときに解除します。
    it.skip('ログイン時はプロジェクト一覧の応答を待ち空でも成功後に作業記録全体を一度だけ取得します', async () => {
      const { 応答, 記録一覧要求 } = 初回取得
      記録一覧要求.should.have.callCount(0)

      await act(async () => 応答.resolve([]))

      記録一覧要求.should.have.callCount(1)
    })

    // 07-初回取得-04 初回の通信失敗時の要求は未検証です。Reactでプロジェクト一覧の通信失敗後に記録を取得しないことを確認するときに解除します。
    it.skip('ログイン時にプロジェクト一覧の通信に失敗すると作業記録を取得しません', async () => {
      const { 応答, 記録一覧要求 } = 初回取得

      await act(async () => 応答.reject(new Error('通信失敗')))
      await screen.findByRole('alert')

      記録一覧要求.should.have.callCount(0)
    })

    /**
     * ログイン直後の画面を開き、プロジェクト一覧への応答を保留します。
     * @returns 一覧応答の完了操作と、二つの一覧要求の観測先。
     */
    function arrangePendingProjectList() {
      const 応答 = Promise.withResolvers<readonly Project[]>()
      const プロジェクト一覧要求 = vi.fn(() => 応答.promise)
      const 記録一覧要求 = vi.fn(createTimeRecordGatewayStub().getTimeRecords)
      renderRecordingScreen(プロジェクト一覧要求, { getTimeRecords: 記録一覧要求 })
      return { 応答, プロジェクト一覧要求, 記録一覧要求 }
    }
  })

  it('記録中と待機中のプロジェクトをタブから区別できます', async () => {
    arrangeRecordingAndWaitingProjects({ 記録中: '開発', 待機中: '調査' })

    ;(await screen.findByRole('tab', { name: /開発.*記録中/ })).should.toHaveTextContent('記録中')
    screen.getByRole('tab', { name: /調査/ }).should.not.toHaveTextContent('記録中')
  })

  /**
   * 進行中の記録を持つプロジェクトと、まだ記録していないプロジェクトの二つのタブを描画します。
   * @param projectNames 記録中と待機中のタブに表示する各プロジェクト名。
   */
  function arrangeRecordingAndWaitingProjects(projectNames: { 記録中: string; 待機中: string }) {
    const 記録中のプロジェクト = new Project(projectNames.記録中, 'recording')
    const 待機中のプロジェクト = new Project(projectNames.待機中, 'waiting')
    const 記録 = new TimeRecord('record', Temporal.Instant.from('2026-08-01T09:00:00Z'), null, 記録中のプロジェクト)
    arrangeRecordingScreen([記録中のプロジェクト, 待機中のプロジェクト], [記録])
  }

  describe('開発と調査の両方に進行中の記録があるとき', () => {
    /** 進行中の二件の記録の開始時刻を、開発と調査のプロジェクト別にISO形式の文字列で指定する組。 */
    type ProjectStartTimes = {
      /** 開発に属する記録の開始時刻。 */
      開発: string;
      /** 調査に属する記録の開始時刻。 */
      調査: string
    }
    /** 比較する二つのタブのうち、開発の記録が属するプロジェクト。 */
    let 開発: Project
    /** 開発とは別のタブとして選択する、調査の記録が属するプロジェクト。 */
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

    /**
     * 指定の現在時刻と開始時刻を条件とする、二件の進行中の記録を持つ画面を用意します。
     * @param now 経過時間の計算に使用する現在時刻（ISO形式）。
     * @param startedAt プロジェクトごとに保持する開始時刻。
     */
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

      // 07-接続-04 タブ別の終了操作は未検証です。Reactでボタンからの終了対象と他方の操作可否を確認するときに解除します。
      it.skip('選んだタブの記録だけを終了しても別のタブの記録は引き続き終了できます', async () => {
        arrangeEndResponse()
        fireEvent.click(await screen.findByRole('tab', { name: /調査.*記録中/ }))

        fireEvent.click(screen.getByRole('button', { name: '記録を終了' }))

        ;(await screen.findByRole('button', { name: '記録を開始' })).should.toBeInTheDocument()
        終了要求.mock.calls.map(([record]) => record.id).should.deep.equal(['record-調査'])
        fireEvent.click(screen.getByRole('tab', { name: /開発/ }))
        screen.getByRole('button', { name: '記録を終了' }).should.toBeEnabled()
      })

      /** どちらの記録を指定しても、その記録を終了した応答が返るようにします。 */
      function arrangeEndResponse() {
        終了要求.mockImplementation(async record => record.end(Temporal.Instant.from('2026-08-01T11:00:00Z')))
      }

      it('選んだプロジェクト名が記録操作欄の見出しに表示されます', async () => {
        fireEvent.click(await screen.findByRole('tab', { name: /調査/ }))

        記録操作欄().getByRole('heading', { name: '調査' }).should.toBeInTheDocument()
      })
    })

    /**
     * 開発・調査の各プロジェクトが指定の開始時刻から記録中の画面を用意します。
     * @param startedAt 開発と調査の各記録に設定する開始時刻。
     * @param overrides 記録サービスの既定動作から差し替える操作。
     */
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

  /**
   * 開始・終了ボタンを含む領域内で経過時間や見出しを検索できるようにします。
   * @returns 記録操作欄の内側だけを対象とする検索関数の組。
   * @throws Error 開始・終了ボタンに対応するsection要素が見つからない場合。
   */
  function 記録操作欄() {
    const 操作欄 = screen.getByRole('button', { name: /記録を開始|記録を終了/ }).closest('section')
    if (!操作欄) throw new Error('記録操作欄が見つかりません')
    return within(操作欄)
  }

  /**
   * 指定のプロジェクト一覧と作業記録を取得できるログイン済み画面を用意します。
   * @param projects ログイン後の一覧取得で返すプロジェクト。
   * @param records 記録一覧の取得時に返す保存済みの作業記録。
   * @param overrides 記録サービスで既定動作から差し替える操作。
   */
  function arrangeRecordingScreen(
    projects: readonly Project[],
    records: readonly TimeRecord[],
    overrides: Parameters<typeof createTimeRecordGatewayStub>[0] = {},
  ) {
    renderRecordingScreen(async () => [...projects], { getTimeRecords: async () => [...records], ...overrides })
  }

  /**
   * 指定した通信の代役を使ってログイン直後の画面を描画します。
   * @param getProjects プロジェクト一覧の取得要求に応答する操作。
   * @param timeRecords 記録サービスの既定動作から差し替える操作。
   */
  function renderRecordingScreen(
    getProjects: ReturnType<typeof createProjectGatewayStubWith>['getProjects'],
    timeRecords: Parameters<typeof createTimeRecordGatewayStub>[0],
  ) {
    render(<AuthenticatedTimeRecordsView
      projectGateway={createProjectGatewayStubWith({ getProjects })}
      timeRecords={createTimeRecordGatewayStub(timeRecords)}
      onSignOut={vi.fn()}
      onAuthenticationRequired={vi.fn()}
    />)
  }
})
