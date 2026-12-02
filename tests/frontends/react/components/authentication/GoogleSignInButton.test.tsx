import { render, screen } from '@testing-library/react'
import { it, vi } from 'vitest'
import GoogleSignInButton, { type RenderGoogleButton } from '../../../../../src/frontends/react/src/components/authentication/GoogleSignInButton'

it('StrictModeでGoogleログインボタンを取り付け直すと、取り外したボタンの認証結果は通知しません', () => {
  /** StrictMode による取り付け直しの前後で登録された通知先を順に保持します。 */
  const callbacks: Array<(/** 認証結果として Google から受け取る ID トークン。 */ token: string) => void> = []
  /**
   * 各描画時の認証コールバックを保管するテスト用描画処理。
   * @param _ 描画先の要素。この代役では通知先だけを記録する。
   * @param notify 受け取った ID トークンをコンポーネントに知らせるコールバック。
   */
  const renderGoogleButton: RenderGoogleButton = (_, notify) => { callbacks.push(notify) }
  /** 現在有効なボタンから届いたトークンを記録するモック。 */
  const onCredential = vi.fn<(/** 認証結果として Google から受け取る ID トークン。 */ token: string) => void>()

  render(<GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={onCredential} />, { reactStrictMode: true })
  callbacks[0]('old-token')
  onCredential.should.have.callCount(0)
  callbacks[1]('current-token')

  onCredential.should.have.been.calledOnceWith('current-token')
})

it('同じプロパティで再描画してもGoogleログインボタンを描画し直しません', () => {
  /** 同じ Props で描画が繰り返されたかを検出するモック。 */
  const renderGoogleButton = vi.fn<RenderGoogleButton>()
  /** 再描画の前後で同じ参照を渡す認証結果の通知先。 */
  const onCredential = vi.fn<(/** 認証結果として Google から受け取る ID トークン。 */ token: string) => void>()
  /** 同じボタンの Props で描画をやり直す操作。 */
  const { rerender } = render(<GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={onCredential} />)

  rerender(<GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={onCredential} />)

  renderGoogleButton.should.have.callCount(1)
})

it('Googleログインボタンを取り外すと描画先の子要素を削除します', () => {
  /** 描画先に実際の子要素を追加して取り外し時の後始末を検証するモック。 */
  const renderGoogleButton = vi.fn<RenderGoogleButton>(/** @param container Google のログインボタンを取り付ける DOM 要素。 */ container => {
    container.append(document.createElement('button'))
  })
  /** ボタンを取り外して後始末を実行させる操作。 */
  const { unmount } = render(<GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={() => {}} />)

  unmount()

  renderGoogleButton.mock.calls[0][0].children.should.have.length(0)
})

it('Googleログインボタンの描画に失敗すると失敗とページ再読み込みを案内します', () => {
  /** Google SDKを利用できず描画要求が失敗する状態を再現する代役。 */
  const renderGoogleButton: RenderGoogleButton = () => { throw new Error('Google SDK unavailable') }

  render(<GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={() => {}} />)

  screen.getByRole('alert').should.toHaveTextContent('Googleのログインが利用できません。ページを再読み込みしてください。')
})
