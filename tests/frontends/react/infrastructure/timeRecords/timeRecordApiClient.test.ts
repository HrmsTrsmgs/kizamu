import { constants as HttpStatus } from 'node:http2'
import { TimeRecord } from 'kizamu-domain-typescript'
import { afterEach, beforeEach, describe, it, vi, type Mock } from 'vitest'
import { AuthenticationRequiredError } from '../../../../../src/frontends/react/src/presentation/authentication/authenticationRequiredError'
import { createTimeRecordApiClient } from '../../../../../src/frontends/react/src/infrastructure/timeRecords/timeRecordApiClient'
import type { TimeRecordGateway } from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecordGateway'
import { Temporal } from 'temporal-polyfill'

/** 開始応答と終了要求で同じ記録を指す ID。 */
const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
/** 別の記録の終了結果が返る場合を作る比較用 ID。 */
const 次の記録ID = '019cdeac-b600-7000-8000-000000000002'
/** 開始応答を復元した日時点と照合する文字列。 */
const 開始時刻 = '2026-08-01T09:00:00Z'
/** 終了を確認できた応答で使用する日時文字列。 */
const 終了時刻 = '2026-08-01T10:30:00Z'
/** 終了時刻を明示的に null とした正常な開始応答。 */
const 記録中の応答 = {
  /** 時間記録の識別子。 */
  id: 記録ID,
  /** この記録の開始時刻を表す応答項目。 */
  startedAt: 開始時刻,
  /** この記録の終了時刻。記録中は null。 */
  endedAt: null
}
/** 要求した ID と確定した終了時刻を含む正常な終了応答。 */
const 終了済みの応答 = {
  /** 時間記録の識別子。 */
  id: 記録ID,
  /** この記録の開始時刻を表す応答項目。 */
  startedAt: 開始時刻,
  /** この記録の終了時刻。記録中は null。 */
  endedAt: 終了時刻
}
/** 必須の終了時刻プロパティを省略した不正な応答。 */
const 終了時刻のない応答 = {
  /** 時間記録の識別子。 */
  id: 記録ID,
  /** この記録の開始時刻を表す応答項目。 */
  startedAt: 開始時刻
}
/** 終了要求の対象に渡し、開始応答の復元結果とも比較する記録。 */
const 記録中の記録 = TimeRecord.start(記録ID, Temporal.Instant.from(開始時刻))
/** テスト用トークンで作成した記録 API クライアント。 */
const tested = createTimeRecordApiClient('id-token')

/** 各 API 操作と対応する要求・応答の組。 */
type TimeRecordRequestCase = {
  /** 失敗した操作を特定するためのケース名。 */
  name: string
  /** 対象サービスで一覧取得・開始・終了のいずれかを実行します。 */
  operation: (/** テストする時間記録 API クライアント。 */ service: TimeRecordGateway) => Promise<unknown>
  /** 操作が要求を送るべき相対 URL。 */
  path: string
  /** この要求に期待する HTTP メソッド。 */
  method: string
  /** その操作の正常な戻り値を作るために返す JSON。 */
  response: unknown
}

/** 三つの公開操作の要求先・メソッド・正常応答を対応づけた表。 */
const 記録APIの操作: readonly TimeRecordRequestCase[] = [
  {
    name: '記録一覧の取得',
    operation:
      /** @param service テストする時間記録 API クライアント。 */
      service => service.getTimeRecords(),
    path: '/api/time-records',
    method: 'GET',
    response: [記録中の応答],
  },
  {
    name: '記録の開始',
    operation:
      /** @param service テストする時間記録 API クライアント。 */
      service => service.startTimeRecord(),
    path: '/api/time-records/start',
    method: 'POST',
    response: 記録中の応答,
  },
  {
    name: '記録の終了',
    operation:
      /** @param service テストする時間記録 API クライアント。 */
      service => service.endTimeRecord(記録中の記録),
    path: `/api/time-records/${記録ID}/end`,
    method: 'POST',
    response: 終了済みの応答,
  },
]

describe('timeRecordApiClient', () => {
  /** ネットワークを使わず、要求内容を収集し指定した HTTP 応答を返すモック。 */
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
      /** Bearer トークンと HTTP メソッドを照合する最初の要求。 */
      const [url, init] = fetchMock.mock.calls[0]
      ;({
        /** API クライアントが要求を送る URL。 */
        url,
        /** API クライアントの要求で使う HTTP メソッド。 */
        method: init?.method ?? 'GET',
        /** 要求に付ける Authorization ヘッダーの値。 */
        authorization: new Headers(init?.headers).get('Authorization'),
      }).should.deep.equal({
        /** API クライアントが要求を送る URL。 */
        url: path,
        /** API クライアントの要求で使う HTTP メソッド。 */
        method,
        /** 要求に付ける Authorization ヘッダーの値。 */
        authorization: 'Bearer id-token'
      })
    })

    it('HTTP401の応答なら再ログインが必要なことを呼び出し元へ通知します', async () => {
      fetchMock.mockImplementation(async () => Response.json(response, { status: HttpStatus.HTTP_STATUS_UNAUTHORIZED }))

      await operation(tested).should.rejects.toThrow(AuthenticationRequiredError)
    })

    it.each([
      {
        /** テスト結果に表示する条件または操作の名前。 */
        name: 'Forbidden',
        /** このケースで API が返す HTTP ステータスコード。 */
        status: HttpStatus.HTTP_STATUS_FORBIDDEN
      },
      { name: 'Internal Server Error', status: HttpStatus.HTTP_STATUS_INTERNAL_SERVER_ERROR },
    ])('応答がHTTP $nameなら本文が有効なJSONでも再ログイン以外のエラーを返します', async ({ status }) => {
      fetchMock.mockImplementation(async () => Response.json(response, { status }))

      /** 同じ拒否理由を通常の失敗と再認証の両面から調べるため保持する Promise。 */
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
    fetchMock.mockImplementation(async () => Response.json({
      ...終了済みの応答,
      /** 時間記録の識別子。 */
      id: 次の記録ID
    }))

    await tested.endTimeRecord(記録中の記録).should.rejects.toThrow()
  })

  it('終了要求が成功しても応答の終了時刻がnullなら呼び出し元にエラーを返します', async () => {
    fetchMock.mockImplementation(async () => Response.json(記録中の応答))

    await tested.endTimeRecord(記録中の記録).should.rejects.toThrow()
  })
})
