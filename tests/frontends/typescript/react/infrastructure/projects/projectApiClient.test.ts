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

  it('認証付きの本人情報取得APIから本人の全プロジェクトを識別子と名前で復元できます', async () => {
    http.arrangeNextJsonResponse({
      projects: [
        { id: 'development', name: '開発' },
        { id: 'research', name: '調査' },
      ],
    })

    /** 本人情報の応答から復元されたプロジェクトの一覧。 */
    const projects = await tested.getProjects()

    http.request.should.have.callCount(1)
    readFetchRequest(http.request.mock.calls[0]).should.include({
      url: '/api/me',
      method: 'GET',
      authorization: 'Bearer id-token',
    })
    projects.should.toStrictEqual([new Project('開発', 'development'), new Project('調査', 'research')])
  })

  describe('本人情報取得APIのJSON応答のprojectsが空配列のとき', () => {
    beforeEach(() => {
      http.arrangeNextJsonResponse({ projects: [] })
    })

    it('本人情報取得APIのJSON応答のprojectsが空配列の場合も空のプロジェクト一覧を取得できます', async () => {
      /** 本人情報の応答から復元されたプロジェクトの一覧。 */
      const projects = await tested.getProjects()

      http.request.should.have.callCount(1)
      readFetchRequest(http.request.mock.calls[0]).should.include({
        /** API クライアントが要求を送る URL。 */
        url: '/api/me',
        /** API クライアントの要求で使う HTTP メソッド。 */
        method: 'GET',
        /** 要求に付ける Authorization ヘッダーの値。 */
        authorization: 'Bearer id-token',
      })
      projects.should.toStrictEqual([])
    })

    it('本人情報取得APIへ認証情報を送ります', async () => {
      await tested.getProjects()

      http.request.should.have.callCount(1)
      readFetchRequest(http.request.mock.calls[0]).should.include({
        /** API クライアントが要求を送る URL。 */
        url: '/api/me',
        /** API クライアントの要求で使う HTTP メソッド。 */
        method: 'GET',
        /** 要求に付ける Authorization ヘッダーの値。 */
        authorization: 'Bearer id-token'
      })
    })

    it('空のprojects配列から空の一覧を取得できます', async () => {
      ;(await tested.getProjects()).should.toStrictEqual([])
    })
  })

  it('本人情報取得APIが返した名前と識別子を持つプロジェクトを応答順に取得できます', async () => {
    http.arrangeNextJsonResponse({ projects: [
      { name: '調査', id: 'research' },
      { name: '開発', id: 'development' },
    ] })

    ;(await tested.getProjects()).should.toStrictEqual([new Project('調査', 'research'), new Project('開発', 'development')])
  })

  it('本人情報取得APIが認証を拒否すると再ログインが必要なことを通知します', async () => {
    http.arrangeNextJsonResponse({ projects: [] }, HttpStatus.HTTP_STATUS_UNAUTHORIZED)

    await tested.getProjects().should.rejects.toThrow(AuthenticationRequiredError)
  })

  it.each([{
    /** 一覧またはその要素の形式として受理されない projects の値。 */
    body: null
  }, {
    /** 一覧またはその要素の形式として受理されない projects の値。 */
    body: {}
  }, {
    /** 一覧またはその要素の形式として受理されない projects の値。 */
    body: [{
      /** 文字列以外のプロジェクト名として拒否されるテスト値。 */
      name: 1
    }]
  }, {
    /** 一覧またはその要素の形式として受理されない projects の値。 */
    body: [{}]
  }])('本人情報取得APIのJSON応答のprojectsが一覧でないか要素が不正なときはエラーを返します ($body)', async ({ body }) => {
    http.arrangeNextJsonResponse({ projects: body })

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
})
