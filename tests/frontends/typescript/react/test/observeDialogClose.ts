import { vi } from 'vitest'

/** ダイアログを閉じるときのDOM接続状態を記録します。 */
export function observeDialogClose() {
  const 閉じたときの接続状態: boolean[] = []
  const close = HTMLDialogElement.prototype.close
  const spy = vi.spyOn(HTMLDialogElement.prototype, 'close').mockImplementation(function (this: HTMLDialogElement) {
    閉じたときの接続状態.push(this.isConnected)
    close.call(this)
  })
  return { 閉じたときの接続状態, restore: () => spy.mockRestore() }
}
