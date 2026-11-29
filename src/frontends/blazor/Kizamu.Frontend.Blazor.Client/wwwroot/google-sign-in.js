import { renderGoogleButton } from './render-google-button.js'

/** Googleログインボタンの描画と認証結果の.NET側への通知を接続します。 */
export function renderGoogleSignInButton(container, clientId, receiver) {
  renderGoogleButton(container, clientId, token => receiver.invokeMethodAsync('ReceiveCredentialAsync', token))
}
