/** ブラウザーの標準モーダルとして登録ダイアログを開きます。 */
export function showModal(dialog) {
  if (!dialog?.isConnected) return

  dialog.addEventListener('cancel', event => event.preventDefault())
  dialog.showModal()
}

/** ブラウザーの標準モーダルとして開いた登録ダイアログを閉じます。 */
export function closeModal(dialog) {
  if (!dialog?.isConnected) return

  dialog.close()
}
