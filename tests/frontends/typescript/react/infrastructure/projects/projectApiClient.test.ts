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

  // 76-プロジェクト応答-07 正常要素の後でidが欠落した一覧全体を拒否する対応時に解除します。
  it.skip('一覧の要素にidがないとプロジェクト一覧全体の取得に失敗します', async () => {
    arrangeInvalidProjectInList({ name: '調査' })

    await tested.getProjects().should.rejects.not.toThrow(AuthenticationRequiredError)
  })

  // 76-プロジェクト応答-08 正常要素の後でidがnullの一覧全体を拒否する対応時に解除します。
  it.skip('一覧の要素のidがnullだとプロジェクト一覧全体の取得に失敗します', async () => {
    arrangeInvalidProjectInList({ name: '調査', id: null })

    await tested.getProjects().should.rejects.not.toThrow(AuthenticationRequiredError)
  })

  // 76-プロジェクト応答-09 正常要素の後でidが数値の一覧全体を拒否する対応時に解除します。
  it.skip('一覧の要素のidが数値だとプロジェクト一覧全体の取得に失敗します', async () => {
    arrangeInvalidProjectInList({ name: '調査', id: 123 })

    await tested.getProjects().should.rejects.not.toThrow(AuthenticationRequiredError)
  })

  // 76-プロジェクト応答-10 正常要素の後でnameが欠落した一覧全体を拒否する対応時に解除します。
  it.skip('一覧の要素にnameがないとプロジェクト一覧全体の取得に失敗します', async () => {
    arrangeInvalidProjectInList({ id: 'research' })

    await tested.getProjects().should.rejects.not.toThrow(AuthenticationRequiredError)
  })

  // 76-プロジェクト応答-11 正常要素の後でnameがnullの一覧全体を拒否する対応時に解除します。
  it.skip('一覧の要素のnameがnullだとプロジェクト一覧全体の取得に失敗します', async () => {
    arrangeInvalidProjectInList({ id: 'research', name: null })

    await tested.getProjects().should.rejects.not.toThrow(AuthenticationRequiredError)
  })

  // 76-プロジェクト応答-12 正常要素の後でnameが数値の一覧全体を拒否する対応時に解除します。
  it.skip('一覧の要素のnameが数値だとプロジェクト一覧全体の取得に失敗します', async () => {
    arrangeInvalidProjectInList({ id: 'research', name: 123 })

    await tested.getProjects().should.rejects.not.toThrow(AuthenticationRequiredError)
  })

  /**
   * 正常なプロジェクトの後に指定の不正な要素がある一覧応答を用意します。
   * @param invalidProject 一覧の二つ目に置く不正なプロジェクトのJSON値。
   */
  function arrangeInvalidProjectInList(invalidProject: unknown) {
    http.arrangeNextJsonResponse([{ name: '開発', id: 'development' }, invalidProject])
  }

  it('プロジェクト登録APIの応答をプロジェクトへ変換します', async () => {
    ;(await tested.registerProject('開発')).should.toStrictEqual(new Project('登録済み', 'registered'))
  })
})
