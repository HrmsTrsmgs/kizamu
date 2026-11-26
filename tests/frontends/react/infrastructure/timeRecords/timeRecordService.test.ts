import { constants as HttpStatus } from 'node:http2'
import { TimeRecord } from 'kizamu-domain-typescript'
import { afterEach, beforeEach, describe, it, vi, type Mock } from 'vitest'
import { createTimeRecordService, timeRecordService } from '../../../../../src/frontends/react/src/infrastructure/timeRecords/timeRecordService'
import type { TimeRecordService } from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecordService'
import { presentedRecord, timestamp } from '../../test/timeRecords'

const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
const 次の記録ID = '019cdeac-b600-7000-8000-000000000002'
const 開始時刻 = '2026-08-01T09:00:00Z'
const 終了時刻 = '2026-08-01T10:30:00Z'
const 記録中の応答 = { id: 記録ID, startedAt: 開始時刻, endedAt: null }
const 終了済みの応答 = { id: 記録ID, startedAt: 開始時刻, endedAt: 終了時刻 }
const 記録中の記録 = TimeRecord.start(記録ID, timestamp(開始時刻).instant)
const tested = timeRecordService

type TimeRecordRequestCase = {
  name: string
  operation: (service: TimeRecordService) => Promise<unknown>
  request: readonly [path: string, init?: RequestInit]
  response: unknown
  statusErrorBody?: unknown
}

const 記録APIの操作: readonly TimeRecordRequestCase[] = [
  {
    name: '記録一覧の取得',
    operation: service => service.getTimeRecords(),
    request: ['/api/time-records'],
    response: [],
    statusErrorBody: [記録中の応答],
  },
  {
    name: '記録の開始',
    operation: service => service.startTimeRecord(),
    request: ['/api/time-records/start', { method: 'POST' }],
    response: 記録中の応答,
  },
  {
    name: '記録の終了',
    operation: service => service.endTimeRecord(記録中の記録),
    request: [`/api/time-records/${記録ID}/end`, { method: 'POST' }],
    response: 終了済みの応答,
  },
]

describe('timeRecordService', () => {
  let fetchMock: Mock<typeof fetch>

  beforeEach(() => {
    fetchMock = vi.fn<typeof fetch>()
    vi.stubGlobal('fetch', fetchMock)
  })

  afterEach(() => {
    vi.unstubAllGlobals()
  })

  describe.each(記録APIの操作)('$name', ({ operation, request, response, statusErrorBody = response }) => {
    describe('APIが成功したとき', () => {
      beforeEach(() => {
        fetchMock.mockImplementation(async () => Response.json(response))
      })

      it('IDトークンを指定しないと、操作に対応するURLとHTTPメソッドで認証ヘッダーなしの要求を送ります', async () => {
        await operation(tested)

        fetchMock.should.have.been.calledOnceWith(...request)
      })

      it('IDトークンを指定すると、同じURLとHTTPメソッドでAuthorizationヘッダーにBearer形式のトークンを送ります', async () => {
        await operation(createTimeRecordService('id-token'))

        fetchMock.should.have.callCount(1)
        const [url, init] = fetchMock.mock.calls[0]
        const [expectedUrl, expectedInit] = request
        const sentRequest = {
          url,
          method: init?.method ?? 'GET',
          authorization: new Headers(init?.headers).get('Authorization'),
        }

        sentRequest.should.deep.equal({
          url: expectedUrl,
          method: expectedInit?.method ?? 'GET',
          authorization: 'Bearer id-token',
        })
      })
    })

    it('応答が HTTP Internal Server Error なら、本文が有効なJSONでも呼び出し元にエラーを返します', async () => {
      fetchMock.mockImplementation(async () => Response.json(statusErrorBody, { status: HttpStatus.HTTP_STATUS_INTERNAL_SERVER_ERROR }))

      await operation(tested).should.rejects.toThrow()
    })
  })

  it('一覧の応答から記録中と終了済みの記録を復元し、それぞれの識別子と時刻を返します', async () => {
    fetchMock.mockImplementation(async () => Response.json([
      記録中の応答,
      { ...終了済みの応答, id: 次の記録ID },
    ]))

    const records = await tested.getTimeRecords()
    records.should.toStrictEqual([
      presentedRecord(記録ID, timestamp(開始時刻)),
      presentedRecord(次の記録ID, timestamp(開始時刻), timestamp(終了時刻)),
    ])
  })

  it('一覧取得が成功しても応答がオブジェクトなら、呼び出し元にエラーを返します', async () => {
    fetchMock.mockImplementation(async () => Response.json(記録中の応答))

    await tested.getTimeRecords().should.rejects.toThrow()
  })

  it('開始応答の識別子と開始時刻から記録中の記録を復元します', async () => {
    fetchMock.mockImplementation(async () => Response.json(記録中の応答))

    const startedRecord = await tested.startTimeRecord()
    startedRecord.should.toStrictEqual(presentedRecord(記録ID, timestamp(開始時刻)))
  })

  it('開始要求が成功しても応答の開始時刻がISO文字列を1件含む配列なら、呼び出し元にエラーを返します', async () => {
    fetchMock.mockImplementation(async () => Response.json({ ...記録中の応答, startedAt: [開始時刻] }))

    await tested.startTimeRecord().should.rejects.toThrow()
  })

  it('終了応答の識別子と開始・終了時刻から終了済みの記録を復元します', async () => {
    fetchMock.mockImplementation(async () => Response.json(終了済みの応答))

    const endedRecord = await tested.endTimeRecord(記録中の記録)
    endedRecord.should.toStrictEqual(presentedRecord(記録ID, timestamp(開始時刻), timestamp(終了時刻)))
  })

  it('終了要求が成功しても応答の記録IDが指定と異なる場合は、呼び出し元にエラーを返します', async () => {
    fetchMock.mockImplementation(async () => Response.json({ ...終了済みの応答, id: 次の記録ID }))

    await tested.endTimeRecord(記録中の記録).should.rejects.toThrow()
  })

  it.each([
    ['欠落している', {}],
    ['nullである', { endedAt: null }],
  ])('終了要求が成功しても応答の終了時刻が%s場合は、呼び出し元にエラーを返します', async (_, 応答の終了時刻) => {
    fetchMock.mockImplementation(async () => Response.json(
      { id: 記録ID, startedAt: 開始時刻, ...応答の終了時刻 },
    ))

    await tested.endTimeRecord(記録中の記録).should.rejects.toThrow()
  })
})
