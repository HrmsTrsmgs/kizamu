import { useCallback, useState } from 'react'

export type RenderGoogleButton = (container: HTMLElement, onCredential: (token: string) => void) => void

type GoogleSignInButtonProps = {
  renderGoogleButton: RenderGoogleButton
  onCredential: (token: string) => void
}

export default function GoogleSignInButton({ renderGoogleButton, onCredential }: GoogleSignInButtonProps) {
  const [renderFailed, setRenderFailed] = useState(false)
  const attachGoogleButton = useCallback((container: HTMLDivElement | null) => {
    if (!container) return
    let attached = true
    try {
      renderGoogleButton(container, token => {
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
