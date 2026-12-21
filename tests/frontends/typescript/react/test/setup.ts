import '@testing-library/jest-dom/vitest'
import '../../../../should.mjs'
import { cleanup } from '@testing-library/react'
import { afterEach } from 'vitest'

// JSDOM のノードはテストワーカーの Object.prototype を継承しないため、ノード側にも should を設定する。
if (typeof Node !== 'undefined') {
  Object.defineProperty(
    Node.prototype,
    'should',
    Object.getOwnPropertyDescriptors(Object.prototype).should,
  )
}

// この環境にないダイアログの開閉を再現し、アクセシビリティ検索で表示状態を区別する。
if (typeof HTMLDialogElement !== 'undefined' && typeof HTMLDialogElement.prototype.showModal !== 'function') {
  Object.defineProperties(HTMLDialogElement.prototype, {
    showModal: {
      configurable: true,
      /** @this 開くダイアログ。 */
      value(this: HTMLDialogElement) { this.open = true },
    },
    close: {
      configurable: true,
      /** @this 閉じるダイアログ。 */
      value(this: HTMLDialogElement) { this.open = false },
    },
  })
}

afterEach(cleanup)
