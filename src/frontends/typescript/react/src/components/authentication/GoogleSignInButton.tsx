import { useCallback, useState } from 'react'

/**
 * 指定した要素にボタンを描画し、認証が成功したら ID トークンをコールバックへ渡します。
 * @param container ログインボタンの取り付け先となる DOM 要素。
 * @param onCredential Google が ID トークンを返したときに呼ぶ通知先。
 * @throws 描画処理で発生した例外は呼び出し元へ伝わります。
 */
export type RenderGoogleButton = (container: HTMLElement, onCredential: (/** 認証結果として Google から受け取る ID トークン。 */ token: string) => void) => void

/** 認証ボタンの描画処理と資格情報の通知先。 */
type GoogleSignInButtonProps = {
  /** ボタン用の要素が取り付けられたときに呼ぶ描画処理。 */
  renderGoogleButton: RenderGoogleButton
  /**
   * 取り付け中のボタンから ID トークンを受け取ったときに呼ぶ通知先。
   * @param token Google が現在のボタンへ返した ID トークン。
   */
  onCredential: (token: string) => void
}

/**
 * Google のログインボタンを配置し、現在のボタンで得た資格情報だけを親に渡します。
 * @param props ログインボタンの描画処理と認証結果の通知先。
 * @returns ボタンを取り付ける要素と、描画失敗時の再読み込み案内。
 */
export default function GoogleSignInButton({ renderGoogleButton, onCredential }: GoogleSignInButtonProps) {
  /** 現在の表示でログインボタンの描画に失敗し、再読み込み案内が必要かどうかとその更新処理。 */
  const [renderFailed, setRenderFailed] = useState(false)
  /**
   * 描画先にボタンを取り付け、取り外し時には子要素と以前の通知を無効にします。
   * @param container ボタンの取り付け先。取り外し時など null が渡された場合は取り付け処理を行いません。
   * @returns 現在の取り付けを無効にして要素を空にする後始末。要素がない場合は返しません。
   */
  const attachGoogleButton = useCallback((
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
