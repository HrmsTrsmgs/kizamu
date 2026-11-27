import { renderGoogleButton as renderButton } from 'kizamu-web-ui'

export function renderGoogleButton(container: HTMLElement, onCredential: (token: string) => void) {
  renderButton(container, import.meta.env.VITE_GOOGLE_CLIENT_ID ?? '', onCredential, { clearExisting: true })
}
