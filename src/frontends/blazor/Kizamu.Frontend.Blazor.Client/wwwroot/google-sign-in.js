window.kizamuGoogleSignIn = async (container, clientId, receiver) => {
  const { renderGoogleButton } = await import('./render-google-button.js')
  renderGoogleButton(container, clientId, token => receiver.invokeMethodAsync('ReceiveCredentialAsync', token))
}
