import { constants as HttpStatus } from 'node:http2'
import { TimeRecord } from 'kizamu-domain-typescript'
import { test } from 'vitest'
import {
  authorization, getTimeRecordsResponse, setupTimeRecordEndpointTests,
  記録ID, 別の記録ID, 開始時刻, 開始時刻のJSON, 終了時刻, 終了時刻のJSON, type TimeRecordResponse,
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

test('認証の検証処理に障害が起きると記録一覧の取得要求には HTTP Internal Server Error が返されます', async () => {
  api.verifyToken.mockRejectedValueOnce(new Error('verification service failure'))

  const response = await getTimeRecordsResponse(api.app)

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

test('二件の記録が保存済みなら、記録中と終了済みの記録を保存順のJSON配列で返します', async () => {
  const 最初の記録 = TimeRecord.start(記録ID, 終了時刻)
  const 次の記録 = new TimeRecord(別の記録ID, 開始時刻, 終了時刻)
  api.repository().add(最初の記録)
  api.repository().add(次の記録)

  const response = await getTimeRecordsResponse(api.app)

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json<TimeRecordResponse[]>().should.deep.equal([
    { id: 最初の記録.id, startedAt: 終了時刻のJSON, endedAt: null },
    { id: 次の記録.id, startedAt: 開始時刻のJSON, endedAt: 終了時刻のJSON },
  ])
})

test('記録が保存済みの二人が一覧を要求すると各自の記録だけがJSON配列で返ります', async () => {
  api.repository('first-user').add(TimeRecord.start(記録ID, 開始時刻))
  api.repository('second-user').add(TimeRecord.start(別の記録ID, 終了時刻))

  const firstResponse = await getTimeRecordsResponse(api.app, 'first-user')
  const secondResponse = await getTimeRecordsResponse(api.app, 'second-user')

  firstResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  secondResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  firstResponse.json<TimeRecordResponse[]>().should.deep.equal([
    { id: 記録ID, startedAt: 開始時刻のJSON, endedAt: null },
  ])
  secondResponse.json<TimeRecordResponse[]>().should.deep.equal([
    { id: 別の記録ID, startedAt: 終了時刻のJSON, endedAt: null },
  ])
})

test('まだ記録を保存していない利用者が一覧を取得すると空のJSON配列が返されます', async () => {
  const response = await getTimeRecordsResponse(api.app)

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json<TimeRecordResponse[]>().should.deep.equal([])
})
