import { afterEach, beforeEach, test, vi } from 'vitest'
import { User } from 'kizamu-domain-typescript'
import { createApp } from '../../../src/backends/node/app.js'
import { GoogleIdTokenVerifier } from '../../../src/backends/node/infrastructure/authentication/googleIdTokenVerifier.js'
import { authorization } from './api/authentication/endpointAuthenticationTestSupport.js'
import {
  postFromSameOrigin, 開始時刻, 開始時刻のJSON, type TimeRecordResponse,
} from './api/timeRecords/timeRecordEndpointTestSupport.js'

/** 開始要求を処理し、続いて作り直したアプリで一覧を取得するための参照。 */
let app: ReturnType<typeof createApp>
/** アプリの作り直しをまたいで同じ利用者を返す検証器。 */
let verifier: GoogleIdTokenVerifier

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(開始時刻.epochMilliseconds)
  verifier = new GoogleIdTokenVerifier('kizamu-test-client')
  vi.spyOn(verifier, 'verify').mockResolvedValue(new User('test-user'))
  app = createApp(verifier)
})

afterEach(async () => {
  try {
    await app.close()
  } finally {
    vi.restoreAllMocks()
    vi.useRealTimers()
  }
})

// 永続化を通常構成へ接続し、テストごとに保存領域を隔離・破棄できるようになったら解除する。
test.skip('記録を開始した後にアプリを作り直しても未終了の記録を取得できます', async () => {
  /** 最初のアプリで作成された作業記録の開始応答。 */
  const startResponse = await postFromSameOrigin(app, '/api/time-records/start')
  startResponse.statusCode.should.equal(201)
  /** 再起動後の一覧で識別子、開始時刻、未終了状態を照合する基準。 */
  const startedRecord = startResponse.json<TimeRecordResponse>()
  startedRecord.id.should.not.equal('00000000-0000-0000-0000-000000000000')
  startedRecord.startedAt.should.equal(開始時刻のJSON)
  startedRecord.should.have.property('endedAt', null)

  await app.close()
  app = createApp(verifier)

  /** 作り直したアプリから同じ利用者として取得する一覧。 */
  const response = await app.inject({
    method: 'GET', url: '/api/time-records', headers: {
      /** 要求に付ける Authorization ヘッダーの値。 */
      authorization: authorization()
    },
  })
  response.statusCode.should.equal(200)
  response.json<TimeRecordResponse[]>().should.deep.equal([startedRecord])
})
