/** ブラウザーの標準モーダルとして登録ダイアログを開きます。 */
export function showModal(dialog) {
  if (!dialog?.isConnected) return

  dialog.addEventListener('cancel', event => event.preventDefault())
  dialog.showModal()
}
