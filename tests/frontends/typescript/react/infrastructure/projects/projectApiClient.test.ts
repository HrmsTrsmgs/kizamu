import { constants as HttpStatus } from 'node:http2'
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it } from 'vitest'
import { setupFetchMock } from '../fetchMock'
import { AuthenticationRequiredError } from '../../../../../../src/frontends/typescript/react/src/presentation/authentication/authenticationRequiredError'
import { readFetchRequest } from '../httpRequest'
import { createProjectApiClient } from '../../../../../../src/frontends/typescript/react/src/infrastructure/projects/projectApiClient'

describe('projectApiClient', () => {
  /** 要求に指定したトークンを付けるプロジェクト API クライアント。 */
  const tested = createProjectApiClient('id-token')
  /** 各ケースの通信を観測し、既定では登録済みのプロジェクトを返す代役。 */
  const http = setupFetchMock(() => Response.json({ name: '登録済み', id: 'registered' }, { status: HttpStatus.HTTP_STATUS_CREATED }))

  describe('プロジェクト一覧APIが空の一覧を返すとき', () => {
    beforeEach(() => {
      http.arrangeNextJsonResponse([])
    })

    it('プロジェクト一覧APIへ認証情報を送ります', async () => {
      await tested.getProjects()

      http.request.should.have.callCount(1)
      readFetchRequest(http.request.mock.calls[0]).should.include({
        /** API クライアントが要求を送る URL。 */
        url: '/api/projects',
        /** API クライアントの要求で使う HTTP メソッド。 */
        method: 'GET',
        /** 要求に付ける Authorization ヘッダーの値。 */
        authorization: 'Bearer id-token'
      })
    })

    it('空の応答は空の一覧になります', async () => {
      ;(await tested.getProjects()).should.toStrictEqual([])
    })
  })

  it('プロジェクト一覧APIが返した名前と識別子を持つプロジェクトを応答順に取得できます', async () => {
    http.arrangeNextJsonResponse([
      { name: '開発', id: 'development' },
      { name: '調査', id: 'research' },
    ])

    ;(await tested.getProjects()).should.toStrictEqual([new Project('開発', 'development'), new Project('調査', 'research')])
  })

  it('プロジェクト一覧APIが認証を拒否すると再ログインが必要なことを通知します', async () => {
    http.arrangeNextJsonResponse([], HttpStatus.HTTP_STATUS_UNAUTHORIZED)

    await tested.getProjects().should.rejects.toThrow(AuthenticationRequiredError)
  })

  it.each([{
    /** 一覧の形式として受理されない JSON 応答の本文。 */
    body: null
  }, {
    /** 一覧の形式として受理されない JSON 応答の本文。 */
    body: {}
  }, {
    /** 一覧の形式として受理されない JSON 応答の本文。 */
    body: [{
      /** 文字列以外のプロジェクト名として拒否されるテスト値。 */
      name: 1
    }]
  }, {
    /** 一覧の形式として受理されない JSON 応答の本文。 */
    body: [{}]
  }])('プロジェクト一覧APIの応答が一覧でないか要素が不正なときはエラーを返します ($body)', async ({ body }) => {
    http.arrangeNextJsonResponse(body)

    await tested.getProjects().should.rejects.toThrow()
  })

  it('プロジェクト登録APIへ名前をJSONで送ります', async () => {
    await tested.registerProject('開発')

    http.request.should.have.callCount(1)
    readFetchRequest(http.request.mock.calls[0]).should.deep.equal({
      /** API クライアントが要求を送る URL。 */
      url: '/api/projects',
      /** API クライアントの要求で使う HTTP メソッド。 */
      method: 'POST',
      /** 要求に付ける Authorization ヘッダーの値。 */
      authorization: 'Bearer id-token',
      /** 要求本文の形式を示す Content-Type ヘッダーの値。 */
      contentType: 'application/json',
      /** 登録要求に含まれる JSON 本文。 */
      body: JSON.stringify({
        /** この要求または応答で扱うプロジェクト名。 */
        name: '開発'
      }),
    })
  })

  it('プロジェクト登録APIが認証を拒否すると再ログインが必要なことを通知します', async () => {
    http.arrangeJsonResponse({ name: '開発' }, HttpStatus.HTTP_STATUS_UNAUTHORIZED)

    await tested.registerProject('開発').should.rejects.toThrow(AuthenticationRequiredError)
  })

  it.each([null, '開発', {
    /** 応答でプロジェクトを識別する値。 */
    id: 'development'
  }, {
    /** 名前として受理されない数値。 */
    name: 1,
    /** 応答でプロジェクトを識別する値。 */
    id: 'development'
  }])('プロジェクト登録APIの応答がプロジェクトでないとエラーを返します (%j)', /** @param body 識別子または名前の形式が不正な応答本文。 */ async body => {
    http.arrangeJsonResponse(body, HttpStatus.HTTP_STATUS_CREATED)

    await tested.registerProject('開発').should.rejects.toThrow()
  })

  it.each([{
    /** モック応答が返すプロジェクト名。 */
    name: '開発'
  }, {
    /** モック応答が返すプロジェクト名。 */
    name: '開発',
    /** 識別子が文字列でない応答を表す null。 */
    id: null
  }, {
    /** モック応答が返すプロジェクト名。 */
    name: '開発',
    /** 文字列の識別子として受理されない数値。 */
    id: 123
  }])(
    'プロジェクト登録APIの応答に文字列の識別子がないとエラーを返します (%j)',
    /** @param body 識別子または名前の形式が不正な応答本文。 */ async body => {
      http.arrangeNextJsonResponse(body, HttpStatus.HTTP_STATUS_CREATED)

      await tested.registerProject('開発').should.rejects.toThrow()
    },
  )

  it('プロジェクト登録APIの応答をプロジェクトへ変換します', async () => {
    ;(await tested.registerProject('開発')).should.toStrictEqual(new Project('登録済み', 'registered'))
  })

  it('プロジェクトの名前変更APIへ選んだプロジェクトの新しい名前をJSONで送ります', async () => {
    http.arrangeResponse(null, HttpStatus.HTTP_STATUS_NO_CONTENT)

    await tested.renameProject(new Project('開発', 'development'), '製品開発')

    http.request.should.have.callCount(1)
    /** 名前変更時に送信されたHTTP要求の観測値。 */
    const request = readFetchRequest(http.request.mock.calls[0])
    request.should.include({
      method: 'PATCH',
      url: '/api/projects/development',
      contentType: 'application/json',
    })
    JSON.parse(String(request.body)).should.have.property('name', '製品開発')
  })

  // 06-通信-04 名前変更APIへの認証情報の送信が未検証です。PATCH要求のBearer認証情報を直接確認する工程で解除します。
  it.skip('プロジェクトの名前変更APIへ認証情報を送ります', async () => {
    http.arrangeResponse(null, HttpStatus.HTTP_STATUS_NO_CONTENT)

    await tested.renameProject(new Project('開発', 'development'), '製品開発')

    http.request.should.have.callCount(1)
    readFetchRequest(http.request.mock.calls[0]).should.include({
      /** 名前変更要求に使う HTTP メソッド。 */
      method: 'PATCH',
      /** 名前変更対象を含む API の URL。 */
      url: '/api/projects/development',
      /** 要求に付ける Authorization ヘッダーの値。 */
      authorization: 'Bearer id-token',
    })
  })

  // 06-通信-07 名前変更APIの認証切れに対する通知が未検証です。HTTP 401に対する再認証の公開契約を確認する工程で解除します。
  it.skip('プロジェクトの名前変更APIが認証を拒否すると再ログインが必要なことを通知します', async () => {
    http.arrangeResponse(null, HttpStatus.HTTP_STATUS_UNAUTHORIZED)

    await tested.renameProject(new Project('開発', 'development'), '製品開発').should.rejects.toThrow(AuthenticationRequiredError)
    http.request.should.toHaveBeenCalled()
  })

  // 06-通信-09 名前変更APIの通常のHTTP応答失敗が未検証です。401以外の失敗ステータスが再認証以外のエラーになることを確認する工程で解除します。
  it.skip('プロジェクトの名前変更APIの認証切れ以外のHTTPエラーを通常の通信失敗として伝えます', async () => {
    http.arrangeJsonResponse({}, HttpStatus.HTTP_STATUS_NOT_FOUND)

    /** 通常のエラーで拒否されるかを同じ名前変更要求で照合する Promise。 */
    const 操作 = tested.renameProject(new Project('開発', 'development'), '製品開発')

    await 操作.should.rejects.toThrow(Error)
    await 操作.should.rejects.not.toThrow(AuthenticationRequiredError)
    http.request.should.toHaveBeenCalled()
  })

  // 06-通信-11 名前変更要求の送信自体の失敗が未検証です。応答前の通信失敗が呼び出し元へ伝わることを確認する工程で解除します。
  it.skip('プロジェクトの名前変更APIへの通信が応答前に失敗すると通信失敗を伝えます', async () => {
    http.request.mockRejectedValue(new TypeError())

    /** 通信失敗が再認証以外のエラーで拒否されるかを照合する Promise。 */
    const 操作 = tested.renameProject(new Project('開発', 'development'), '製品開発')

    await 操作.should.rejects.toThrow(Error)
    await 操作.should.rejects.not.toThrow(AuthenticationRequiredError)
    http.request.should.toHaveBeenCalled()
  })
})
