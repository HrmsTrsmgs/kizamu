import { useCallback } from 'react'

export type RenderGoogleButton = (container: HTMLElement, onCredential: (token: string) => void) => void

type GoogleSignInButtonProps = {
  renderGoogleButton: RenderGoogleButton
  onCredential: (token: string) => void
}

export default function GoogleSignInButton({ renderGoogleButton, onCredential }: GoogleSignInButtonProps) {
  const attachGoogleButton = useCallback((container: HTMLDivElement | null) => {
    if (!container) return
    let attached = true
    renderGoogleButton(container, token => {
      if (attached) onCredential(token)
    })
    return () => {
      attached = false
      container.replaceChildren()
    }
  }, [renderGoogleButton, onCredential])

  return <div ref={attachGoogleButton} />
}
