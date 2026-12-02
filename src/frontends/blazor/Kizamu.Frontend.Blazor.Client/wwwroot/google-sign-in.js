import { renderGoogleButton } from './render-google-button.js'

/**
 * Googleログインボタンの描画と認証結果の.NET側への通知を接続します。
 * @param container 未認証の画面にボタンを取り付ける要素。
 * @param clientId Googleに登録したこのアプリのクライアントID。
 * @param receiver IDトークンを受け取る.NET側の通知先。
 */
export function renderGoogleSignInButton(container, clientId, receiver) {
  renderGoogleButton(container, clientId, /** @param token Googleが現在のボタンへ返したIDトークン。 */ token => receiver.invokeMethodAsync('ReceiveCredentialAsync', token))
}
