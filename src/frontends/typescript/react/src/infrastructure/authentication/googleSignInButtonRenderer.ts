import { renderGoogleButton as renderButton } from 'kizamu-web-ui'

/**
 * ビルド時のクライアント ID で Google ボタンを描画し直し、認証結果を呼び出し側へ渡します。
 * @param container Google のログインボタンを取り付ける DOM 要素。
 * @param onCredential Google が ID トークンを返したときの通知先。
 * @throws Google SDK の初期化や描画時に発生した例外を呼び出し元へ伝えます。
 */
export function renderGoogleButton(container: HTMLElement, onCredential: (/** 認証結果として Google から受け取る ID トークン。 */ token: string) => void) {
  renderButton(container, import.meta.env.VITE_GOOGLE_CLIENT_ID ?? '', onCredential, { clearExisting: true })
}
