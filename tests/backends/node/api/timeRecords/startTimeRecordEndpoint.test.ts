import { constants as HttpStatus } from 'node:http2'
import { test } from 'vitest'
import {
  postFromSameOrigin, postWithFetchSite, postWithoutAuthorization,
  setupTimeRecordEndpointTests, 同一オリジンを示さないヘッダー値, 記録ID, 開始時刻のJSON, type TimeRecordResponse,
} from './timeRecordEndpointTestSupport.js'

const api = setupTimeRecordEndpointTests()

test('同一オリジンを示さず認証情報もない開始要求には HTTP Forbidden が返されます', async () => {
  const response = await api.app.inject({ method: 'POST', url: '/api/time-records/start' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
})

test('未認証の利用者が記録の開始を要求すると HTTP Unauthorized が返り、認証済み利用者の保存先は空のままです', async () => {
  const response = await postWithoutAuthorization(api.app, '/api/time-records/start')

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
  api.repository().all().should.toStrictEqual([])
})

test('記録の開始要求には HTTP Created と発行済みの識別子・開始時刻・nullの終了時刻を含むJSONが返されます', async () => {
  const response = await postFromSameOrigin(api.app, '/api/time-records/start')

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
  response.json<TimeRecordResponse>().should.deep.equal({
    id: 記録ID, startedAt: 開始時刻のJSON, endedAt: null,
  })
})

test.each(同一オリジンを示さないヘッダー値)(
  'Sec-Fetch-Siteが同一オリジンを示さない開始要求（%s）には HTTP Forbidden が返り、保存先は空のままです',
  async (secFetchSite) => {
    const response = await postWithFetchSite(api.app, '/api/time-records/start', secFetchSite)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
    api.repository().all().should.toStrictEqual([])
  },
)
