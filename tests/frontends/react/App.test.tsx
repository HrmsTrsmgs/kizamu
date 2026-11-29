import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { should } from '../../should.mjs'
import App from '../../../src/frontends/react/src/App'
import type { RenderGoogleButton } from '../../../src/frontends/react/src/components/authentication/GoogleSignInButton'
import type { HealthGateway } from '../../../src/frontends/react/src/presentation/health/healthGateway'
import type { TimeRecordGateway } from '../../../src/frontends/react/src/presentation/timeRecords/timeRecordGateway'
import { createTimeRecordGatewayStub } from './test/createTimeRecordGatewayStub'
import { deferred } from './test/deferred'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'

const renderGoogleButton: RenderGoogleButton = (container, onCredential) => {
  const button = document.createElement('button')
  button.textContent = 'Googleでログイン'
  button.onclick = () => onCredential('google-id-token')
  container.replaceChildren(button)
}

const 記録 = TimeRecord.start('record', Temporal.Instant.from('2026-08-01T09:00:00Z'))

describe('App', () => {
  let createTimeRecords: Mock<(token: string) => TimeRecordGateway>

  beforeEach(() => {
    const health: HealthGateway = { checkHealth: async () => true }
    createTimeRecords = vi.fn(() => createTimeRecordGatewayStub())
    render(<App health={health} renderGoogleButton={renderGoogleButton} createTimeRecords={createTimeRecords} />)
  })

  it('ログイン前はGoogleのログインボタンを表示し記録画面を表示しません', () => {
    screen.getByRole('button', { name: 'Googleでログイン' }).should.toBeInTheDocument()
    should.not.exist(screen.queryByRole('button', { name: '記録を開始' }))
    should.not.exist(screen.queryByRole('list', { name: '作業記録一覧' }))
  })

  it('Googleログインに成功すると記録画面を表示します', async () => {
    ログインする()

    await 記録操作が可能になるまで待つ('記録を開始')
    should.not.exist(screen.queryByRole('button', { name: 'Googleでログイン' }))
  })

  it('Googleログインで取得したIDトークンを記録サービスの生成処理に渡します', () => {
    ログインする()

    createTimeRecords.should.have.been.calledOnceWith('google-id-token')
  })

  it('Googleログインに成功するとログインボタンがあった場所にログアウトボタンを表示します', () => {
    const login = screen.getByRole('button', { name: 'Googleでログイン' })
    const loginPosition = 認証ボタンの位置(login)
    loginPosition.should.be.at.least(0)

    ログインする()

    認証ボタンの位置(screen.getByRole('button', { name: 'ログアウト' })).should.equal(loginPosition)
  })

  it('ログアウトすると記録画面を閉じてGoogleのログインボタンを表示します', async () => {
    ログインする()
    await 記録操作が可能になるまで待つ('記録を開始')

    ログアウトする()

    screen.getByRole('button', { name: 'Googleでログイン' }).should.toBeInTheDocument()
    should.not.exist(screen.queryByRole('list', { name: '作業記録一覧' }))
  })

  it('ログアウトして再ログインするとプロジェクト追加の下書きが空になります', async () => {
    ログインする()
    await 記録操作が可能になるまで待つ('記録を開始')
    追加ダイアログを開く('プロジェクトA')

    ログアウトする()
    ログインする()
    fireEvent.click(await screen.findByRole('button', { name: '追加' }))

    screen.getByRole('textbox', { name: 'プロジェクト名' }).should.toHaveValue('')
  })

  it('ログアウトして再ログインすると前のセッションのプロジェクトタブが残らず未指定だけになります', async () => {
    ログインする()
    await 記録操作が可能になるまで待つ('記録を開始')
    プロジェクトを登録する('プロジェクトA')
    fireEvent.click(screen.getByRole('tab', { name: 'プロジェクトA' }))

    ログアウトする()
    ログインする()

    screen.getAllByRole('tab').map(it => it.textContent).should.deep.equal(['未指定'])
  })

  it('再ログイン後の一覧が空なら前の記録行が消えて操作欄が待機中になり開始できます', async () => {
    createTimeRecords.mockReturnValueOnce(createTimeRecordGatewayStub({ getTimeRecords: async () => [記録] }))
    ログインする()
    await 記録操作が可能になるまで待つ('記録を終了')
    within(screen.getByRole('list', { name: '作業記録一覧' })).getAllByRole('listitem').should.have.length(1)

    ログアウトする()
    ログインする()
    await 記録操作が可能になるまで待つ('記録を開始')

    within(screen.getByRole('list', { name: '作業記録一覧' })).queryAllByRole('listitem').should.have.length(0)
    screen.getByText('待機中', { selector: '.status-badge' }).should.toBeInTheDocument()
  })

  it('ログアウト前の初回一覧が再ログイン後に届いても新しい一覧を変更しません', async () => {
    const ログアウト前の応答 = deferred<(typeof 記録)[]>()
    const getTimeRecords = vi.fn(() => ログアウト前の応答.promise)
    createTimeRecords.mockReturnValueOnce(createTimeRecordGatewayStub({ getTimeRecords }))
    ログインする()
    getTimeRecords.should.have.callCount(1)

    ログアウトする()
    ログインする()
    await 記録操作が可能になるまで待つ('記録を開始')
    await act(async () => ログアウト前の応答.resolve([記録]))

    within(screen.getByRole('list', { name: '作業記録一覧' })).queryAllByRole('listitem').should.have.length(0)
    screen.getByRole('button', { name: '記録を開始' }).should.toBeEnabled()
  })

  it('ログアウト前の開始応答が再ログイン後に届いても新しい一覧を変更しません', async () => {
    const ログアウト前の応答 = deferred<typeof 記録>()
    const startTimeRecord = vi.fn(() => ログアウト前の応答.promise)
    createTimeRecords.mockReturnValueOnce(createTimeRecordGatewayStub({ startTimeRecord }))
    ログインする()
    await 記録操作が可能になるまで待つ('記録を開始')
    fireEvent.click(screen.getByRole('button', { name: '記録を開始' }))
    startTimeRecord.should.have.callCount(1)

    ログアウトする()
    ログインする()
    await 記録操作が可能になるまで待つ('記録を開始')
    await act(async () => ログアウト前の応答.resolve(記録))

    within(screen.getByRole('list', { name: '作業記録一覧' })).queryAllByRole('listitem').should.have.length(0)
    screen.getByRole('button', { name: '記録を開始' }).should.toBeEnabled()
  })

  it('名前付きプロジェクトでは未指定の記録を表示せず未指定に戻ると再取得せず同じ記録を表示します', async () => {
    const getTimeRecords = vi.fn(async () => [記録])
    createTimeRecords.mockReturnValueOnce(createTimeRecordGatewayStub({ getTimeRecords }))
    ログインする()
    await 記録操作が可能になるまで待つ('記録を終了')
    プロジェクトを登録する('プロジェクトA')

    fireEvent.click(screen.getByRole('tab', { name: 'プロジェクトA' }))

    screen.getByRole('tab', { name: 'プロジェクトA' }).should.toHaveAttribute('aria-selected', 'true')
    should.not.exist(screen.queryByRole('button', { name: '記録を開始' }))
    should.not.exist(screen.queryByRole('button', { name: '記録を終了' }))
    should.not.exist(screen.queryByRole('list', { name: '作業記録一覧' }))

    fireEvent.click(screen.getByRole('tab', { name: '未指定' }))

    screen.getByRole('tab', { name: '未指定' }).should.toHaveAttribute('aria-selected', 'true')
    screen.getByRole('button', { name: '記録を終了' }).should.toBeEnabled()
    within(screen.getByRole('list', { name: '作業記録一覧' })).getAllByRole('listitem').should.have.length(1)
    getTimeRecords.should.have.callCount(1)
  })

  describe('ログイン済みの画面', () => {
    beforeEach(async () => {
      ログインする()
      await 記録操作が可能になるまで待つ('記録を開始')
    })

    it('追加ボタンを押すとプロジェクト追加ダイアログを表示します', () => {
      fireEvent.click(screen.getByRole('button', { name: '追加' }))

      screen.getByRole('dialog', { name: 'プロジェクトを追加' }).should.toBeInTheDocument()
    })

    it('キャンセルボタンを押すとプロジェクト追加ダイアログを閉じます', () => {
      追加ダイアログを開く('プロジェクトA')

      fireEvent.click(screen.getByRole('button', { name: 'キャンセル' }))

      should.not.exist(screen.queryByRole('dialog', { name: 'プロジェクトを追加' }))
    })

    it('登録直前に入力したプロジェクト名がタブに表示されます', () => {
      追加ダイアログを開く('入力途中')
      const projectName = screen.getByRole('textbox', { name: 'プロジェクト名' })
      fireEvent.change(projectName, { target: { value: 'プロジェクトA' } })

      fireEvent.click(screen.getByRole('button', { name: '登録' }))

      screen.getByRole('tab', { name: 'プロジェクトA' }).should.toBeInTheDocument()
      should.not.exist(screen.queryByRole('dialog', { name: 'プロジェクトを追加' }))
    })
  })

  it('画面にアプリ名と用途を表示します', () => {
    screen.getByRole('heading', { name: 'Kizamu' }).should.toBeInTheDocument()
    screen.getByText('作業時間を記録します。').should.toBeInTheDocument()
  })

  it('デモ用のカウンターを表示しません', () => {
    should.not.exist(screen.queryByText(/count is/i))
  })
})

function ログインする() {
  fireEvent.click(screen.getByRole('button', { name: 'Googleでログイン' }))
}

function ログアウトする() {
  fireEvent.click(screen.getByRole('button', { name: 'ログアウト' }))
}

async function 記録操作が可能になるまで待つ(name: string) {
  await waitFor(() => screen.getByRole('button', { name }).should.toBeEnabled())
}

function 認証ボタンの位置(button: HTMLElement) {
  return Array.from(screen.getByRole('main').children).findIndex(child => child.contains(button))
}

function 追加ダイアログを開く(name: string) {
  fireEvent.click(screen.getByRole('button', { name: '追加' }))
  fireEvent.change(screen.getByRole('textbox', { name: 'プロジェクト名' }), { target: { value: name } })
}

function プロジェクトを登録する(name: string) {
  追加ダイアログを開く(name)
  fireEvent.click(screen.getByRole('button', { name: '登録' }))
}
