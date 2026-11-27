import { useLayoutEffect, useRef } from 'react'

export type RenderGoogleButton = (container: HTMLElement, onCredential: (token: string) => void) => void

type GoogleSignInButtonProps = {
  renderGoogleButton: RenderGoogleButton
  onCredential: (token: string) => void
}

export default function GoogleSignInButton({ renderGoogleButton, onCredential }: GoogleSignInButtonProps) {
  const containerRef = useRef<HTMLDivElement>(null)

  useLayoutEffect(() => {
    // このeffectはdivがDOMに接続された後に実行されます。
    const container = containerRef.current!
    let attached = true
    renderGoogleButton(container, token => {
      if (attached) onCredential(token)
    })
    return () => {
      attached = false
      container.replaceChildren()
    }
  }, [renderGoogleButton, onCredential])

  return <div ref={containerRef} />
}
