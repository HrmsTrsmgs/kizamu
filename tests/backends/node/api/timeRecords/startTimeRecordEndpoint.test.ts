import { constants as HttpStatus } from 'node:http2'
import { test } from 'vitest'
import {
  postFromSameOrigin, postWithFetchSite, postWithoutAuthorization, getTimeRecordsResponse,
  setupTimeRecordEndpointTests, 同一オリジンを示さないヘッダー値, 開始時刻, type TimeRecordResponse,
} from './timeRecordEndpointTestSupport.js'

const api = setupTimeRecordEndpointTests()

test('同一オリジンを示さず認証情報もない開始要求には HTTP Forbidden が返されます', async () => {
  const response = await api.app.inject({ method: 'POST', url: '/api/time-records/start' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
})

test('未認証の利用者が記録の開始を要求すると HTTP Unauthorized が返り、認証済み利用者の一覧は空のままです', async () => {
  const response = await postWithoutAuthorization(api.app, '/api/time-records/start')

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
  const listResponse = await getTimeRecordsResponse(api.app)
  listResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  const records = listResponse.json<TimeRecordResponse[]>()
  records.should.deep.equal([])
})

test('記録を開始すると、空でないGUIDとサーバーの現在時刻を持ち、終了時刻はnullの記録が HTTP Created で返されます', async () => {
  const response = await postFromSameOrigin(api.app, '/api/time-records/start')

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
  const startedRecord = response.json<TimeRecordResponse>()
  startedRecord.id.should.match(/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i)
  startedRecord.id.should.not.equal('00000000-0000-0000-0000-000000000000')
  startedRecord.startedAt.should.equal(開始時刻.toISOString())
  startedRecord.should.have.property('endedAt', null)
})

test.each(同一オリジンを示さないヘッダー値)(
  'Sec-Fetch-Siteが同一オリジンを示さない開始要求（%s）には HTTP Forbidden が返り、一覧は空のままです',
  async (secFetchSite) => {
    const response = await postWithFetchSite(api.app, '/api/time-records/start', secFetchSite)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
    const listResponse = await getTimeRecordsResponse(api.app)
    listResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    const records = listResponse.json<TimeRecordResponse[]>()
    records.should.deep.equal([])
  },
)
