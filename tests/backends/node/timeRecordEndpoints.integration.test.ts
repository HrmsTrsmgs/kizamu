import { mkdtempDisposable } from 'node:fs/promises'
import { constants as HttpStatus } from 'node:http2'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import type { Temporal } from 'temporal-polyfill'
import { afterEach, beforeEach, test, vi } from 'vitest'
import { createApp } from '../../../src/backends/node/app.js'
import { createTokenVerifierMock } from './api/authentication/endpointAuthenticationTestSupport.js'
import {
  getTimeRecordsResponse, postFromSameOrigin, 開始時刻, 開始時刻のJSON, 終了時刻, 終了時刻のJSON, type TimeRecordResponse,
} from './api/timeRecords/timeRecordEndpointTestSupport.js'

/** 現在のテスト対象のアプリ。`restartApp` で差し替え、テストの後に閉じます。 */
let tested: ReturnType<typeof createApp>
/** アプリの作り直しをまたいで共有する、テストごとのSQLiteファイルの保存先。 */
let 保存先: string

beforeEach(async ({ onTestFinished }) => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(開始時刻.epochMilliseconds)
  const 一時ディレクトリ = await mkdtempDisposable(join(tmpdir(), 'kizamu-time-record-endpoints-'))
  // afterEachでアプリを閉じた後に削除されます。
  onTestFinished(() => 一時ディレクトリ.remove())
  保存先 = join(一時ディレクトリ.path, 'time-records.sqlite')
  tested = createTestApp()
})

afterEach(async () => {
  try {
    await tested.close()
  } finally {
    vi.restoreAllMocks()
    vi.useRealTimers()
  }
})

/** 作り直す前に保存した本人の記録が、未終了と終了済みの状態を保って取得でき、他の利用者の記録は含まれないことを確かめます。 */
test('二人の記録を保存してアプリを作り直すと、本人の未終了記録と終了済み記録だけを取得できます', async () => {
  const 未終了記録ID = await arrangeStartedRecord()
  const 終了済み記録ID = await arrangeStartedRecord()
  await arrangeStartedRecord('other-user')
  await arrangeEndedRecord(終了済み記録ID, 終了時刻)

  await restartApp()

  const response = await getTimeRecordsResponse(tested)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json<TimeRecordResponse[]>().should.have.deep.members([
    { id: 未終了記録ID, startedAt: 開始時刻のJSON, endedAt: null },
    { id: 終了済み記録ID, startedAt: 開始時刻のJSON, endedAt: 終了時刻のJSON },
  ])
})

/** 作り直した後も記録の所有者が保たれ、既定の利用者の記録が別の利用者の一覧に混ざらないことを確かめます。 */
test('二人の記録を保存してアプリを作り直すと、別の利用者の一覧にはその人の記録だけが含まれます', async () => {
  await arrangeStartedRecord()
  const 別の利用者の記録ID = await arrangeStartedRecord('other-user')

  await restartApp()

  const response = await getTimeRecordsResponse(tested, 'other-user')
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json<TimeRecordResponse[]>().should.deep.equal([
    { id: 別の利用者の記録ID, startedAt: 開始時刻のJSON, endedAt: null },
  ])
})

/** 作り直した後も他の利用者の記録は終了の対象にならず、保存内容が変わらないことを確かめます。 */
test('アプリを作り直した後に別の利用者が本人の記録の終了を要求するとHTTP Not Foundが返り、本人の記録は未終了のままです', async () => {
  const 本人の記録ID = await arrangeStartedRecord()
  await restartApp()

  const endResponse = await postFromSameOrigin(tested, '/api/time-records/' + 本人の記録ID + '/end', 'other-user')

  endResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
  const response = await getTimeRecordsResponse(tested)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json<TimeRecordResponse[]>().should.deep.equal([
    { id: 本人の記録ID, startedAt: 開始時刻のJSON, endedAt: null },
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

/**
 * 既定の利用者の未終了記録を、終了APIで指定の時刻に終了しておきます。終了できなければテストを失敗させます。
 * @param id 開始済みの記録の識別子。
 * @param endedAt 終了時刻としてテストの時計に設定する時点。戻った後も時計はこの時点のままです。
 */
async function arrangeEndedRecord(id: string, endedAt: Temporal.Instant) {
  vi.setSystemTime(endedAt.epochMilliseconds)
  const response = await postFromSameOrigin(tested, '/api/time-records/' + id + '/end')
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
}

/** 現在のアプリを閉じ終えてから、同じSQLiteファイルを保存先にしたアプリを `tested` に設定して戻ります。 */
async function restartApp() {
  await tested.close()
  tested = createTestApp()
}

/**
 * このテストのSQLiteファイルを保存先にしたアプリを組み立てます。作り直しても、検証器は同じ利用者を返します。
 * @returns 待ち受けを開始していないアプリ。呼び出し側が閉じます。
 */
function createTestApp() {
  return createApp({ verify: createTokenVerifierMock() }, 保存先)
}
