import { afterEach, beforeEach, vi, type Mock } from 'vitest'

/**
 * 外部通信を行わず、各ケースで独立した要求履歴の観測と応答の設定ができます。
 * テストの定義時に呼び出し、返却したモックと設定操作は各ケースの初期化後から終了まで利用します。ケース終了後は元のfetchに戻ります。
 * @param defaultResponse 通信の既定応答。要求のたびに新しいResponseを返す処理を指定できます。
 * @returns 現在の要求履歴の参照と、個別の応答または継続する既定応答を設定する操作。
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

    /**
     * 次の通信要求だけが指定された応答を受け取るよう設定します。
     * @param response 一回限り使用するHTTP応答。
     */
    arrangeNextResponse(response: Response) {
      request.mockResolvedValueOnce(response)
    },

    /**
     * 次の通信要求だけが指定されたJSONとHTTP状態を受け取るよう設定します。
     * @param body 次の要求に返すJSONの内容。
     * @param status HTTPステータス。省略した場合は正常応答。
     */
    arrangeNextJsonResponse(body: unknown, status?: number) {
      request.mockResolvedValueOnce(Response.json(body, { status }))
    },

    /**
     * 通信要求ごとに指定の本文とHTTP状態を持つ独立した応答を受け取るよう設定します。
     * @param body 各要求で新しい応答に設定する本文。
     * @param status HTTPステータス。省略した場合は正常応答。
     */
    arrangeResponse(body: BodyInit | null, status?: number) {
      request.mockImplementation(async () => new Response(body, { status }))
    },

    /**
     * 通信要求ごとに指定のJSONとHTTP状態を持つ独立した応答を受け取るよう設定します。
     * @param body 各要求でJSONとして返す内容。
     * @param status HTTPステータス。省略した場合は正常応答。
     */
    arrangeJsonResponse(body: unknown, status?: number) {
      request.mockImplementation(async () => Response.json(body, { status }))
    },
  }
}
