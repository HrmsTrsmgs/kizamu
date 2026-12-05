import { useCallback, useState } from 'react'

/** 指定した要素にボタンを描画し、認証が成功したら ID トークンをコールバックへ渡します。 */
export type RenderGoogleButton = (/** Google のログインボタンを取り付ける DOM 要素。 */ container: HTMLElement, /** Google が ID トークンを返したときの通知先。 */ onCredential: (/** 認証結果として Google から受け取る ID トークン。 */ token: string) => void) => void

/** 認証ボタンの描画処理と資格情報の通知先。 */
type GoogleSignInButtonProps = {
  /** ボタン用の要素が取り付けられたときに呼ぶ描画処理。 */
  renderGoogleButton: RenderGoogleButton
  /** 取り付け中のボタンから ID トークンを受け取ったときに呼ぶ通知先。 */
  onCredential: (/** 認証結果として Google から受け取る ID トークン。 */ token: string) => void
}

/** Google のログインボタンを配置し、現在のボタンで得た資格情報だけを親に渡します。 */
export default function GoogleSignInButton({ renderGoogleButton, onCredential }: GoogleSignInButtonProps) {
  /** 現在の表示でログインボタンの描画に失敗し、再読み込み案内が必要かどうかとその更新処理。 */
  const [renderFailed, setRenderFailed] = useState(false)
  /** 描画先にボタンを取り付け、取り外し時には子要素と以前の通知を無効にします。 */
  const attachGoogleButton = useCallback((
    /** ボタン描画先の要素。取り外したときは null。 */
    container: HTMLDivElement | null
  ) => {
    if (!container) return
    /** この取り付けに対応する認証結果をまだ親に渡せるかを示します。 */
    let attached = true
    try {
      renderGoogleButton(container, /** @param token 認証結果として Google から受け取る ID トークン。 */ token => {
        if (attached) onCredential(token)
      })
    } catch {
      setRenderFailed(true)
    }
    return () => {
      attached = false
      container.replaceChildren()
    }
  }, [renderGoogleButton, onCredential])

  return (
    <>
      {renderFailed && <p role="alert">Googleのログインが利用できません。ページを再読み込みしてください。</p>}
      <div ref={attachGoogleButton} />
    </>
  )
}
