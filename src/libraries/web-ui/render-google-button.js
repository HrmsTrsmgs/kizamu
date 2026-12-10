/** このページでGoogle Identity Servicesの初期化が完了したかを保持します。 */
let initialized = false
/** 最後に描画を要求されたボタンの認証結果を通知する処理。 */
let notifyCredential
/** ボタンの描画ごとに進み、以前のボタンから届く応答を識別する値。 */
let buttonState = 0

/**
 * 指定要素に標準の Google ログインボタンを表示し、現在のボタンに対応する資格情報だけを通知します。同じページでは初期化に成功した最初のクライアント ID が使われます。
 * @param container 標準ログインボタンの描画先。
 * @param clientId このアプリのGoogleログインに使用するWebクライアントID。
 * @param onCredential 現在のボタンから受け取ったIDトークンを渡す通知先。
 * @param options 描画前に既存の子要素を取り除くかどうかの指定。既定では残します。
 * @throws Google SDK の初期化やボタンの描画で失敗した場合、元の例外を呼び出し元へ伝えます。
 */
export function renderGoogleButton(container, clientId, onCredential, { clearExisting = false } = {}) {
  notifyCredential = onCredential
  if (!initialized) {
    google.accounts.id.initialize({
      client_id: clientId,
      /**
       * 最後に表示を要求されたボタンに対応する認証結果だけを、現在の通知先へ渡します。
       * @param response Google から返された資格情報と、応答元の描画状態。
       */
      callback: response => {
        if (response.state === String(buttonState)) notifyCredential(response.credential)
      },
    })
    initialized = true
  }
  if (clearExisting) container.replaceChildren()
  google.accounts.id.renderButton(container, { type: 'standard', state: String(++buttonState) })
}
