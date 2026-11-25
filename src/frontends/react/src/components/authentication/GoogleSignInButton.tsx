import { useEffect, useRef } from 'react'

export type RenderGoogleButton = (container: HTMLElement, onCredential: (token: string) => void) => void

type GoogleSignInButtonProps = {
  renderGoogleButton: RenderGoogleButton
  onCredential: (token: string) => void
}

export default function GoogleSignInButton({ renderGoogleButton, onCredential }: GoogleSignInButtonProps) {
  const container = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (container.current) renderGoogleButton(container.current, onCredential)
  }, [renderGoogleButton, onCredential])

  return <div ref={container} />
}
