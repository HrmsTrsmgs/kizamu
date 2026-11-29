/** Google Identity Servicesの標準ボタンを表示し、受け取った資格情報を通知します。 */
export function renderGoogleButton(container, clientId, onCredential, { clearExisting = false } = {}) {
  google.accounts.id.initialize({
    client_id: clientId,
    callback: response => onCredential(response.credential),
  })
  if (clearExisting) container.replaceChildren()
  google.accounts.id.renderButton(container, { type: 'standard' })
}
