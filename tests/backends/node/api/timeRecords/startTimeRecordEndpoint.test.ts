import { constants as HttpStatus } from 'node:http2'
import { test } from 'vitest'
import { 同一オリジンを示さないヘッダー値 } from '../authentication/endpointAuthenticationTestSupport.js'
import {
  postFromSameOrigin, postWithFetchSite, postWithoutAuthorization,
  setupTimeRecordEndpointTests, 記録ID, 開始時刻のJSON, type TimeRecordResponse,
} from './timeRecordEndpointTestSupport.js'

/** 時計とID発行を固定し、開始時のJSONと保存内容を確認するHTTPテスト環境。 */
const api = setupTimeRecordEndpointTests()

test('同一オリジンを示さず認証情報もない開始要求には HTTP Forbidden が返されます', async () => {
  /** オリジン情報と資格情報を両方省いた要求に対する応答。 */
  const response = await api.app.inject({ method: 'POST', url: '/api/time-records/start' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
})

test('未認証の利用者が記録の開始を要求すると HTTP Unauthorized が返り、認証済み利用者の保存先は空のままです', async () => {
  /** 同一オリジンの要求から認証情報だけを省いたときの応答。 */
  const response = await postWithoutAuthorization(api.app, '/api/time-records/start')

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
  ;(await api.repository().all()).should.toStrictEqual([])
})

test('記録の開始要求には HTTP Created と発行済みの識別子・開始時刻・nullの終了時刻を含むJSONが返されます', async () => {
  /** 有効な開始要求に割り当てられた識別子と開始時刻を含む応答。 */
  const response = await postFromSameOrigin(api.app, '/api/time-records/start')

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
  response.json<TimeRecordResponse>().should.deep.equal({
    /** 時間記録の識別子。 */
    id: 記録ID,
    /** この記録の開始時刻を表す応答項目。 */
    startedAt: 開始時刻のJSON,
    /** この記録の終了時刻。記録中は null。 */
    endedAt: null,
  })
})

test.each(同一オリジンを示さないヘッダー値)(
  'Sec-Fetch-Siteが同一オリジンを示さない開始要求（%s）には HTTP Forbidden が返り、保存先は空のままです',
  /** @param secFetchSite 要求元のサイト関係を表す Sec-Fetch-Site ヘッダーの値。 */
  async (secFetchSite) => {
    /** 同一オリジンを示さない値またはヘッダー省略時の開始応答。 */
    const response = await postWithFetchSite(api.app, '/api/time-records/start', secFetchSite)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
    api.verifyToken.should.not.toHaveBeenCalled()
    ;(await api.repository().all()).should.toStrictEqual([])
  },
)
