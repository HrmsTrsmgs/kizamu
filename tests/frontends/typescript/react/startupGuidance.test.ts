import startupPage from '../../../../src/frontends/typescript/react/index.html?raw'
import { screen } from '@testing-library/react'
import { afterEach, beforeEach, describe, it } from 'vitest'

describe('Reactの起動案内', () => {
  let originalHead: ChildNode[]
  let originalBody: ChildNode[]

  beforeEach(() => {
    originalHead = Array.from(document.head.childNodes)
    originalBody = Array.from(document.body.childNodes)

    const page = new DOMParser().parseFromString(
      startupPage,
      'text/html',
    )
    document.head.innerHTML = page.head.innerHTML
    document.body.innerHTML = page.body.innerHTML
  })

  afterEach(() => {
    document.head.replaceChildren(...originalHead)
    document.body.replaceChildren(...originalBody)
  })

  it('Reactの本体を読み込む前に起動中で初回は時間がかかる可能性を案内します', () => {
    screen.getByText('起動中です。初回は時間がかかる場合があります。').should.toBeVisible()
  })

  it('Googleのログイン用スクリプトの応答を待つ間も起動案内が見えます', () => {
    ArrangeForGoogleのログイン用スクリプトの応答を待つ間も起動案内が見えます()

    screen.getByText('起動中です。初回は時間がかかる場合があります。').should.toBeVisible()
  })

  /**
   * Googleの同期スクリプトでHTMLの解析が止まった時点の画面を用意します。
   * @throws 対象の同期スクリプトがない場合。
   */
  function ArrangeForGoogleのログイン用スクリプトの応答を待つ間も起動案内が見えます() {
    const script = document.querySelector(
      'script[src="https://accounts.google.com/gsi/client"]:not([async], [defer], [type="module"])',
    )
    if (!script) throw new Error('Googleの同期スクリプトが見つかりません。')

    const unparsed = document.createRange()
    unparsed.setStartAfter(script)
    unparsed.setEnd(document.body, document.body.childNodes.length)
    unparsed.deleteContents()
  }
})
