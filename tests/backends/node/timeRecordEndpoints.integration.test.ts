import { mkdtempDisposable } from 'node:fs/promises'
import { constants as HttpStatus } from 'node:http2'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import type { Temporal } from 'temporal-polyfill'
import { afterEach, beforeEach, test, vi } from 'vitest'
import { createApp } from '../../../src/backends/node/app.js'
import { authorization, createTokenVerifierMock } from './api/authentication/endpointAuthenticationTestSupport.js'
import {
  deleteFromSameOrigin, getTimeRecordsResponse, postFromSameOrigin, 開始時刻, 開始時刻のJSON, 終了時刻, 終了時刻のJSON, type TimeRecordResponse,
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
    vi.unstubAllEnvs()
    vi.restoreAllMocks()
    vi.useRealTimers()
  }
})

/** 作り直す前に保存した本人の記録が、未終了と終了済みの状態を保って取得でき、他の利用者の記録は含まれないことを確かめます。 */
test('二人の記録を保存してアプリを作り直すと、本人の未終了記録と終了済み記録だけを取得できます', async () => {
  const 未終了記録ID = await arrangeStartedRecord()
  const 終了済み記録ID = await arrangeStartedRecord()
  await arrangeStartedRecord({ user: 'other-user' })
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
  const 別の利用者の記録ID = await arrangeStartedRecord({ user: 'other-user' })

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

/** 作り直す前に登録したプロジェクトを、作り直したアプリの本人の一覧から取得できることを確かめます。 */
test('保存先を指定したアプリで登録したプロジェクトは、アプリを作り直しても本人の一覧から取得できます', async () => {
  const name = '開発'
  const projectId = await arrangeRegisteredProject(name)

  await restartApp()

  const response = await getProjectsResponse()
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json().should.deep.equal([{ id: projectId, name }])
})

/** 作り直す前にプロジェクトを指定して開始した記録が、所属を保ったまま取得できることを確かめます。 */
test('プロジェクトを指定して開始した記録は、アプリを作り直しても所属を保って取得できます', async () => {
  const projectId = await arrangeRegisteredProject()
  const 記録ID = await arrangeStartedRecord({ projectId })

  await restartApp()

  const response = await getTimeRecordsResponse(tested)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json().should.deep.equal([{ id: 記録ID, startedAt: 開始時刻のJSON, endedAt: null, projectId }])
})

/** 作り直す前にプロジェクトを指定して開始し終了した記録が、所属と終了時刻を保ったまま取得できることを確かめます。 */
test('プロジェクトを指定して開始し終了した記録は、アプリを作り直しても所属と終了時刻を保って取得できます', async () => {
  const projectId = await arrangeRegisteredProject()
  const 記録ID = await arrangeStartedRecord({ projectId })
  await arrangeEndedRecord(記録ID, 終了時刻)

  await restartApp()

  const response = await getTimeRecordsResponse(tested)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json().should.deep.equal([{ id: 記録ID, startedAt: 開始時刻のJSON, endedAt: 終了時刻のJSON, projectId }])
})

/** 環境変数で指定した保存先を使うと、アプリの作り直し後も本人の終了済み記録を取得できることを確かめます。 */
test('KIZAMU_DATABASE_PATHを設定すると、アプリを作り直しても本人の終了済み記録を終了時刻とともに取得できます', async () => {
  vi.stubEnv('KIZAMU_DATABASE_PATH', 保存先)
  await restartApp(createTestAppFromEnvironment)
  const 記録ID = await arrangeStartedRecord()
  await arrangeEndedRecord(記録ID, 終了時刻)

  await restartApp()

  const response = await getTimeRecordsResponse(tested)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json<TimeRecordResponse[]>().should.deep.equal([
    { id: 記録ID, startedAt: 開始時刻のJSON, endedAt: 終了時刻のJSON },
  ])

  await restartApp(createTestAppFromEnvironment)

  const environmentResponse = await getTimeRecordsResponse(tested)
  environmentResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  environmentResponse.json<TimeRecordResponse[]>().should.deep.equal([
    { id: 記録ID, startedAt: 開始時刻のJSON, endedAt: 終了時刻のJSON },
  ])
})

/** 作り直す前に削除した記録が一覧に現れず、残した記録だけを取得できることを確かめます。 */
// [記録の削除・再起動 1] 記録の削除をSQLiteへ保存するときに解除します。
test.skip('削除した記録は、アプリを作り直しても一覧に現れません', async () => {
  const 削除する記録ID = await arrangeStartedRecord()
  await arrangeEndedRecord(削除する記録ID, 終了時刻)
  const 残す記録ID = await arrangeStartedRecord()
  await arrangeDeletedRecord(削除する記録ID)

  await restartApp()

  const response = await getTimeRecordsResponse(tested)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json<TimeRecordResponse[]>().should.deep.equal([
    { id: 残す記録ID, startedAt: 終了時刻のJSON, endedAt: null },
  ])
})

/** 作り直す前に直近に削除した記録を、作り直した後に元に戻し、削除前の内容で取得できることを確かめます。 */
// [記録の削除・再起動 2] 直近に削除した一件をSQLiteへ保存するときに解除します。
test.skip('直近に削除した記録は、アプリを作り直しても元に戻せます', async () => {
  const 記録ID = await arrangeStartedRecord()
  await arrangeEndedRecord(記録ID, 終了時刻)
  await arrangeDeletedRecord(記録ID)
  await restartApp()

  const restoreResponse = await postFromSameOrigin(tested, '/api/time-records/' + 記録ID + '/restore')

  restoreResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_NO_CONTENT)
  const response = await getTimeRecordsResponse(tested)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json<TimeRecordResponse[]>().should.deep.equal([
    { id: 記録ID, startedAt: 開始時刻のJSON, endedAt: 終了時刻のJSON },
  ])
})

/**
 * 開始APIで利用者の未終了記録を作り、発行されたIDを返します。開始できなければテストを失敗させます。
 * @param options 開始の指定。省略すると、既定の利用者がプロジェクトを指定せずに開始します。
 * @param options.user 開始する利用者。省略時は既定の利用者。
 * @param options.projectId 記録先にする、現在のアプリに登録済みのプロジェクトの識別子。省略時は指定しません。
 */
async function arrangeStartedRecord({ user, projectId }: { user?: string, projectId?: string } = {}) {
  const response = await postFromSameOrigin(
    tested, '/api/time-records/start', user, projectId === undefined ? undefined : { projectId })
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

/**
 * 既定の利用者の記録を、削除APIで削除しておきます。削除できなければテストを失敗させます。
 * @param id 削除する記録の識別子。
 */
async function arrangeDeletedRecord(id: string) {
  const response = await deleteFromSameOrigin(tested, '/api/time-records/' + id)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NO_CONTENT)
}

/**
 * 現在のアプリに、既定の利用者のプロジェクトを登録しておきます。登録できなければテストを失敗させます。
 * @param name 登録するプロジェクトの名前。
 * @returns 登録APIが発行したプロジェクトの識別子で解決します。
 */
async function arrangeRegisteredProject(name = '開発') {
  const response = await postFromSameOrigin(tested, '/api/projects', undefined, { name })
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
  return response.json<{ id: string }>().id
}

/**
 * 既定の利用者として、現在のアプリのプロジェクト一覧を要求します。
 * @returns 成否を確認していない一覧APIの応答で解決します。
 */
function getProjectsResponse() {
  return tested.inject({
    method: 'GET', url: '/api/projects',
    headers: { authorization: authorization(), 'sec-fetch-site': 'same-origin' },
  })
}

/**
 * 現在のアプリを閉じ終えてから、指定された生成方法でアプリを作り直し、`tested` に設定して戻ります。
 * @param createAppForTest 作り直すアプリの生成方法。省略時はテストのSQLiteファイルを明示的に保存先にします。
 */
async function restartApp(createAppForTest = createTestApp) {
  await tested.close()
  tested = createAppForTest()
}

/**
 * このテストのSQLiteファイルを保存先にしたアプリを組み立てます。作り直しても、検証器は同じ利用者を返します。
 * @returns 待ち受けを開始していないアプリ。呼び出し側が閉じます。
 */
function createTestApp() {
  return createApp({ verify: createTokenVerifierMock() }, 保存先)
}

/**
 * 保存先を引数で指定せず、環境変数に任せるアプリを組み立てます。作り直しても、検証器は同じ利用者を返します。
 * @returns 待ち受けを開始していないアプリ。呼び出し側が閉じます。
 */
function createTestAppFromEnvironment() {
  return createApp({ verify: createTokenVerifierMock() })
}
