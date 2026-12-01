import { constants as HttpStatus } from 'node:http2'
import { Project } from 'kizamu-domain-typescript'
import { afterEach, beforeEach, describe, it, vi, type Mock } from 'vitest'
import { AuthenticationRequiredError } from '../../../../../src/frontends/react/src/presentation/authentication/authenticationRequiredError'
import { createProjectApiClient } from '../../../../../src/frontends/react/src/infrastructure/projects/projectApiClient'

describe('projectApiClient', () => {
  /** 要求に指定したトークンを付けるプロジェクト API クライアント。 */
  const tested = createProjectApiClient('id-token')
  /** 各ケースの要求先・認証・本文の検証と応答の差し替えに使う通信モック。 */
  let fetchMock: Mock<typeof fetch>

  beforeEach(() => {
    fetchMock = vi.fn<typeof fetch>()
    vi.stubGlobal('fetch', fetchMock)
    fetchMock.mockImplementation(async () => Response.json({
      /** モック応答が返すプロジェクト名。 */
      name: '開発',
      /** 応答でプロジェクトを識別する値。 */
      id: 'development'
    }, { status: HttpStatus.HTTP_STATUS_CREATED }))
  })

  afterEach(() => vi.unstubAllGlobals())

  it('プロジェクト登録APIが返した識別子をモデルから取得できます', async () => {
    fetchMock.mockResolvedValueOnce(Response.json({
      /** モック応答が返すプロジェクト名。 */
      name: '開発',
      /** 応答でプロジェクトを識別する値。 */
      id: 'development'
    }, { status: HttpStatus.HTTP_STATUS_CREATED }))

    /** サーバーが返した識別子を照合する登録結果。 */
    const project = await tested.registerProject('開発')

    project.should.have.property('id', 'development')
  })

  it('プロジェクト一覧APIへ認証情報を送ります', async () => {
    fetchMock.mockResolvedValueOnce(Response.json([]))

    await tested.getProjects()

    fetchMock.should.have.callCount(1)
    /** 一覧取得が送った最初の要求の宛先とオプション。 */
    const [url, init] = fetchMock.mock.calls[0]
    ;({
      /** API クライアントが要求を送る URL。 */
      url,
      /** API クライアントの要求で使う HTTP メソッド。 */
      method: init?.method ?? 'GET',
      /** 要求に付ける Authorization ヘッダーの値。 */
      authorization: new Headers(init?.headers).get('Authorization')
    })
      .should.deep.equal({
        /** API クライアントが要求を送る URL。 */
        url: '/api/projects',
        /** API クライアントの要求で使う HTTP メソッド。 */
        method: 'GET',
        /** 要求に付ける Authorization ヘッダーの値。 */
        authorization: 'Bearer id-token'
      })
  })

  it('プロジェクト一覧APIが返した名前と識別子を持つプロジェクトを応答順に取得できます', async () => {
    fetchMock.mockResolvedValueOnce(Response.json([{
      /** モック応答が返すプロジェクト名。 */
      name: '開発',
      /** 応答でプロジェクトを識別する値。 */
      id: 'development'
    }, {
      /** モック応答が返すプロジェクト名。 */
      name: '調査',
      /** 応答でプロジェクトを識別する値。 */
      id: 'research'
    }]))

    ;(await tested.getProjects()).should.toStrictEqual([new Project('開発', 'development'), new Project('調査', 'research')])
  })

  it('プロジェクト一覧APIの空の応答は空の一覧になります', async () => {
    fetchMock.mockResolvedValueOnce(Response.json([]))

    ;(await tested.getProjects()).should.toStrictEqual([])
  })

  it('プロジェクト一覧APIが認証を拒否すると再ログインが必要なことを通知します', async () => {
    fetchMock.mockResolvedValueOnce(Response.json([], { status: HttpStatus.HTTP_STATUS_UNAUTHORIZED }))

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
    fetchMock.mockResolvedValueOnce(Response.json(body))

    await tested.getProjects().should.rejects.toThrow()
  })

  it('プロジェクト登録APIへ名前をJSONで送ります', async () => {
    await tested.registerProject('開発')

    fetchMock.should.have.callCount(1)
    /** 登録処理が送った最初の要求の宛先とオプション。 */
    const [url, init] = fetchMock.mock.calls[0]
    ;({
      /** API クライアントが要求を送る URL。 */
      url,
      /** API クライアントの要求で使う HTTP メソッド。 */
      method: init?.method,
      /** 要求に付ける Authorization ヘッダーの値。 */
      authorization: new Headers(init?.headers).get('Authorization'),
      /** 要求本文の形式を示す Content-Type ヘッダーの値。 */
      contentType: new Headers(init?.headers).get('Content-Type'),
      /** 登録要求に含まれる JSON 本文。 */
      body: init?.body,
    }).should.deep.equal({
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
    fetchMock.mockImplementation(async () => Response.json({
      /** この要求または応答で扱うプロジェクト名。 */
      name: '開発'
    }, { status: HttpStatus.HTTP_STATUS_UNAUTHORIZED }))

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
    fetchMock.mockImplementation(async () => Response.json(body, { status: HttpStatus.HTTP_STATUS_CREATED }))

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
      fetchMock.mockResolvedValueOnce(Response.json(body, { status: HttpStatus.HTTP_STATUS_CREATED }))

      await tested.registerProject('開発').should.rejects.toThrow()
    },
  )

  it('プロジェクト登録APIの応答をプロジェクトへ変換します', async () => {
    fetchMock.mockImplementation(async () => Response.json({
      /** モック応答が返すプロジェクト名。 */
      name: '登録済み',
      /** 応答でプロジェクトを識別する値。 */
      id: 'registered'
    }, { status: HttpStatus.HTTP_STATUS_CREATED }))

    ;(await tested.registerProject('開発')).should.toStrictEqual(new Project('登録済み', 'registered'))
  })
})
