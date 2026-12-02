import { constants as HttpStatus } from 'node:http2'
import { afterEach, beforeEach, describe, it, vi, type Mock } from 'vitest'
import { requestAuthenticatedJson } from '../../../../../src/frontends/react/src/infrastructure/authentication/authenticatedJsonApiClient'
import { AuthenticationRequiredError } from '../../../../../src/frontends/react/src/presentation/authentication/authenticationRequiredError'

describe('requestAuthenticatedJson', () => {
  /** 実際の通信をせず認証付きJSON通信の応答を設定するモック。 */
  let fetchMock: Mock<typeof fetch>

  beforeEach(() => {
    fetchMock = vi.fn<typeof fetch>()
    vi.stubGlobal('fetch', fetchMock)
  })

  afterEach(() => vi.unstubAllGlobals())

  it('成功応答をJSONとして読み取ります', async () => {
    fetchMock.mockResolvedValueOnce(Response.json({
      /** 応答本文として返されるサンプル値。 */
      value: 'success'
    }))

    await requestAuthenticatedJson('/api/test', 'id-token').should.resolves.toStrictEqual({
      /** 応答本文として期待する値。 */
      value: 'success'
    })
  })

  it('HTTP401の応答なら本文が有効なJSONでも再ログインが必要なことを通知します', async () => {
    fetchMock.mockResolvedValueOnce(Response.json({}, { status: HttpStatus.HTTP_STATUS_UNAUTHORIZED }))

    await requestAuthenticatedJson('/api/test', 'id-token').should.rejects.toThrow(AuthenticationRequiredError)
  })

  it.each([
    {
      /** テスト結果に表示するHTTPエラーの名称。 */
      name: 'Forbidden',
      /** このケースでAPIが返すHTTPステータスコード。 */
      status: HttpStatus.HTTP_STATUS_FORBIDDEN
    },
    {
      /** テスト結果に表示するHTTPエラーの名称。 */
      name: 'Internal Server Error',
      /** このケースでAPIが返すHTTPステータスコード。 */
      status: HttpStatus.HTTP_STATUS_INTERNAL_SERVER_ERROR
    },
  ])('応答がHTTP $nameなら本文が有効なJSONでも再ログイン以外のエラーを返します', async ({ status }) => {
    fetchMock.mockResolvedValueOnce(Response.json({}, { status }))

    /** 通常のエラーとして拒否されるかを同じ要求で照合するPromise。 */
    const 操作 = requestAuthenticatedJson('/api/test', 'id-token')

    await 操作.should.rejects.toThrow()
    await 操作.should.rejects.not.toThrow(AuthenticationRequiredError)
  })

  it('成功応答の本文がJSONでない場合は呼び出し元にエラーを返します', async () => {
    fetchMock.mockResolvedValueOnce(new Response('not json'))

    await requestAuthenticatedJson('/api/test', 'id-token').should.rejects.toThrow()
  })
})
