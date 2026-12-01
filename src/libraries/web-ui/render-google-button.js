let initialized = false
let notifyCredential
let buttonState = 0

/** Google Identity Servicesの標準ボタンを表示し、受け取った資格情報を通知します。 */
export function renderGoogleButton(container, clientId, onCredential, { clearExisting = false } = {}) {
  notifyCredential = onCredential
  if (!initialized) {
    google.accounts.id.initialize({
      client_id: clientId,
      callback: response => {
        if (response.state === String(buttonState)) notifyCredential(response.credential)
      },
    })
    initialized = true
  }
  if (clearExisting) container.replaceChildren()
  google.accounts.id.renderButton(container, { type: 'standard', state: String(++buttonState) })
}
