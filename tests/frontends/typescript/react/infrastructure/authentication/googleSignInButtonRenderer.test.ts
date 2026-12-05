import { afterEach, beforeEach, describe, it, vi } from 'vitest'
import { renderGoogleButton } from 'kizamu-web-ui'
import { renderGoogleButton as tested } from '../../../../../../src/frontends/typescript/react/src/infrastructure/authentication/googleSignInButtonRenderer'

vi.mock('kizamu-web-ui', () => ({
  /** 共通ライブラリへのボタン描画依頼を観測する代役。 */
  renderGoogleButton: vi.fn()
}))

describe('ReactからのGoogleログインボタンの描画', () => {
  /** 共有描画処理へそのまま渡す空のボタン配置先。 */
  let container: HTMLDivElement
  /** テストで共有描画処理への引き渡しを照合する認証結果の通知先。 */
  const onCredential = vi.fn<(/** 認証結果として Google から受け取る ID トークン。 */ token: string) => void>()

  beforeEach(() => {
    vi.clearAllMocks()
    container = document.createElement('div')
  })

  afterEach(() => vi.unstubAllEnvs())

  it.each([
    {
      /** テスト結果に表示する条件または操作の名前。 */
      name: '設定されたクライアントIDを渡します',
      /** Google の認証に用いるテスト用クライアント ID。 */
      clientId: 'test-client',
      /** 共通のボタン描画処理に渡ると期待するクライアント ID。 */
      expectedClientId: 'test-client'
    },
    {
      /** テスト結果に表示する条件または操作の名前。 */
      name: 'クライアントIDが未設定なら空文字列を渡します',
      /** Google の認証に用いるテスト用クライアント ID。 */
      clientId: undefined,
      /** 共通のボタン描画処理に渡ると期待するクライアント ID。 */
      expectedClientId: ''
    },
  ])('$name', ({ clientId, expectedClientId }) => {
    vi.stubEnv('VITE_GOOGLE_CLIENT_ID', clientId)

    tested(container, onCredential)

    renderGoogleButton.should.have.been.calledOnceWith(container, expectedClientId, onCredential, {
      /** 再描画する前にコンテナーの既存要素を取り除くときに真。 */
      clearExisting: true
    })
  })
})
