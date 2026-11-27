import { constants as HttpStatus } from 'node:http2'
import { beforeEach, describe, test, vi } from 'vitest'
import { InMemoryTimeRecordRepository } from '../../../../../src/backends/node/infrastructure/timeRecords/inMemoryTimeRecordRepository.js'
import {
  authorization, postFromSameOrigin, postWithFetchSite,
  prepareStartedRecord, prepareStartedRecordAndAdvanceClock, getTimeRecordsResponse, setupTimeRecordEndpointTests,
  同一オリジンを示さないヘッダー値, 終了時刻, type TimeRecordResponse,
} from './timeRecordEndpointTestSupport.js'

const api = setupTimeRecordEndpointTests()

describe('記録を開始して終了時刻まで進めたとき', () => {
  let startedRecord: TimeRecordResponse

  beforeEach(async () => {
    startedRecord = await prepareStartedRecordAndAdvanceClock(api.app, 終了時刻)
  })

  test.each([
    { condition: '認証情報なし', createAuthorizationHeaders: () => ({}) },
    {
      condition: '期限切れの認証情報',
      createAuthorizationHeaders: () => ({ authorization: authorization('google-user', -3600) }),
    },
  ])(
    '$conditionで記録の終了を要求すると HTTP Unauthorized が返り、所有者の一覧には終了時刻が未設定の元の記録が残ります',
    async ({ createAuthorizationHeaders }) => {
      const response = await api.app.inject({
        method: 'POST',
        url: `/api/time-records/${startedRecord.id}/end`,
        headers: { 'sec-fetch-site': 'same-origin', ...createAuthorizationHeaders() },
      })

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
      const listResponse = await getTimeRecordsResponse(api.app)
      listResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
      const records = listResponse.json<TimeRecordResponse[]>()
      records.should.deep.equal([startedRecord])
      records[0].should.have.property('endedAt', null)
    },
  )

  test('記録を終了すると、元の識別子と開始時刻が保たれ、サーバーの現在時刻が終了時刻として返されます', async () => {
    const response = await postFromSameOrigin(api.app, `/api/time-records/${startedRecord.id}/end`)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    const endedRecord = response.json<TimeRecordResponse>()
    endedRecord.id.should.equal(startedRecord.id)
    endedRecord.startedAt.should.equal(startedRecord.startedAt)
    endedRecord.should.have.property('endedAt', 終了時刻.toISOString())
  })

  test('終了済みの記録の終了を再び要求すると HTTP Conflict が返り保存済みの記録は変わりません', async () => {
    const 別の記録 = await prepareStartedRecord(api.app)
    const endResponse = await postFromSameOrigin(api.app, `/api/time-records/${startedRecord.id}/end`)
    endResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)

    const 再終了時刻 = new Date('2026-08-01T11:00:00.000Z')
    vi.setSystemTime(再終了時刻)
    const response = await postFromSameOrigin(api.app, `/api/time-records/${startedRecord.id}/end`)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CONFLICT)
    const listResponse = await getTimeRecordsResponse(api.app)
    listResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    listResponse.json<TimeRecordResponse[]>().should.deep.equal([
      { ...startedRecord, endedAt: 終了時刻.toISOString() }, 別の記録,
    ])
  })

  test.each(同一オリジンを示さないヘッダー値)(
    'Sec-Fetch-Siteが同一オリジンを示さない終了要求（%s）には HTTP Forbidden が返り、一覧の記録は開始時のままです',
    async (secFetchSite) => {
      const response = await postWithFetchSite(api.app, `/api/time-records/${startedRecord.id}/end`, secFetchSite)

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
      const listResponse = await getTimeRecordsResponse(api.app)
      listResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
      listResponse.json<TimeRecordResponse[]>().should.deep.equal([startedRecord])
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
    const listResponse = await getTimeRecordsResponse(api.app, 'first-user')
    listResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    listResponse.json<TimeRecordResponse[]>().should.deep.equal([startedRecord])
  })
})

test('所有者が保存先にない記録の終了を要求すると HTTP Not Found が返り元の記録は変わりません', async () => {
  const startedRecord = await prepareStartedRecord(api.app)
  const 不在の記録ID = '00000000-0000-0000-0000-000000000000'

  const response = await postFromSameOrigin(api.app, `/api/time-records/${不在の記録ID}/end`)

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
  const listResponse = await getTimeRecordsResponse(api.app)
  listResponse.json<TimeRecordResponse[]>().should.deep.equal([startedRecord])
})

test('終了時の予期しない保存障害は状態の衝突ではなく HTTP Internal Server Error になります', async () => {
  const startedRecord = await prepareStartedRecord(api.app)
  const 保存障害 = vi.spyOn(InMemoryTimeRecordRepository.prototype, 'update')
    .mockImplementationOnce(() => { throw new Error('storage failure') })

  try {
    const response = await postFromSameOrigin(api.app, `/api/time-records/${startedRecord.id}/end`)
    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_INTERNAL_SERVER_ERROR)
  } finally {
    保存障害.mockRestore()
  }
})
