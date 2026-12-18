import startupPage from '../../../../src/frontends/typescript/react/index.html?raw'
import { screen } from '@testing-library/react'
import { afterEach, beforeEach, describe, it } from 'vitest'

describe('Reactの起動案内', () => {
  let originalHead: ChildNode[]
  let originalBody: ChildNode[]

  beforeEach(() => {
    originalHead = Array.from(document.head.childNodes)
    originalBody = Array.from(document.body.childNodes)
  })

  afterEach(() => {
    document.head.replaceChildren(...originalHead)
    document.body.replaceChildren(...originalBody)
  })

  it('Reactの本体を読み込む前に起動中で初回は時間がかかる可能性を案内します', () => {
    const page = new DOMParser().parseFromString(
      startupPage,
      'text/html',
    )
    document.head.innerHTML = page.head.innerHTML
    document.body.innerHTML = page.body.innerHTML

    screen.getByText('起動中です。初回は時間がかかる場合があります。').should.toBeVisible()
  })
})
