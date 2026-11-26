export function renderGoogleButton(
  container: HTMLElement,
  clientId: string,
  onCredential: (token: string) => void,
  options?: { clearExisting?: boolean },
): void
