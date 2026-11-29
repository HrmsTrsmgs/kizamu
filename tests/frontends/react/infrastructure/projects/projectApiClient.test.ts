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
    fetchMock.mockImplementation(async () => Response.json({ name: '開発' }, { status: HttpStatus.HTTP_STATUS_CREATED }))
  })

  afterEach(() => vi.unstubAllGlobals())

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

  it.each([null, '開発', {}, { name: 1 }])('プロジェクト登録APIの応答がプロジェクトでないとエラーを返します (%j)', async body => {
    fetchMock.mockImplementation(async () => Response.json(body, { status: HttpStatus.HTTP_STATUS_CREATED }))

    await tested.registerProject('開発').should.rejects.toThrow()
  })

  it('プロジェクト登録APIの応答をプロジェクトへ変換します', async () => {
    fetchMock.mockImplementation(async () => Response.json({ name: '登録済み' }, { status: HttpStatus.HTTP_STATUS_CREATED }))

    ;(await tested.registerProject('開発')).should.toStrictEqual(new Project('登録済み'))
  })
})
