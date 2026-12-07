import { constants as HttpStatus } from 'node:http2'
import { TimeRecord } from 'kizamu-domain-typescript'
import { test } from 'vitest'
import { authorization } from '../authentication/endpointAuthenticationTestSupport.js'
import {
  getTimeRecordsResponse, setupTimeRecordEndpointTests,
  記録ID, 別の記録ID, 開始時刻, 開始時刻のJSON, 終了時刻, 終了時刻のJSON, type TimeRecordResponse,
} from './timeRecordEndpointTestSupport.js'

/** 実際の一覧ルートに要求を送り、利用者ごとに保存済みの記録を用意できる環境。 */
const api = setupTimeRecordEndpointTests()

test('有効なBearer認証の方式名が小文字でも記録一覧を取得できます', async () => {
  /** Bearerの方式名を小文字にしたときの認証済み一覧応答。 */
  const response = await api.app.inject({
    method: 'GET',
    url: '/api/time-records',
    headers: {
      /** 要求に付ける Authorization ヘッダーの値。 */
      authorization: authorization().replace('Bearer ', 'bearer ')
    },
  })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
})

test('認証の検証処理に障害が起きると記録一覧の取得要求には HTTP Internal Server Error が返されます', async () => {
  arrangeVerificationFailure()

  /** 検証器が処理中に例外を返したときの一覧応答。 */
  const response = await getTimeRecordsResponse(api.app)

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_INTERNAL_SERVER_ERROR)
})

test('認証情報のない記録一覧の取得要求には HTTP Unauthorized が返されます', async () => {
  /** 認証ヘッダーを付けずに一覧を要求した結果。 */
  const response = await api.app.inject({ method: 'GET', url: '/api/time-records' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
})

test('末尾にスラッシュがある記録一覧の取得要求には HTTP Not Found が返されます', async () => {
  /** 末尾スラッシュ付きの経路に要求したときのルーティング結果。 */
  const response = await api.app.inject({ method: 'GET', url: '/api/time-records/' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
})

test('二件の記録が保存済みなら、記録中と終了済みの記録を保存順のJSON配列で返します', async () => {
  /** 開始時刻が遅い未終了記録を先に、早い終了済み記録を次に保存します。 */
  const [最初の記録, 次の記録] = await api.arrangeSavedRecords(
    TimeRecord.start(記録ID, 終了時刻),
    new TimeRecord(別の記録ID, 開始時刻, 終了時刻),
  )

  /** 開始時刻とは逆の順で追加した二件を、保存順で照合する一覧応答。 */
  const response = await getTimeRecordsResponse(api.app)

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json<TimeRecordResponse[]>().should.deep.equal([
    {
      /** 時間記録の識別子。 */
      id: 最初の記録.id,
      /** この記録の開始時刻を表す応答項目。 */
      startedAt: 終了時刻のJSON,
      /** この記録の終了時刻。記録中は null。 */
      endedAt: null
    },
    {
      /** 時間記録の識別子。 */
      id: 次の記録.id,
      /** この記録の開始時刻を表す応答項目。 */
      startedAt: 開始時刻のJSON,
      /** この記録の終了時刻。記録中は null。 */
      endedAt: 終了時刻のJSON
    },
  ])
})

test('記録が保存済みの二人が一覧を要求すると各自の記録だけがJSON配列で返ります', async () => {
  await api.arrangeSavedRecordsFor('first-user', TimeRecord.start(記録ID, 開始時刻))
  await api.arrangeSavedRecordsFor('second-user', TimeRecord.start(別の記録ID, 終了時刻))

  /** 一人目の認証情報で取得し、本人の記録だけが返るか照合する応答。 */
  const firstResponse = await getTimeRecordsResponse(api.app, 'first-user')
  /** 二人目の認証情報で取得し、もう一人の記録の混入を確かめる応答。 */
  const secondResponse = await getTimeRecordsResponse(api.app, 'second-user')

  firstResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  secondResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  firstResponse.json<TimeRecordResponse[]>().should.deep.equal([
    {
      /** 時間記録の識別子。 */
      id: 記録ID,
      /** この記録の開始時刻を表す応答項目。 */
      startedAt: 開始時刻のJSON,
      /** この記録の終了時刻。記録中は null。 */
      endedAt: null
    },
  ])
  secondResponse.json<TimeRecordResponse[]>().should.deep.equal([
    {
      /** 時間記録の識別子。 */
      id: 別の記録ID,
      /** この記録の開始時刻を表す応答項目。 */
      startedAt: 終了時刻のJSON,
      /** この記録の終了時刻。記録中は null。 */
      endedAt: null
    },
  ])
})

test('まだ記録を保存していない利用者が一覧を取得すると空のJSON配列が返されます', async () => {
  /** 保存件数がゼロの利用者の一覧応答。 */
  const response = await getTimeRecordsResponse(api.app)

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json<TimeRecordResponse[]>().should.deep.equal([])
})

/** 次の要求の認証で検証器の例外を発生させます。 */
function arrangeVerificationFailure() {
  api.verifyToken.mockRejectedValueOnce(new Error('verification service failure'))
}
