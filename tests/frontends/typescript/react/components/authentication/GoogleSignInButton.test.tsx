import { render, screen } from '@testing-library/react'
import { it, vi } from 'vitest'
import GoogleSignInButton, { type RenderGoogleButton } from '../../../../../../src/frontends/typescript/react/src/components/authentication/GoogleSignInButton'

it('StrictModeでGoogleログインボタンを取り付け直すと、取り外したボタンの認証結果は通知しません', () => {
  /** 取り付け直しの前後で受け取った認証結果の通知先。 */
  const { callbacks, onCredential } = arrangeButtonWithTrackedCallbacks(true)
  callbacks[0]('old-token')
  onCredential.should.have.callCount(0)
  callbacks[1]('current-token')

  onCredential.should.have.been.calledOnceWith('current-token')
})

it('同じプロパティで再描画してもGoogleログインボタンを描画し直しません', () => {
  /** 同じボタンの Props で描画をやり直す操作と、その Props。 */
  const { rerender, props } = arrangeGoogleSignInButton()

  rerender(<GoogleSignInButton {...props} />)

  props.renderGoogleButton.should.have.callCount(1)
})

it('Googleログインボタンを取り外すと描画先の子要素を削除します', () => {
  /** 描画した子要素と、ボタンを取り外す操作。 */
  const { container, unmount } = arrangeButtonWithRenderedElement()

  unmount()

  container.children.should.have.length(0)
})

it('Googleログインボタンの描画に失敗すると失敗とページ再読み込みを案内します', () => {
  arrangeFailedGoogleSignInButton()

  screen.getByRole('alert').should.toHaveTextContent('Googleのログインが利用できません。ページを再読み込みしてください。')
})

/**
 * 描画ごとの認証通知先とその順序を照合できるログインボタンを用意します。
 * @param reactStrictMode 再取り付けを含むStrictModeで描画する場合はtrue。
 * @returns SDKに渡った通知先の履歴と、画面で認証結果を観測するモック。
 */
function arrangeButtonWithTrackedCallbacks(reactStrictMode: boolean) {
  /** 描画ごとに受け取った認証結果の通知先。 */
  const callbacks: Array<(token: string) => void> = []
  /** 取り付け直しの前後でも同じ通知先に結果が渡るかを観測します。 */
  const { props: { onCredential } } = arrangeGoogleSignInButton((_, notify) => { callbacks.push(notify) }, reactStrictMode)
  return { callbacks, onCredential }
}

/**
 * 描画先に子要素を追加したログインボタンと取り外し操作を用意します。
 * @returns SDKが子要素を追加した描画先と、ボタンを取り外す操作。
 */
function arrangeButtonWithRenderedElement() {
  /** Google SDKによる子要素の追加を再現する描画処理。 */
  const renderGoogleButton = vi.fn<RenderGoogleButton>(/** @param container Googleのボタンを取り付ける要素。 */ container => {
    container.append(document.createElement('button'))
  })
  /** 描画済みのボタンを取り外す操作。 */
  const { unmount } = arrangeGoogleSignInButton(renderGoogleButton)
  return { container: renderGoogleButton.mock.calls[0][0], unmount }
}

/** SDKの描画処理で例外が起きる状態でログインボタンを表示します。 */
function arrangeFailedGoogleSignInButton() {
  arrangeGoogleSignInButton(() => { throw new Error('Google SDK unavailable') })
}

/**
 * 指定の描画処理を利用し、認証結果の通知を観測できるログインボタンを用意します。
 * @param renderGoogleButton ボタンの描画と認証通知先の登録に使う代役。
 * @param reactStrictMode 再取り付けを含むStrictModeで描画する場合はtrue。
 * @returns 描画済みコンポーネントの操作と、描画に使ったProps。
 */
function arrangeGoogleSignInButton(renderGoogleButton: RenderGoogleButton = vi.fn<RenderGoogleButton>(), reactStrictMode = false) {
  /** 同じ画面の描画・再描画で共有するProps。 */
  const props = {
    /** Googleのボタンを描画するテスト用処理。 */
    renderGoogleButton,
    /** 認証結果を観測するテスト用通知先。 */
    onCredential: vi.fn<(/** 認証結果として Google から受け取る ID トークン。 */ token: string) => void>()
  }
  return { ...render(<GoogleSignInButton {...props} />, { reactStrictMode }), props }
}
