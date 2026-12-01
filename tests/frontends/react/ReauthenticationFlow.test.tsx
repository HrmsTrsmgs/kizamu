import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { should } from '../../should.mjs'
import App from '../../../src/frontends/react/src/App'
import { createProjectGatewayStub } from './test/createProjectGatewayStub'
import type { RenderGoogleButton } from '../../../src/frontends/react/src/components/authentication/GoogleSignInButton'
import { AuthenticationRequiredError } from '../../../src/frontends/react/src/presentation/authentication/authenticationRequiredError'
import type { TimeRecordGateway } from '../../../src/frontends/react/src/presentation/timeRecords/timeRecordGateway'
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
  let renderGoogleButton: Mock<RenderGoogleButton>

  beforeEach(() => {
    service = createTimeRecordGatewayMock(記録, 記録.end(記録.startedAt.add({
      /** テストで基準時刻をずらす時間数。 */
      hours: 1
    })))
    次のサービス = createTimeRecordGatewayMock(記録, 記録.end(記録.startedAt.add({
      /** テストで基準時刻をずらす時間数。 */
      hours: 1
    })))
    createTimeRecords = vi.fn().mockReturnValueOnce(service).mockReturnValueOnce(次のサービス)
    renderGoogleButton = vi.fn((
      /** Google のログインボタンを取り付ける DOM 要素。 */
      container,
      /** Google が ID トークンを返したときの通知先。 */
      onCredential
    ) => {
      /** クリックするとテスト用トークンを通知するボタン。 */
      const button = document.createElement('button')
      button.textContent = 'Googleでログイン'
      button.onclick = () => onCredential('google-id-token')
      container.append(button)
    })
  })

  it.each([
    {
      name: '初回一覧取得',
      prepare: () => service.getTimeRecords.mockRejectedValueOnce(new AuthenticationRequiredError()),
      operate: async () => undefined,
    },
    {
      name: '記録の開始',
      prepare: () => service.startTimeRecord.mockRejectedValueOnce(new AuthenticationRequiredError()),
      operate: () => 記録を操作する('記録を開始'),
    },
    {
      /** テスト結果に表示する条件または操作の名前。 */
      name: '記録の終了',
      /** 記録操作を始める前に、このケースに必要な状態を用意する。 */
      prepare: () => {
        service.getTimeRecords.mockResolvedValueOnce([記録])
        service.endTimeRecord.mockRejectedValueOnce(new AuthenticationRequiredError())
      },
      /** 認証の有効期限切れを検証する記録操作。 */
      operate: () => 記録を操作する('記録を終了'),
    },
  ])('$nameで認証を確認できないと案内とGoogleログイン入口を表示して記録画面を閉じます', async ({ prepare, operate }) => {
    prepare()
    表示する()
    ログインする()

    await operate()

    ;(await screen.findByRole('alert')).should.toHaveTextContent(案内)
    screen.getByRole('button', { name: 'Googleでログイン' }).should.toBeInTheDocument()
    should.not.exist(screen.queryByRole('button', { name: 'ログアウト' }))
    should.not.exist(screen.queryByRole('tablist', { name: 'プロジェクト' }))
    should.not.exist(screen.queryByRole('button', { name: /記録を(開始|終了)/ }))
  })

  it('再ログインすると案内を消して新しい認証結果で空の記録画面を開きます', async () => {
    service.getTimeRecords.mockResolvedValueOnce([記録])
    service.endTimeRecord.mockRejectedValueOnce(new AuthenticationRequiredError())
    表示する()
    ログインする()
    await 記録を操作する('記録を終了')
    await screen.findByText(案内)

    /** 再ログイン入口のコールバックに別のトークンを通知するための記録。 */
    const 次のログイン = renderGoogleButton.mock.lastCall
    if (!次のログイン) throw new Error('再ログイン入口がありません')
    act(() => 次のログイン[1]('next-id-token'))

    await waitFor(() => screen.getByRole('button', { name: '記録を開始' }).should.toBeEnabled())
    should.not.exist(screen.queryByText(案内))
    createTimeRecords.mock.calls.should.deep.equal([['google-id-token'], ['next-id-token']])
    次のサービス.getTimeRecords.should.have.callCount(1)
    screen.getByRole('list', { name: '作業記録一覧' }).children.should.have.length(0)
    should.not.exist(screen.queryByRole('button', { name: '記録を終了' }))
  })

  it('通常の通信失敗では未確認の案内とログアウト操作を維持します', async () => {
    service.getTimeRecords.mockRejectedValueOnce(new Error('通信失敗'))
    表示する()

    ログインする()

    ;(await screen.findByRole('alert')).should.toHaveTextContent('通信に失敗し、最新状態を確認できません。ページを再読み込みしてください。')
    screen.getByRole('button', { name: 'ログアウト' }).should.toBeInTheDocument()
    should.not.exist(screen.queryByRole('button', { name: 'Googleでログイン' }))
    should.not.exist(screen.queryByText(案内))
  })

  it('前の画面の一覧が後から認証エラーになっても再ログインした記録画面を閉じません', async () => {
    /** 再ログイン後に認証失敗を返せるよう保留した旧セッションの一覧取得。 */
    const 前の一覧応答 = Promise.withResolvers<readonly TimeRecord[]>()
    service.getTimeRecords.mockReturnValueOnce(前の一覧応答.promise)
    表示する()
    ログインする()
    fireEvent.click(screen.getByRole('button', { name: 'ログアウト' }))
    ログインする()
    await waitFor(() => screen.getByRole('button', { name: '記録を開始' }).should.toBeEnabled())

    await act(async () => 前の一覧応答.reject(new AuthenticationRequiredError()))

    screen.getByRole('button', { name: '記録を開始' }).should.toBeEnabled()
    should.not.exist(screen.queryByText(案内))
    should.not.exist(screen.queryByRole('button', { name: 'Googleでログイン' }))
  })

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

  /** ケース固有の記録サービスでログイン前のアプリを描画します。 */
  function 表示する() {
    render(<App health={{ checkHealth: async () => true }} createTimeRecords={createTimeRecords} createProjects={createProjectGatewayStub} renderGoogleButton={renderGoogleButton} />)
  }

  /** 画面に表示されたログイン入口を押して認証結果を通知させます。 */
  function ログインする() {
    fireEvent.click(screen.getByRole('button', { name: 'Googleでログイン' }))
  }
})
