import { constants as HttpStatus } from 'node:http2'
import { afterEach, beforeEach, test, vi } from 'vitest'
import { createApp } from '../../../src/backends/node/app.js'
import type { IdTokenVerifier } from '../../../src/backends/node/api/authentication/bearerAuthentication.js'
import { createTokenVerifierMock } from './api/authentication/endpointAuthenticationTestSupport.js'
import {
  getTimeRecordsResponse, postFromSameOrigin, 開始時刻, 開始時刻のJSON, type TimeRecordResponse,
} from './api/timeRecords/timeRecordEndpointTestSupport.js'

/** 開始要求を処理し、続いて作り直したアプリで一覧を取得するための参照。 */
let tested: ReturnType<typeof createApp>
/** アプリの作り直しをまたいで同じ利用者を返す検証器。 */
let verifier: IdTokenVerifier

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(開始時刻.epochMilliseconds)
  verifier = { verify: createTokenVerifierMock() }
  tested = createApp(verifier)
})

afterEach(async () => {
  try {
    await tested.close()
  } finally {
    vi.restoreAllMocks()
    vi.useRealTimers()
  }
})

// 永続化 1: Nodeの通常構成がSQLiteに未接続のため。APIをSQLiteに接続する作業に着手したら、再起動前後のアプリに同じテスト用SQLiteファイルを渡す準備を整え、実装前に解除します。
test.skip('二人が記録を開始してからアプリを作り直すと本人の未終了記録だけを取得できます', async () => {
  const startResponse = await postFromSameOrigin(tested, '/api/time-records/start')
  startResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
  const { id: startedRecordId } = startResponse.json<TimeRecordResponse>()
  const otherStartResponse = await postFromSameOrigin(tested, '/api/time-records/start', 'other-user')
  otherStartResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)

  await tested.close()
  tested = createApp(verifier)

  const response = await getTimeRecordsResponse(tested)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json<TimeRecordResponse[]>().should.deep.equal([
    { id: startedRecordId, startedAt: 開始時刻のJSON, endedAt: null },
  ])
})
