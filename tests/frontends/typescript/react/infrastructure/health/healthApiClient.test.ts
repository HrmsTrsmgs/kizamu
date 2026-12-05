import { constants as HttpStatus } from 'node:http2'
import { describe, it } from 'vitest'
import { setupFetchMock } from '../fetchMock'
import { healthApiClient } from '../../../../../../src/frontends/typescript/react/src/infrastructure/health/healthApiClient'

/** HTTP 応答を接続状態へ変換する製品のクライアント。 */
const tested = healthApiClient

describe('healthApiClient', () => {
  /** 既定では正常性確認APIが状態okを返す通信の代役。 */
  const http = setupFetchMock(() => Response.json({ status: 'ok' }))

  it('サーバーの接続確認では /api/health に要求を一度送ります', async () => {
    await tested.checkHealth()

    http.request.should.have.been.calledOnceWith('/api/health')
  })

  it('接続確認のJSON応答でstatusがokならtrueを返します', async () => {
    /** HTTP と JSON の状態値がともに正常な場合の判定。 */
    const isHealthy = await tested.checkHealth()
    isHealthy.should.equal(true)
  })

  it('接続確認APIが HTTP Service Unavailable を返すと、接続確認の結果はfalseです', async () => {
    http.arrangeResponse(null, HttpStatus.HTTP_STATUS_SERVICE_UNAVAILABLE)

    /** サーバーが利用不可を返した場合の判定。 */
    const isHealthy = await tested.checkHealth()
    isHealthy.should.equal(false)
  })

  it.each(['ok', null, {}, {
    /** 接続確認の応答として受理されない数値の状態値。 */
    status: 1
  }])('接続確認APIのJSON応答が %j なら、接続確認の結果はfalseです', /** @param body 応答の形式を検査する前の JSON 値。 */ async body => {
    http.arrangeJsonResponse(body)

    /** 成功応答でも正常な状態値を読み取れなかった場合の判定。 */
    const isHealthy = await tested.checkHealth()
    isHealthy.should.equal(false)
  })
})
