/** このページでGoogle Identity Servicesの初期化が完了したかを保持します。 */
let initialized = false
/** 最後に描画を要求されたボタンの認証結果を通知する処理。 */
let notifyCredential
/** ボタンの描画ごとに進み、以前のボタンから届く応答を識別する値。 */
let buttonState = 0

/**
 * Google Identity Servicesをページ内で一度だけ初期化し、現在のボタンに対応する資格情報だけを通知します。
 * @param container 標準ログインボタンの描画先。
 * @param clientId このアプリのGoogleログインに使用するWebクライアントID。
 * @param onCredential 現在のボタンから受け取ったIDトークンを渡す通知先。
 * @param options 描画前に既存の子要素を取り除くかどうかの指定。既定では残します。
 */
export function renderGoogleButton(container, clientId, onCredential, { clearExisting = false } = {}) {
  notifyCredential = onCredential
  if (!initialized) {
    google.accounts.id.initialize({
      client_id: clientId,
      /** 初期化時に一度登録し、応答の描画状態によって現在の通知先へ資格情報を渡す処理。 */
      callback: /** @param response 返された資格情報と、応答元の描画状態。 */ response => {
        if (response.state === String(buttonState)) notifyCredential(response.credential)
      },
    })
    initialized = true
  }
  if (clearExisting) container.replaceChildren()
  google.accounts.id.renderButton(container, { type: 'standard', state: String(++buttonState) })
}
