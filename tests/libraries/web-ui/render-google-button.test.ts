import { afterEach, beforeEach, describe, it, vi } from 'vitest'
import { renderGoogleButton as tested } from 'kizamu-web-ui'

describe('Googleログインボタンの描画', () => {
  let container: HTMLDivElement
  const initialize = vi.fn<(options: { client_id: string, callback: (response: { credential: string }) => void }) => void>()
  const renderButton = vi.fn<(container: HTMLElement, options: { type: string }) => void>()
  const onCredential = vi.fn<(token: string) => void>()

  beforeEach(() => {
    vi.clearAllMocks()
    vi.stubGlobal('google', { accounts: { id: { initialize, renderButton } } })
    container = document.createElement('div')
  })

  afterEach(() => vi.unstubAllGlobals())

  it('指定したクライアントIDでGoogleを初期化してから標準ボタンの描画を要求します', () => {
    tested(container, 'test-client', onCredential)

    initialize.should.have.callCount(1)
    initialize.mock.calls[0][0].client_id.should.equal('test-client')
    renderButton.should.have.been.calledOnceWith(container, { type: 'standard' })
    initialize.should.have.been.calledBefore(renderButton)
  })

  describe('描画先に既存の要素があるとき', () => {
    beforeEach(() => {
      container.append(document.createElement('button'))
    })

    it.each([
      { name: '既定では既存要素を残して描画します', options: undefined, 残る要素数: 1 },
      { name: '既存要素の消去を指定すると描画前に削除します', options: { clearExisting: true }, 残る要素数: 0 },
    ])('$name', ({ options, 残る要素数 }) => {
      const 描画時の要素数: number[] = []
      renderButton.mockImplementationOnce(element => {
        描画時の要素数.push(element.children.length)
      })

      tested(container, 'test-client', onCredential, options)

      renderButton.should.have.callCount(1)
      描画時の要素数.should.deep.equal([残る要素数])
    })
  })

  it('Googleから受け取った資格情報を通知先に渡します', () => {
    tested(container, 'test-client', onCredential)

    initialize.mock.calls[0][0].callback({ credential: 'id-token' })

    onCredential.should.have.been.calledOnceWith('id-token')
  })
})
