import { afterEach, beforeEach, vi, type Mock } from 'vitest'

/**
 * 各ケースで独立した通信の代役を準備し、テスト後に元のfetchへ戻します。
 * @param defaultResponse 通信の既定応答。要求のたびに新しいResponseを返す処理を指定できます。
 */
export function setupFetchMock(defaultResponse?: () => Response) {
  /** 各ケースでネットワークへの要求を観測するモック。 */
  let request: Mock<typeof fetch>

  beforeEach(() => {
    request = defaultResponse ? vi.fn<typeof fetch>(async () => defaultResponse()) : vi.fn<typeof fetch>()
    vi.stubGlobal('fetch', request)
  })

  afterEach(() => vi.unstubAllGlobals())

  return {
    /** 現在のケースの要求履歴とモックを返します。 */
    get request() { return request },

    /** 次の要求だけに指定された応答を返します。 */
    arrangeNextResponse(response: Response) {
      request.mockResolvedValueOnce(response)
    },

    /** 次の要求だけに指定されたJSONとHTTP状態を返します。 */
    arrangeNextJsonResponse(body: unknown, status?: number) {
      request.mockResolvedValueOnce(Response.json(body, { status }))
    },

    /** 通信のたびに指定した本文とHTTP状態で新しい応答を返します。 */
    arrangeResponse(body: BodyInit | null, status?: number) {
      request.mockImplementation(async () => new Response(body, { status }))
    },

    /** 通信のたびに指定したJSONとHTTP状態で新しい応答を返します。 */
    arrangeJsonResponse(body: unknown, status?: number) {
      request.mockImplementation(async () => Response.json(body, { status }))
    },
  }
}
