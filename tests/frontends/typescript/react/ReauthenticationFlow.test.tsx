import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { should } from '../../../should.mjs'
import App from '../../../../src/frontends/typescript/react/src/App'
import { createProjectGatewayStub } from './test/createProjectGatewayStub'
import { createGoogleSignInButtonMock } from './test/createGoogleSignInButtonMock'
import { AuthenticationRequiredError } from '../../../../src/frontends/typescript/react/src/presentation/authentication/authenticationRequiredError'
import type { TimeRecordGateway } from '../../../../src/frontends/typescript/react/src/presentation/timeRecords/timeRecordGateway'
import { createTimeRecordGatewayMock } from './test/createTimeRecordGatewayMock'

/** 最初のセッションで進行中として返す記録。 */
const 記録 = TimeRecord.start('previous-record', Temporal.Instant.from('2026-08-01T09:00:00Z'))
/** 認証失敗時にログイン入口とともに表示される案内の期待値。 */
const 案内 = '認証を確認できませんでした。もう一度Googleでログインしてください。'

describe('再ログインへの画面切替', () => {
  /** 最初のログイン用。ケースに応じて一覧取得・開始・終了を失敗させます。 */
  let service: ReturnType<typeof createTimeRecordGatewayMock>
  /** 再ログイン後に空の一覧を返す独立した記録サービス。 */
  let 次のサービス: ReturnType<typeof createTimeRecordGatewayMock>
  /** 最初のログインと次のログインで別のサービスを返す生成処理。 */
  let createTimeRecords: Mock<(/** 認証結果として Google から受け取る ID トークン。 */ token: string) => TimeRecordGateway>
  /** テスト用ログインボタンを配置し、認証先を記録するモック。 */
  let google: ReturnType<typeof createGoogleSignInButtonMock>

  beforeEach(() => {
    service = arrangeRecordingGateway()
    次のサービス = arrangeRecordingGateway()
    createTimeRecords = vi.fn().mockReturnValueOnce(service).mockReturnValueOnce(次のサービス)
    google = createGoogleSignInButtonMock('google-id-token')
    arrangeApp()
  })

  it.each([
    {
      name: '初回一覧取得',
      prepare: () => arrangeFailedList(new AuthenticationRequiredError()),
      operate: async (): Promise<void> => undefined,
    },
    {
      name: '記録の開始',
      prepare: () => service.startTimeRecord.mockRejectedValueOnce(new AuthenticationRequiredError()),
      operate: (): Promise<void> => 記録を操作する('記録を開始'),
    },
  ])('$nameで認証を確認できないと案内とGoogleログイン入口を表示して記録画面を閉じます', async ({ prepare, operate }) => {
    prepare()
    ログインする()

    await operate()

    ;(await screen.findByRole('alert')).should.toHaveTextContent(案内)
    screen.getByRole('button', { name: 'Googleでログイン' }).should.toBeInTheDocument()
    should.not.exist(screen.queryByRole('button', { name: 'ログアウト' }))
    should.not.exist(screen.queryByRole('tablist', { name: 'プロジェクト' }))
    should.not.exist(screen.queryByRole('button', { name: /記録を(開始|終了)/ }))
  })

  it('再ログインすると案内を消して新しい認証結果で空の記録画面を開きます', async () => {
    await arrangeReauthenticationRequiredAfterEnd(記録)

    google.notifyCredential('next-id-token')

    await waitFor(() => screen.getByRole('button', { name: '記録を開始' }).should.toBeEnabled())
    should.not.exist(screen.queryByText(案内))
    createTimeRecords.mock.calls.should.deep.equal([['google-id-token'], ['next-id-token']])
    次のサービス.getTimeRecords.should.have.callCount(1)
    screen.getByRole('list', { name: '作業記録一覧' }).children.should.have.length(0)
    should.not.exist(screen.queryByRole('button', { name: '記録を終了' }))
  })

  it('通常の通信失敗では未確認の案内とログアウト操作を維持します', async () => {
    arrangeFailedList(new Error('通信失敗'))

    ログインする()

    ;(await screen.findByRole('alert')).should.toHaveTextContent('通信に失敗し、最新状態を確認できません。ページを再読み込みしてください。')
    screen.getByRole('button', { name: 'ログアウト' }).should.toBeInTheDocument()
    should.not.exist(screen.queryByRole('button', { name: 'Googleでログイン' }))
    should.not.exist(screen.queryByText(案内))
  })

  it('前の画面の一覧が後から認証エラーになっても再ログインした記録画面を閉じません', async () => {
    /** 再ログイン後に認証失敗を返せるよう保留した旧セッションの一覧取得。 */
    const 前の一覧応答 = arrangePendingList()
    ログインする()
    fireEvent.click(screen.getByRole('button', { name: 'ログアウト' }))
    ログインする()
    await waitFor(() => screen.getByRole('button', { name: '記録を開始' }).should.toBeEnabled())

    await act(async () => 前の一覧応答.reject(new AuthenticationRequiredError()))

    screen.getByRole('button', { name: '記録を開始' }).should.toBeEnabled()
    should.not.exist(screen.queryByText(案内))
    should.not.exist(screen.queryByRole('button', { name: 'Googleでログイン' }))
  })

  /** 現在のセッションで一覧取得に指定した失敗を返します。 */
  function arrangeFailedList(error: Error) {
    service.getTimeRecords.mockRejectedValueOnce(error)
  }

  /** 旧セッションの一覧応答を保留し、テストから到着時点を制御できるようにします。 */
  function arrangePendingList() {
    /** 旧セッションで保留した一覧応答。 */
    const response = Promise.withResolvers<readonly TimeRecord[]>()
    service.getTimeRecords.mockReturnValueOnce(response.promise)
    return response
  }

  /** 記録の終了で認証が切れ、再ログインの案内が表示された状態にします。 */
  async function arrangeReauthenticationRequiredAfterEnd(record: TimeRecord) {
    service.getTimeRecords.mockResolvedValueOnce([record])
    service.endTimeRecord.mockRejectedValueOnce(new AuthenticationRequiredError())
    ログインする()
    await 記録を操作する('記録を終了')
    await screen.findByText(案内)
  }

  /**
   * 指定した開始または終了ボタンが有効になった後にクリックします。
   * @param name クリックする記録操作ボタンのアクセシブルな名前。
   */
  async function 記録を操作する(name: string) {
    /** 記録状態が操作可能になるまで監視するボタン。 */
    const button = await screen.findByRole('button', { name })
    await waitFor(() => button.should.toBeEnabled())
    fireEvent.click(button)
  }

  /** 既定の開始・終了応答を持つ独立した記録サービスを用意します。 */
  function arrangeRecordingGateway() {
    return createTimeRecordGatewayMock(記録, 記録.end(記録.startedAt.add({
      /** テストで基準時刻をずらす時間数。 */
      hours: 1
    })))
  }

  /** ケース固有の記録サービスでログイン前のアプリを描画します。 */
  function arrangeApp() {
    render(<App health={{ checkHealth: async () => true }} createTimeRecords={createTimeRecords} createProjects={createProjectGatewayStub} renderGoogleButton={google.renderGoogleButton} />)
  }

  /** 画面に表示されたログイン入口を押して認証結果を通知させます。 */
  function ログインする() {
    fireEvent.click(screen.getByRole('button', { name: 'Googleでログイン' }))
  }
})
