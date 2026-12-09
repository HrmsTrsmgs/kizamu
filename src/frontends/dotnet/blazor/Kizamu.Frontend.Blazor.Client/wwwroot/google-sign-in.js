import { renderGoogleButton } from './render-google-button.js'

/**
 * Googleログインボタンを表示し、そのボタンで得た認証結果を.NET側へ通知します。
 * @param container 未認証の画面にボタンを取り付ける要素。
 * @param clientId Googleに登録したこのアプリのクライアントID。
 * @param receiver IDトークンを受け取る.NET側の通知先。
 * @throws Google SDK の初期化や描画時に発生した例外を呼び出し元へ伝えます。
 */
export function renderGoogleSignInButton(container, clientId, receiver) {
  renderGoogleButton(container, clientId, /** @param token Googleが現在のボタンへ返したIDトークン。 */ token => receiver.invokeMethodAsync('ReceiveCredentialAsync', token))
}
