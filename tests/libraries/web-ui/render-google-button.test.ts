import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
let tested: typeof import('kizamu-web-ui').renderGoogleButton

describe('Googleログインボタンの描画', () => {
  let container: HTMLDivElement
  const initialize = vi.fn<(options: { client_id: string, callback: (response: { credential: string, state?: string }) => void }) => void>()
  const renderButton = vi.fn<(container: HTMLElement, options: { type: string, state?: string }) => void>()
  const onCredential = vi.fn<(token: string) => void>()

  beforeEach(async () => {
    vi.resetModules()
    tested = (await import('kizamu-web-ui')).renderGoogleButton
    vi.clearAllMocks()
    vi.stubGlobal('google', { accounts: { id: { initialize, renderButton } } })
    container = document.createElement('div')
  })

  afterEach(() => vi.unstubAllGlobals())

  it('指定したクライアントIDでGoogleを初期化してから標準ボタンの描画を要求します', () => {
    tested(container, 'test-client', onCredential)

    initialize.should.have.callCount(1)
    initialize.mock.calls[0][0].client_id.should.equal('test-client')
    renderButton.should.have.callCount(1)
    expect(renderButton.mock.calls[0][0]).toBe(container)
    renderButton.mock.calls[0][1].should.include({ type: 'standard' })
    initialize.should.have.been.calledBefore(renderButton)
  })

  it('同じページでボタンを再描画してもGoogleの初期化は一度です', () => {
    tested(container, 'test-client', onCredential)
    tested(document.createElement('div'), 'test-client', onCredential)

    initialize.should.have.callCount(1)
    renderButton.should.have.callCount(2)
  })

  it('再描画前の応答を新しい通知先へ渡しません', () => {
    const 再描画後の通知先 = vi.fn<(token: string) => void>()
    tested(container, 'test-client', onCredential)
    tested(document.createElement('div'), 'test-client', 再描画後の通知先)

    const 以前のstate = renderButton.mock.calls[0][1].state
    const 現在のstate = renderButton.mock.calls[1][1].state
    renderButton.mock.calls[0][1].should.have.property('state').that.is.a('string')
    renderButton.mock.calls[1][1].should.have.property('state').that.is.a('string').and.not.equal(以前のstate)
    initialize.mock.calls[0][0].callback({ credential: 'old-token', state: 以前のstate })
    initialize.mock.calls[0][0].callback({ credential: 'new-token', state: 現在のstate })

    onCredential.should.have.callCount(0)
    再描画後の通知先.should.have.been.calledOnceWith('new-token')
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

    initialize.mock.calls[0][0].callback({ credential: 'id-token', state: renderButton.mock.calls[0][1].state })

    onCredential.should.have.been.calledOnceWith('id-token')
  })
})
