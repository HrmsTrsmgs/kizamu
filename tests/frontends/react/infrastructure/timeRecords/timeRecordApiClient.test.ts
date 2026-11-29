import { constants as HttpStatus } from 'node:http2'
import { TimeRecord } from 'kizamu-domain-typescript'
import { afterEach, beforeEach, describe, it, vi, type Mock } from 'vitest'
import { AuthenticationRequiredError } from '../../../../../src/frontends/react/src/presentation/authentication/authenticationRequiredError'
import { createTimeRecordApiClient } from '../../../../../src/frontends/react/src/infrastructure/timeRecords/timeRecordApiClient'
import type { TimeRecordGateway } from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecordGateway'
import { Temporal } from 'temporal-polyfill'

const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
const 次の記録ID = '019cdeac-b600-7000-8000-000000000002'
const 開始時刻 = '2026-08-01T09:00:00Z'
const 終了時刻 = '2026-08-01T10:30:00Z'
const 記録中の応答 = { id: 記録ID, startedAt: 開始時刻, endedAt: null }
const 終了済みの応答 = { id: 記録ID, startedAt: 開始時刻, endedAt: 終了時刻 }
const 終了時刻のない応答 = { id: 記録ID, startedAt: 開始時刻 }
const 記録中の記録 = TimeRecord.start(記録ID, Temporal.Instant.from(開始時刻))
const tested = createTimeRecordApiClient('id-token')

type TimeRecordRequestCase = {
  name: string
  operation: (service: TimeRecordGateway) => Promise<unknown>
  path: string
  method: string
  response: unknown
}

const 記録APIの操作: readonly TimeRecordRequestCase[] = [
  {
    name: '記録一覧の取得',
    operation: service => service.getTimeRecords(),
    path: '/api/time-records',
    method: 'GET',
    response: [記録中の応答],
  },
  {
    name: '記録の開始',
    operation: service => service.startTimeRecord(),
    path: '/api/time-records/start',
    method: 'POST',
    response: 記録中の応答,
  },
  {
    name: '記録の終了',
    operation: service => service.endTimeRecord(記録中の記録),
    path: `/api/time-records/${記録ID}/end`,
    method: 'POST',
    response: 終了済みの応答,
  },
]

describe('timeRecordApiClient', () => {
  let fetchMock: Mock<typeof fetch>

  beforeEach(() => {
    fetchMock = vi.fn<typeof fetch>()
    vi.stubGlobal('fetch', fetchMock)
  })

  afterEach(() => {
    vi.unstubAllGlobals()
  })

  describe.each(記録APIの操作)('$name', ({ operation, path, method, response }) => {
    it('操作に対応するURLとHTTPメソッドでBearer形式のIDトークンを送ります', async () => {
      fetchMock.mockImplementation(async () => Response.json(response))

      await operation(tested)

      fetchMock.should.have.callCount(1)
      const [url, init] = fetchMock.mock.calls[0]
      ;({
        url,
        method: init?.method ?? 'GET',
        authorization: new Headers(init?.headers).get('Authorization'),
      }).should.deep.equal({ url: path, method, authorization: 'Bearer id-token' })
    })

    it('HTTP401の応答なら再ログインが必要なことを呼び出し元へ通知します', async () => {
      fetchMock.mockImplementation(async () => Response.json(response, { status: HttpStatus.HTTP_STATUS_UNAUTHORIZED }))

      await operation(tested).should.rejects.toThrow(AuthenticationRequiredError)
    })

    it.each([
      { name: 'Forbidden', status: HttpStatus.HTTP_STATUS_FORBIDDEN },
      { name: 'Internal Server Error', status: HttpStatus.HTTP_STATUS_INTERNAL_SERVER_ERROR },
    ])('応答がHTTP $nameなら本文が有効なJSONでも再ログイン以外のエラーを返します', async ({ status }) => {
      fetchMock.mockImplementation(async () => Response.json(response, { status }))

      const 操作 = operation(tested)

      await 操作.should.rejects.toThrow()
      await 操作.should.rejects.not.toThrow(AuthenticationRequiredError)
    })
  })

  it('一覧APIの応答を復元したTimeRecordの一覧として返します', async () => {
    fetchMock.mockImplementation(async () => Response.json([記録中の応答]))

    ;(await tested.getTimeRecords()).should.toStrictEqual([記録中の記録])
  })

  it('一覧APIでHTTP通信に成功してもJSONの変換に失敗した場合は呼び出し元にエラーを返します', async () => {
    fetchMock.mockImplementation(async () => Response.json([終了時刻のない応答]))

    await tested.getTimeRecords().should.rejects.toThrow()
  })

  it('開始応答の識別子と開始時刻から記録中のTimeRecordを返します', async () => {
    fetchMock.mockImplementation(async () => Response.json(記録中の応答))

    ;(await tested.startTimeRecord()).should.toStrictEqual(記録中の記録)
  })

  it('開始APIでHTTP通信に成功してもJSONの変換に失敗した場合は呼び出し元にエラーを返します', async () => {
    fetchMock.mockImplementation(async () => Response.json(終了時刻のない応答))

    await tested.startTimeRecord().should.rejects.toThrow()
  })

  it('終了応答の識別子と開始・終了時刻から終了済みのTimeRecordを返します', async () => {
    fetchMock.mockImplementation(async () => Response.json(終了済みの応答))

    ;(await tested.endTimeRecord(記録中の記録)).should.toStrictEqual(記録中の記録.end(Temporal.Instant.from(終了時刻)))
  })

  it('終了要求が成功しても応答の記録IDが指定と異なる場合は、呼び出し元にエラーを返します', async () => {
    fetchMock.mockImplementation(async () => Response.json({ ...終了済みの応答, id: 次の記録ID }))

    await tested.endTimeRecord(記録中の記録).should.rejects.toThrow()
  })

  it('終了要求が成功しても応答の終了時刻がnullなら呼び出し元にエラーを返します', async () => {
    fetchMock.mockImplementation(async () => Response.json(記録中の応答))

    await tested.endTimeRecord(記録中の記録).should.rejects.toThrow()
  })
})
