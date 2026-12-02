import { constants as HttpStatus } from 'node:http2'
import { afterEach, beforeEach, describe, it, vi, type Mock } from 'vitest'
import { healthApiClient } from '../../../../../src/frontends/react/src/infrastructure/health/healthApiClient'

/** HTTP 応答を接続状態へ変換する製品のクライアント。 */
const tested = healthApiClient

describe('healthApiClient', () => {
  /** 各ケースで正常性確認 API の応答を指定する通信モック。 */
  let fetchMock: Mock<typeof fetch>

  beforeEach(() => {
    fetchMock = vi.fn<typeof fetch>(async () => Response.json({
      /** API が稼働していることを示す応答の状態値。 */
      status: 'ok'
    }))
    vi.stubGlobal('fetch', fetchMock)
  })

  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('サーバーの接続確認では /api/health に要求を一度送ります', async () => {
    await tested.checkHealth()

    fetchMock.should.have.been.calledOnceWith('/api/health')
  })

  it('接続確認のJSON応答でstatusがokならtrueを返します', async () => {
    /** HTTP と JSON の状態値がともに正常な場合の判定。 */
    const isHealthy = await tested.checkHealth()
    isHealthy.should.equal(true)
  })

  it('接続確認APIが HTTP Service Unavailable を返すと、接続確認の結果はfalseです', async () => {
    fetchMock.mockImplementation(async () => new Response(null, { status: HttpStatus.HTTP_STATUS_SERVICE_UNAVAILABLE }))

    /** サーバーが利用不可を返した場合の判定。 */
    const isHealthy = await tested.checkHealth()
    isHealthy.should.equal(false)
  })

  it.each(['ok', null, {}, {
    /** 接続確認の応答として受理されない数値の状態値。 */
    status: 1
  }])('接続確認APIのJSON応答が %j なら、接続確認の結果はfalseです', /** @param body 応答の形式を検査する前の JSON 値。 */ async body => {
    fetchMock.mockImplementation(async () => Response.json(body))

    /** 成功応答でも正常な状態値を読み取れなかった場合の判定。 */
    const isHealthy = await tested.checkHealth()
    isHealthy.should.equal(false)
  })
})
