import { constants as HttpStatus } from 'node:http2'
import { afterEach, beforeEach, test, vi } from 'vitest'
import { createApp } from '../../../src/backends/node/app.js'
import type { IdTokenVerifier } from '../../../src/backends/node/api/authentication/bearerAuthentication.js'
import { createTokenVerifierMock } from './api/authentication/endpointAuthenticationTestSupport.js'
import {
  getTimeRecordsResponse, postFromSameOrigin, 開始時刻, 開始時刻のJSON, 終了時刻, 終了時刻のJSON, type TimeRecordResponse,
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

// 永続化 1: Nodeの通常構成がSQLiteに未接続のため。本人の終了更新テストが通ったら、
// 再起動前後のcreateAppに同じテスト用SQLiteファイルを渡す準備を整え、API接続の実装前に解除します。
test.skip('二人の記録を保存してアプリを作り直すと、本人の未終了記録と終了済み記録だけを取得できます', async () => {
  const 未終了記録ID = await arrangeStartedRecord()
  const 終了済み記録ID = await arrangeStartedRecord()
  await arrangeStartedRecord('other-user')
  vi.setSystemTime(終了時刻.epochMilliseconds)
  const endResponse = await postFromSameOrigin(tested, '/api/time-records/' + 終了済み記録ID + '/end')
  endResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)

  await tested.close()
  tested = createApp(verifier)

  const response = await getTimeRecordsResponse(tested)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json<TimeRecordResponse[]>().should.have.deep.members([
    { id: 未終了記録ID, startedAt: 開始時刻のJSON, endedAt: null },
    { id: 終了済み記録ID, startedAt: 開始時刻のJSON, endedAt: 終了時刻のJSON },
  ])
})

/**
 * 開始APIで利用者の未終了記録を作り、発行されたIDを返します。
 * @param user 省略時は既定の利用者。
 */
async function arrangeStartedRecord(user?: string) {
  const response = await postFromSameOrigin(tested, '/api/time-records/start', user)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
  return response.json<TimeRecordResponse>().id
}
