import { act, render, screen } from '@testing-library/react'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { should } from '../../should.mjs'
import App from '../../../src/frontends/react/src/App'
import { createProjectGatewayStub } from './test/createProjectGatewayStub'
import GoogleSignInButton, { type RenderGoogleButton } from '../../../src/frontends/react/src/components/authentication/GoogleSignInButton'
import HealthStatusView from '../../../src/frontends/react/src/components/health/HealthStatusView'
import AuthenticatedTimeRecordsView from '../../../src/frontends/react/src/components/timeRecords/AuthenticatedTimeRecordsView'
import type { HealthGateway } from '../../../src/frontends/react/src/presentation/health/healthGateway'
import type { TimeRecordGateway } from '../../../src/frontends/react/src/presentation/timeRecords/timeRecordGateway'
import { createTimeRecordGatewayStub } from './test/createTimeRecordGatewayStub'

vi.mock('../../../src/frontends/react/src/components/authentication/GoogleSignInButton', () => ({
  default: vi.fn(() => <div data-testid="login-controls" />),
}))
vi.mock('../../../src/frontends/react/src/components/health/HealthStatusView', () => ({
  default: vi.fn(() => <p data-testid="health-status" />),
}))
vi.mock('../../../src/frontends/react/src/components/timeRecords/AuthenticatedTimeRecordsView', () => ({
  default: vi.fn(() => <div data-testid="authenticated-view" />),
}))

describe('App', () => {
  let createTimeRecords: Mock<(token: string) => TimeRecordGateway>
  const health: HealthGateway = { checkHealth: vi.fn() }
  const renderGoogleButton = vi.fn<RenderGoogleButton>()

  beforeEach(() => {
    vi.clearAllMocks()
    createTimeRecords = vi.fn(() => createTimeRecordGatewayStub())
    render(<App health={health} renderGoogleButton={renderGoogleButton} createTimeRecords={createTimeRecords} createProjects={createProjectGatewayStub} />)
  })

  it('ログイン前はGoogleのログイン欄を配置して描画処理を渡します', () => {
    screen.getByTestId('login-controls').should.toBeInTheDocument()
    vi.mocked(GoogleSignInButton).mock.calls.map(([props]) => props.renderGoogleButton)
      .should.deep.equal([renderGoogleButton])
    should.not.exist(screen.queryByTestId('authenticated-view'))
  })

  it('認証結果で記録サービスを作りそのサービスを記録画面に渡します', () => {
    const 記録サービス = createTimeRecordGatewayStub()
    createTimeRecords.mockReturnValueOnce(記録サービス)

    ログインする()

    createTimeRecords.should.have.been.calledOnceWith('google-id-token')
    vi.mocked(AuthenticatedTimeRecordsView).mock.calls
      .map(([props]) => props.timeRecords).should.deep.equal([記録サービス])
    should.not.exist(screen.queryByTestId('login-controls'))
  })

  it('認証済みの画面をログイン欄があった位置に配置します', () => {
    const loginPosition = 認証欄の位置(screen.getByTestId('login-controls'))
    loginPosition.should.be.at.least(0)

    ログインする()

    認証欄の位置(screen.getByTestId('authenticated-view')).should.equal(loginPosition)
  })

  it('記録画面からログアウトするとその画面を外してログイン欄を表示します', () => {
    ログインする()

    ログアウトする()

    screen.getByTestId('login-controls').should.toBeInTheDocument()
    should.not.exist(screen.queryByTestId('authenticated-view'))
  })

  it('再ログイン時の認証結果で新しい記録サービスを作り記録画面に渡します', () => {
    const 最初のサービス = createTimeRecordGatewayStub()
    const 次のサービス = createTimeRecordGatewayStub()
    createTimeRecords.mockReturnValueOnce(最初のサービス).mockReturnValueOnce(次のサービス)
    ログインする()
    ログアウトする()

    ログインする('next-id-token')

    createTimeRecords.mock.calls.should.deep.equal([['google-id-token'], ['next-id-token']])
    vi.mocked(AuthenticatedTimeRecordsView).mock.calls
      .map(([props]) => props.timeRecords).should.deep.equal([最初のサービス, 次のサービス])
  })

  it('画面にアプリ名と用途を表示します', () => {
    screen.getByRole('heading', { name: 'Kizamu' }).should.toBeInTheDocument()
    screen.getByText('作業時間を記録します。').should.toBeInTheDocument()
  })

  it('フッターに接続状態を配置し接続確認のサービスを渡します', () => {
    should.exist(screen.getByTestId('health-status').closest('footer'))
    vi.mocked(HealthStatusView).mock.calls.map(([props]) => props.health).should.deep.equal([health])
  })

  it('デモ用のカウンターを表示しません', () => {
    should.not.exist(screen.queryByText(/count is/i))
  })
})

function ログインする(token = 'google-id-token') {
  const props = vi.mocked(GoogleSignInButton).mock.lastCall?.[0]
  if (!props) throw new Error('ログイン欄が表示されていません')
  act(() => props.onCredential(token))
}

function ログアウトする() {
  const props = vi.mocked(AuthenticatedTimeRecordsView).mock.lastCall?.[0]
  if (!props) throw new Error('ログイン後の画面が表示されていません')
  act(() => props.onSignOut())
}

function 認証欄の位置(component: HTMLElement) {
  return Array.from(screen.getByRole('main').children).findIndex(child => child.contains(component))
}
