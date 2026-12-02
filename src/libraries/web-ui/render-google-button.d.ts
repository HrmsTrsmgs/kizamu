/**
 * Google Identity Servicesをページ内で一度だけ初期化し、標準ボタンを描画します。
 * @param container ボタンを配置する要素。
 * @param clientId このアプリのGoogleログインに使うWebクライアントID。
 * @param onCredential 最後に描画されたボタンからGoogleが資格情報を返したときにIDトークンを受け取る処理。
 * @param options 再描画時の既存要素の扱い。
 */
export function renderGoogleButton(
  container: HTMLElement,
  clientId: string,
  onCredential: (/** 認証結果として Google から受け取る ID トークン。 */ token: string) => void,
  options?: {
    /** true の場合、ボタンを描画する前に描画先の子要素をすべて取り除きます。既定値は false です。 */
    clearExisting?: boolean
  },
): void
