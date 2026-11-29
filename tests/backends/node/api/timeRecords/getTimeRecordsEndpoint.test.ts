import { constants as HttpStatus } from 'node:http2'
import { beforeEach, describe, test } from 'vitest'
import {
  authorization, createTestApp, postFromSameOrigin, prepareStartedRecord, prepareStartedRecordAndAdvanceClock, getTimeRecordsResponse,
  setupTimeRecordEndpointTests, 終了時刻, type TimeRecordResponse,
} from './timeRecordEndpointTestSupport.js'

const api = setupTimeRecordEndpointTests()

test('有効なBearer認証の方式名が小文字でも記録一覧を取得できます', async () => {
  const response = await api.app.inject({
    method: 'GET',
    url: '/api/time-records',
    headers: { authorization: authorization().replace('Bearer ', 'bearer ') },
  })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
})

test('公開鍵の配信元が HTTP Unauthorized を返すと記録一覧の取得要求には HTTP Internal Server Error が返されます', async () => {
  api.fetchPublicKeys.mockResolvedValueOnce(new Response(null, { status: HttpStatus.HTTP_STATUS_UNAUTHORIZED }))

  const response = await api.app.inject({
    method: 'GET',
    url: '/api/time-records',
    headers: { authorization: 'Bearer placeholder' },
  })

  api.fetchPublicKeys.should.toHaveBeenCalled()
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_INTERNAL_SERVER_ERROR)
})

test('認証情報のない記録一覧の取得要求には HTTP Unauthorized が返されます', async () => {
  const response = await api.app.inject({ method: 'GET', url: '/api/time-records' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
})

test('末尾にスラッシュがある記録一覧の取得要求には HTTP Not Found が返されます', async () => {
  const response = await api.app.inject({ method: 'GET', url: '/api/time-records/' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
})

describe('記録を開始して終了時刻まで進めたとき', () => {
  let startedRecord: TimeRecordResponse

  beforeEach(async () => {
    startedRecord = await prepareStartedRecordAndAdvanceClock(api.app, 終了時刻)
  })

  test('二件の記録を開始すると異なる識別子が発行され、一覧には開始順で両方が返されます', async () => {
    const secondRecord = await prepareStartedRecord(api.app)

    const listResponse = await getTimeRecordsResponse(api.app)
    listResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    const records = listResponse.json<TimeRecordResponse[]>()

    secondRecord.id.should.not.equal(startedRecord.id)
    records.should.deep.equal([startedRecord, secondRecord])
  })

  test('記録を終了した後に一覧を取得するとその記録の終了時刻が反映されます', async () => {
    await prepareEndedRecord(api.app, startedRecord.id)

    const listResponse = await getTimeRecordsResponse(api.app)
    listResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    listResponse.json<TimeRecordResponse[]>().should.deep.equal([{ ...startedRecord, endedAt: 終了時刻.toISOString() }])
  })
})

test('二人がそれぞれ記録を開始すると、各利用者の一覧には本人の記録だけが含まれます', async () => {
  const firstRecord = await prepareStartedRecord(api.app, 'first-user')
  const secondRecord = await prepareStartedRecord(api.app, 'second-user')
  const firstListResponse = await getTimeRecordsResponse(api.app, 'first-user')
  firstListResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  const firstRecords = firstListResponse.json<TimeRecordResponse[]>()
  const secondListResponse = await getTimeRecordsResponse(api.app, 'second-user')
  secondListResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  const secondRecords = secondListResponse.json<TimeRecordResponse[]>()
  firstRecords.should.deep.equal([firstRecord])
  secondRecords.should.deep.equal([secondRecord])
})

test('まだ記録を開始していない利用者が一覧を取得すると空の配列が返されます', async () => {
  const listResponse = await getTimeRecordsResponse(api.app)
  listResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  listResponse.json<TimeRecordResponse[]>().should.deep.equal([])
})

test('同じ利用者でも、別に起動したアプリの一覧には元のアプリで開始した記録は含まれません', async () => {
  await prepareStartedRecord(api.app)
  const independentApp = createTestApp()
  try {
    const listResponse = await getTimeRecordsResponse(independentApp)
    listResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    listResponse.json<TimeRecordResponse[]>().should.deep.equal([])
  } finally {
    await independentApp.close()
  }
})

async function prepareEndedRecord(app: ReturnType<typeof createTestApp>, recordId: string): Promise<void> {
  const response = await postFromSameOrigin(app, `/api/time-records/${recordId}/end`)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
}
