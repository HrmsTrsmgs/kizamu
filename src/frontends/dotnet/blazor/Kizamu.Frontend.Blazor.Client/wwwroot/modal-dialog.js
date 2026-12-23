/** ブラウザーの標準モーダルとしてダイアログを開きます。 */
export function showModal(dialog) {
  if (!dialog?.isConnected) return

  dialog.addEventListener('cancel', event => event.preventDefault())
  dialog.showModal()
}

/** ブラウザーの標準モーダルとして開いたダイアログを閉じます。 */
export function closeModal(dialog) {
  if (!dialog?.isConnected) return

  dialog.close()
}
