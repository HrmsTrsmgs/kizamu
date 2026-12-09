import { afterEach, beforeEach, describe, it, vi } from 'vitest'
/** 各ケースで未初期化の状態からボタン描画を検証する対象。 */
let tested: typeof import('kizamu-web-ui').renderGoogleButton

describe('Googleログインボタンの描画', () => {
  /** 各ケースのボタン描画先。既存の子要素が描画時に残るかもここで確かめます。 */
  let container: HTMLDivElement
  /** Googleに渡したクライアントIDと、資格情報を受け取るコールバックを記録します。 */
  const initialize = vi.fn<(/** クライアント ID と認証結果の通知先を含む初期化設定。 */ options: {
    /** Googleに登録済みのアプリを指定するクライアントID。 */
    client_id: string,
    /** 初期化時に受け取り、テストからログインの成功を通知する関数。 */
    callback: (/** Google の初期化時に登録した通知先へ渡される認証応答。 */ response: {
      /** 通知先にそのまま渡すことを検証するIDトークン。 */
      credential: string
      /** 認証結果が対応するボタンの状態値。 */
      state?: string
    }) => void
  }) => void>()
  /** ボタン描画の引数、初期化との順序、描画時点の子要素を確かめる代役。 */
  const renderButton = vi.fn<(/** Google のログインボタンを取り付ける DOM 要素。 */ container: HTMLElement, /** ボタンの種類を指定する描画設定。 */ options: {
    /** 標準ボタンが指定されたことを照合する描画形式。 */
    type: string
    /** 描画したボタンと認証結果を対応付ける状態値。 */
    state?: string
  }) => void>()
  /** Googleから届いたIDトークンが呼び出し元へ渡ることを確かめる通知先。 */
  const onCredential = arrangeCredentialReceiver()

  beforeEach(async () => {
    vi.resetModules()
    tested = (await import('kizamu-web-ui')).renderGoogleButton
    vi.clearAllMocks()
    vi.stubGlobal('google', {
      /** テストで用意する Google Identity Services の API。 */
      accounts: {
        /** 初期化とボタン描画を提供する Google の ID API。 */
        id: {
          /** 認証結果の通知先を受け取る Google API の代役。 */
          initialize,
          /** 指定要素への Google ログインボタン描画を再現する。 */
          renderButton
        }
      }
    })
    container = document.createElement('div')
  })

  afterEach(() => vi.unstubAllGlobals())

  it('指定したクライアントIDでGoogleを初期化してから標準ボタンの描画を要求します', () => {
    tested(container, 'test-client', onCredential)

    initialize.should.have.callCount(1)
    initialize.mock.calls[0][0].client_id.should.equal('test-client')
    renderButton.should.have.callCount(1)
    renderButton.mock.calls[0].should.have.property('0', container)
    renderButton.mock.calls[0][1].should.include({ type: 'standard' })
    initialize.should.have.been.calledBefore(renderButton)
  })

  describe('同じページの別の描画先に再描画するとき', () => {
    /** 二つ目のボタンを取り付ける独立した描画先。 */
    let 再描画先: HTMLDivElement

    beforeEach(() => {
      再描画先 = document.createElement('div')
    })

    it('同じページでボタンを再描画してもGoogleの初期化は一度です', () => {
      tested(container, 'test-client', onCredential)
      tested(再描画先, 'test-client', onCredential)

      initialize.should.have.callCount(1)
      renderButton.should.have.callCount(2)
    })

    describe('再描画で通知先を切り替えるとき', () => {
      /** 再描画によって選ばれる認証結果の新しい通知先。 */
      let 再描画後の通知先: ReturnType<typeof arrangeCredentialReceiver>

      beforeEach(() => {
        再描画後の通知先 = arrangeCredentialReceiver()
      })

      it('再描画前の応答を新しい通知先へ渡しません', () => {
        tested(container, 'test-client', onCredential)
        tested(再描画先, 'test-client', 再描画後の通知先)

        /** 最初のボタンから遅れて届く応答を作るための状態値。 */
        const 以前のstate = renderButton.mock.calls[0][1].state
        /** 再描画後のボタンに対応する応答を作るための状態値。 */
        const 現在のstate = renderButton.mock.calls[1][1].state
        renderButton.mock.calls[0][1].should.have.property('state').that.is.a('string')
        renderButton.mock.calls[1][1].should.have.property('state').that.is.a('string').and.not.equal(以前のstate)
        initialize.mock.calls[0][0].callback({ credential: 'old-token', state: 以前のstate })
        initialize.mock.calls[0][0].callback({ credential: 'new-token', state: 現在のstate })

        onCredential.should.have.callCount(0)
        再描画後の通知先.should.have.been.calledOnceWith('new-token')
      })
    })
  })

  describe('描画先に既存の要素があるとき', () => {
    /** 描画を依頼された瞬間に残っていた子要素数。 */
    let 描画時の要素数: number[]

    beforeEach(() => {
      container.append(document.createElement('button'))
      描画時の要素数 = []
      renderButton.mockImplementationOnce(/** @param element Googleの描画処理が子要素を確認するコンテナー。 */ element => {
        描画時の要素数.push(element.children.length)
      })
    })

    it.each([
      {
        /** テスト結果に表示する条件または操作の名前。 */
        name: '既定では既存要素を残して描画します',
        /** ボタン描画時に渡す既存要素の扱いの指定。 */
        options: undefined,
        /** 描画処理が始まるときに残る既存の子要素の数。 */
        残る要素数: 1
      },
      {
        /** テスト結果に表示する条件または操作の名前。 */
        name: '既存要素の消去を指定すると描画前に削除します',
        /** ボタン描画時に渡す既存要素の扱いの指定。 */
        options: {
          /** 再描画する前にコンテナーの既存要素を取り除くときに真。 */
          clearExisting: true
        },
        /** 描画処理が始まるときに残る既存の子要素の数。 */
        残る要素数: 0
      },
    ])('$name', ({ options, 残る要素数 }) => {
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

  /**
   * 描画したボタンから認証結果が渡るたびにIDトークンを記録する通知先を用意します。
   * @returns Googleボタンから受け取った認証結果の回数と値を記録する代役。
   */
  function arrangeCredentialReceiver() {
    return vi.fn<(token: string) => void>()
  }
})
