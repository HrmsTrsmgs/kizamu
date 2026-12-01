import { constants as HttpStatus } from 'node:http2'
import { Project } from 'kizamu-domain-typescript'
import { afterEach, beforeEach, describe, it, vi, type Mock } from 'vitest'
import { AuthenticationRequiredError } from '../../../../../src/frontends/react/src/presentation/authentication/authenticationRequiredError'
import { createProjectApiClient } from '../../../../../src/frontends/react/src/infrastructure/projects/projectApiClient'

describe('projectApiClient', () => {
  const tested = createProjectApiClient('id-token')
  let fetchMock: Mock<typeof fetch>

  beforeEach(() => {
    fetchMock = vi.fn<typeof fetch>()
    vi.stubGlobal('fetch', fetchMock)
    fetchMock.mockImplementation(async () => Response.json({ name: '開発', id: 'development' }, { status: HttpStatus.HTTP_STATUS_CREATED }))
  })

  afterEach(() => vi.unstubAllGlobals())

  it('プロジェクト登録APIが返した識別子をモデルから取得できます', async () => {
    fetchMock.mockResolvedValueOnce(Response.json({ name: '開発', id: 'development' }, { status: HttpStatus.HTTP_STATUS_CREATED }))

    const project = await tested.registerProject('開発')

    project.should.have.property('id', 'development')
  })

  it('プロジェクト一覧APIへ認証情報を送ります', async () => {
    fetchMock.mockResolvedValueOnce(Response.json([]))

    await tested.getProjects()

    fetchMock.should.have.callCount(1)
    const [url, init] = fetchMock.mock.calls[0]
    ;({ url, method: init?.method ?? 'GET', authorization: new Headers(init?.headers).get('Authorization') })
      .should.deep.equal({ url: '/api/projects', method: 'GET', authorization: 'Bearer id-token' })
  })

  it('プロジェクト一覧APIが返した名前と識別子を持つプロジェクトを応答順に取得できます', async () => {
    fetchMock.mockResolvedValueOnce(Response.json([{ name: '開発', id: 'development' }, { name: '調査', id: 'research' }]))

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

  it.each([{ body: null }, { body: {} }, { body: [{ name: 1 }] }, { body: [{}] }])('プロジェクト一覧APIの応答が一覧でないか要素が不正なときはエラーを返します ($body)', async ({ body }) => {
    fetchMock.mockResolvedValueOnce(Response.json(body))

    await tested.getProjects().should.rejects.toThrow()
  })

  it('プロジェクト登録APIへ名前をJSONで送ります', async () => {
    await tested.registerProject('開発')

    fetchMock.should.have.callCount(1)
    const [url, init] = fetchMock.mock.calls[0]
    ;({
      url,
      method: init?.method,
      authorization: new Headers(init?.headers).get('Authorization'),
      contentType: new Headers(init?.headers).get('Content-Type'),
      body: init?.body,
    }).should.deep.equal({
      url: '/api/projects',
      method: 'POST',
      authorization: 'Bearer id-token',
      contentType: 'application/json',
      body: JSON.stringify({ name: '開発' }),
    })
  })

  it('プロジェクト登録APIが認証を拒否すると再ログインが必要なことを通知します', async () => {
    fetchMock.mockImplementation(async () => Response.json({ name: '開発' }, { status: HttpStatus.HTTP_STATUS_UNAUTHORIZED }))

    await tested.registerProject('開発').should.rejects.toThrow(AuthenticationRequiredError)
  })

  it.each([null, '開発', { id: 'development' }, { name: 1, id: 'development' }])('プロジェクト登録APIの応答がプロジェクトでないとエラーを返します (%j)', async body => {
    fetchMock.mockImplementation(async () => Response.json(body, { status: HttpStatus.HTTP_STATUS_CREATED }))

    await tested.registerProject('開発').should.rejects.toThrow()
  })

  it.each([{ name: '開発' }, { name: '開発', id: null }, { name: '開発', id: 123 }])(
    'プロジェクト登録APIの応答に文字列の識別子がないとエラーを返します (%j)',
    async body => {
      fetchMock.mockResolvedValueOnce(Response.json(body, { status: HttpStatus.HTTP_STATUS_CREATED }))

      await tested.registerProject('開発').should.rejects.toThrow()
    },
  )

  it('プロジェクト登録APIの応答をプロジェクトへ変換します', async () => {
    fetchMock.mockImplementation(async () => Response.json({ name: '登録済み', id: 'registered' }, { status: HttpStatus.HTTP_STATUS_CREATED }))

    ;(await tested.registerProject('開発')).should.toStrictEqual(new Project('登録済み', 'registered'))
  })
})
