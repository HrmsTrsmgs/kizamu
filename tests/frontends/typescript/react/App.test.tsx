import { act, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, describe, it, vi, type Mock } from 'vitest'
import { should } from '../../../should.mjs'
import App from '../../../../src/frontends/typescript/react/src/App'
import { createProjectGatewayStub } from './test/createProjectGatewayStub'
import GoogleSignInButton, { type RenderGoogleButton } from '../../../../src/frontends/typescript/react/src/components/authentication/GoogleSignInButton'
import HealthStatusView from '../../../../src/frontends/typescript/react/src/components/health/HealthStatusView'
import AuthenticatedTimeRecordsView from '../../../../src/frontends/typescript/react/src/components/timeRecords/AuthenticatedTimeRecordsView'
import type { HealthGateway } from '../../../../src/frontends/typescript/react/src/presentation/health/healthGateway'
import type { TimeRecordGateway } from '../../../../src/frontends/typescript/react/src/presentation/timeRecords/timeRecordGateway'
import { createTimeRecordGatewayStub } from './test/createTimeRecordGatewayStub'

vi.mock('../../../../src/frontends/typescript/react/src/components/authentication/GoogleSignInButton', () => ({
  /** ログイン欄の表示とログインに使用する描画処理を観測する代役。 */
  default: vi.fn(() => <div data-testid="login-controls" />),
}))
vi.mock('../../../../src/frontends/typescript/react/src/components/health/HealthStatusView', () => ({
  /** 接続状態の表示と接続確認サービスの受け渡しを観測する代役。 */
  default: vi.fn(() => <p data-testid="health-status" />),
}))
vi.mock('../../../../src/frontends/typescript/react/src/components/timeRecords/AuthenticatedTimeRecordsView', () => ({
  /** 認証済み記録画面の表示と記録サービスの受け渡しを観測する代役。 */
  default: vi.fn(() => <div data-testid="authenticated-view" />),
}))

/** フッターに引き渡される正常性確認の接続先。 */
const health: HealthGateway = { checkHealth: vi.fn() }
/** ログイン欄へ渡す描画処理を識別するためのモック。 */
const renderGoogleButton = vi.fn<RenderGoogleButton>()

describe('App', () => {
  /** ログインごとに使う記録サービスの生成引数と回数を記録するモック。 */
  let createTimeRecords: Mock<(/** 認証結果として Google から受け取る ID トークン。 */ token: string) => TimeRecordGateway>

  beforeEach(() => {
    vi.clearAllMocks()
    createTimeRecords = vi.fn(() => createTimeRecordGatewayStub())
    アプリを表示する(createTimeRecords)
  })

  it('ログイン前は記録画面ではなくGoogleのログイン欄を表示します', () => {
    screen.getByTestId('login-controls').should.toBeInTheDocument()
    should.not.exist(screen.queryByTestId('authenticated-view'))
  })

  it('Googleのログイン欄へ渡された描画処理を引き渡します', () => {
    vi.mocked(GoogleSignInButton).mock.calls.map(([props]) => props.renderGoogleButton)
      .should.deep.equal([renderGoogleButton])
  })

  it('認証済みの画面をログイン欄があった位置に配置します', () => {
    /** ログイン前の欄が main の子要素のどこにあるかを示す基準。 */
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
    /** 最初のログインと再ログインで使う独立した接続先。 */
    const { 最初のサービス, 次のサービス } = arrangeSuccessiveServices()
    ログインする()
    should.not.exist(screen.queryByTestId('login-controls'))
    ログアウトする()

    ログインする('next-id-token')

    createTimeRecords.mock.calls.should.deep.equal([['google-id-token'], ['next-id-token']])
    vi.mocked(AuthenticatedTimeRecordsView).mock.calls
      .map(([props]) => props.timeRecords).should.deep.equal([最初のサービス, 次のサービス])
  })

  it('画面にアプリ名を見出しとして表示します', () => {
    screen.getByRole('heading', { name: 'Kizamu' }).should.toBeInTheDocument()
  })

  it('画面にアプリの用途を表示します', () => {
    screen.getByText('作業時間を記録します。').should.toBeInTheDocument()
  })

  it('フッターに接続状態を配置します', () => {
    should.exist(screen.getByTestId('health-status').closest('footer'))
  })

  it('接続状態の表示へ接続確認のサービスを渡します', () => {
    vi.mocked(HealthStatusView).mock.calls.map(([props]) => props.health).should.deep.equal([health])
  })

  it('デモ用のカウンターを表示しません', () => {
    should.not.exist(screen.queryByText(/count is/i))
  })

  /**
   * 二回のログインに対し異なる記録サービスを返すようにします。
   * @returns 初回と次回のログインに割り当てた、互いに独立した記録サービス。
   */
  function arrangeSuccessiveServices() {
    /** 初回のログインに対応するサービス。 */
    const 最初のサービス = createTimeRecordGatewayStub()
    /** 再ログインに対応するサービス。 */
    const 次のサービス = createTimeRecordGatewayStub()
    createTimeRecords.mockReturnValueOnce(最初のサービス).mockReturnValueOnce(次のサービス)
    return { 最初のサービス, 次のサービス }
  }
})

