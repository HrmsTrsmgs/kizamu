import { act } from '@testing-library/react'
import { vi } from 'vitest'
import type { RenderGoogleButton } from '../../../../../src/frontends/typescript/react/src/components/authentication/GoogleSignInButton'

/**
 * GoogleのSDKを起動せずログイン入口を描画し、その時点の通知先へ認証結果を届けられるようにします。
 * @param clickToken ボタンクリックで通知する場合のトークン。通知先を直接呼ぶケースでは指定しません。
 * @returns SDKの描画処理の代役と、直近の描画先に認証結果を通知する操作。
 */
export function createGoogleSignInButtonMock(clickToken?: string) {
  /** ログインボタンの描画と、その時点で渡された認証通知先を記録する代役。 */
  const renderGoogleButton = vi.fn<RenderGoogleButton>((
    /** ログインを試す要素の取り付け先。 */
    container,
    /** 今回の描画で認証結果を通知する相手。 */
    onCredential
  ) => {
    /** ログイン入口を画面上で確認し、必要ならクリックで認証結果を通知するボタン。 */
    const button = document.createElement('button')
    button.textContent = 'Googleでログイン'
    if (clickToken !== undefined) button.onclick = () => onCredential(clickToken)
    container.append(button)
  })

  /**
   * 直近に描画されたログイン入口へ、指定の資格情報を通知します。
   * @param token 認証結果として渡す ID トークン。
   * @throws Error Googleログイン入口の描画が済んでおらず、通知先が登録されていない場合。
   */
  function notifyCredential(token: string) {
    /** 最後に描画したログイン入口の通知先。 */
    const onCredential = renderGoogleButton.mock.lastCall?.[1]
    if (!onCredential) throw new Error('Googleのログイン欄が表示されていません')
    act(() => onCredential(token))
  }

  return { renderGoogleButton, notifyCredential }
}
