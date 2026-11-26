import { constants as HttpStatus } from 'node:http2'
import Fastify from 'fastify'
import { beforeEach, describe, test, vi } from 'vitest'
import { registerTimeRecordEndpoints } from '../../../../../src/backends/node/api/timeRecords/timeRecordEndpoints.js'
import { TimeRecordService } from '../../../../../src/backends/node/application/timeRecordService.js'
import { timeRecordSources } from '../../../../../src/backends/node/infrastructure/timeRecords/timeRecordSources.js'
import { InMemoryTimeRecordState } from '../../../../../src/backends/node/infrastructure/timeRecords/timeRecordState.js'
import {
  authorization, createTestVerifier, postFromSameOrigin, postWithFetchSite, postWithoutAuthorization,
  prepareStartedRecord, prepareStartedRecordAndAdvanceClock, readTimeRecords, setupTimeRecordEndpointTests,
  同一オリジンを示さないヘッダー値, 終了時刻, type TimeRecordResponse,
} from './timeRecordEndpointTestSupport.js'

const api = setupTimeRecordEndpointTests()

describe('記録を開始して終了時刻まで進めたとき', () => {
  let startedRecord: TimeRecordResponse

  beforeEach(async () => {
    startedRecord = await prepareStartedRecordAndAdvanceClock(api.app, 終了時刻)
  })

  test('未認証の利用者が記録の終了を要求すると HTTP Unauthorized が返り、所有者の一覧には開始時の記録が残ります', async () => {
    const response = await postWithoutAuthorization(api.app, `/api/time-records/${startedRecord.id}/end`)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
    const records = await readTimeRecords(api.app)
    records.should.deep.equal([startedRecord])
  })

  test('期限切れの認証情報で記録の終了を要求すると HTTP Unauthorized が返り終了時刻は未設定のままです', async () => {
    const response = await api.app.inject({
      method: 'POST',
      url: `/api/time-records/${startedRecord.id}/end`,
      headers: { authorization: authorization('google-user', -3600), 'sec-fetch-site': 'same-origin' },
    })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
    const records = await readTimeRecords(api.app)
    records.should.deep.equal([startedRecord])
    records[0].should.have.property('endedAt', null)
  })

  test('記録を終了すると、元の識別子と開始時刻が保たれ、サーバーの現在時刻が終了時刻として返されます', async () => {
    const response = await postFromSameOrigin(api.app, `/api/time-records/${startedRecord.id}/end`)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    const endedRecord = response.json<TimeRecordResponse>()
    endedRecord.id.should.equal(startedRecord.id)
    endedRecord.startedAt.should.equal(startedRecord.startedAt)
    endedRecord.should.have.property('endedAt', 終了時刻.toISOString())
  })

  test.each(同一オリジンを示さないヘッダー値)(
    'Sec-Fetch-Siteが同一オリジンを示さない終了要求（%s）には HTTP Forbidden が返り、一覧の記録は開始時のままです',
    async (secFetchSite) => {
      const response = await postWithFetchSite(api.app, `/api/time-records/${startedRecord.id}/end`, secFetchSite)

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
      const records = await readTimeRecords(api.app)
      records.should.deep.equal([startedRecord])
    },
  )
})

describe('別の利用者が開始した記録があるとき', () => {
  let startedRecord: TimeRecordResponse

  beforeEach(async () => {
    startedRecord = await prepareStartedRecordAndAdvanceClock(api.app, 終了時刻, 'first-user')
  })

  test('他の利用者が記録の終了を要求すると HTTP Not Found が返り、所有者の一覧には元の記録が残ります', async () => {
    const response = await postFromSameOrigin(api.app, `/api/time-records/${startedRecord.id}/end`, 'second-user')

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
    const records = await readTimeRecords(api.app, 'first-user')
    records.should.deep.equal([startedRecord])
  })
})

test('所有者が保存先にない記録の終了を要求すると HTTP Not Found が返ります', async () => {
  const state = new InMemoryTimeRecordState()
  const endpointApp = Fastify()
  registerTimeRecordEndpoints(
    endpointApp,
    new TimeRecordService(() => state, timeRecordSources),
    createTestVerifier(),
  )

  try {
    const startedRecord = await prepareStartedRecord(endpointApp)
    vi.setSystemTime(終了時刻)
    vi.spyOn(state, 'find').mockReturnValue(undefined)

    const response = await postFromSameOrigin(endpointApp, `/api/time-records/${startedRecord.id}/end`)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
  } finally {
    await endpointApp.close()
  }
})