describe('Appの環境注記', () => {
  afterEach(() => vi.unstubAllEnvs())

  it('環境注記を設定すると画面の見出し下にテキストとして表示します', () => {
    /** HTMLタグとして処理されずに、そのまま表示されるべき注記。 */
    const 注記 = '<strong>検証環境</strong>'
    vi.stubEnv('VITE_ENVIRONMENT_NOTICE', 注記)

    アプリを表示する()

    /** 画面に表示された設定値そのものを持つ要素。 */
    const 注記欄 = screen.getByText(注記)
    注記欄.should.toBeVisible()
    should.exist(注記欄.closest('header h1 ~ *'))
  })

  it('環境注記を設定していない場合は注記欄を表示しません', () => {
    vi.stubEnv('VITE_ENVIRONMENT_NOTICE', undefined)

    /** 描画されたアプリの要素を検索するためのコンテナ。 */
    const { container } = アプリを表示する()

    Array.from(container.querySelectorAll('header h1 ~ p'))
      .filter(it => !it.textContent?.trim()).should.have.length(0)
  })

  it('環境注記が空文字の場合は注記欄を表示しません', () => {
    vi.stubEnv('VITE_ENVIRONMENT_NOTICE', '')

    /** 描画されたアプリの要素を検索するためのコンテナ。 */
    const { container } = アプリを表示する()

    Array.from(container.querySelectorAll('header h1 ~ p'))
      .filter(it => !it.textContent?.trim()).should.have.length(0)
  })

  it('環境注記が空白だけの場合は注記欄を表示しません', () => {
    vi.stubEnv('VITE_ENVIRONMENT_NOTICE', ' \t\r\n')

    /** 描画されたアプリの要素を検索するためのコンテナ。 */
    const { container } = アプリを表示する()

    Array.from(container.querySelectorAll('header h1 ~ p'))
      .filter(it => !it.textContent?.trim()).should.have.length(0)
  })
})

/**
 * 記録画面と認証欄のテスト用依存を使い、未ログインのアプリを描画します。
 * @param createTimeRecords ログイン時に使う記録サービスの生成処理。省略時は既定の代役を作ります。
 * @returns 初回描画したアプリを観測するためのテストライブラリの結果。
 */
function アプリを表示する(createTimeRecords: (/** 認証結果として Google から受け取る ID トークン。 */ token: string) => TimeRecordGateway = () => createTimeRecordGatewayStub()) {
  return render(<App health={health} renderGoogleButton={renderGoogleButton} createTimeRecords={createTimeRecords} createProjects={createProjectGatewayStub} />)
}

/**
 * 直近に表示されたログイン欄を通して、指定した認証結果を親へ通知します。
 * @param token 認証結果として Google から受け取る ID トークン。
 * @throws Error ログイン欄がまだ描画されていない場合。
 */
function ログインする(token = 'google-id-token') {
  /** 現在のログイン欄が親から受け取った通知先。 */
  const props = vi.mocked(GoogleSignInButton).mock.lastCall?.[0]
  if (!props) throw new Error('ログイン欄が表示されていません')
  act(() => props.onCredential(token))
}

/**
 * 最後に表示した記録画面からログアウト操作を通知します。
 * @throws Error ログイン後の画面がまだ描画されていない場合。
 */
function ログアウトする() {
  /** 記録画面に渡されたログアウトの通知先。 */
  const props = vi.mocked(AuthenticatedTimeRecordsView).mock.lastCall?.[0]
  if (!props) throw new Error('ログイン後の画面が表示されていません')
  act(() => props.onSignOut())
}

/**
 * 指定した表示が main のどの子要素に含まれるかを返します。
 * @param component 画面内での位置を調べる認証関連の要素。
 * @returns main直下の子要素の位置。指定した表示を含む要素がなければ-1。
 */
function 認証欄の位置(component: HTMLElement) {
  return Array.from(screen.getByRole('main').children).findIndex(
    /** @param child 認証欄を含むか調べる main の直下の要素。 */
    child => child.contains(component))
}
