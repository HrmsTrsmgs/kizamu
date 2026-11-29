import { afterEach, beforeEach, test, vi } from 'vitest'
import { User } from 'kizamu-domain-typescript'
import { createApp } from '../../../src/backends/node/app.js'
import { GoogleIdTokenVerifier } from '../../../src/backends/node/infrastructure/authentication/googleIdTokenVerifier.js'
import {
  authorization, postFromSameOrigin, 開始時刻, 開始時刻のJSON, type TimeRecordResponse,
} from './api/timeRecords/timeRecordEndpointTestSupport.js'

let app: ReturnType<typeof createApp>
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
  const startResponse = await postFromSameOrigin(app, '/api/time-records/start')
  startResponse.statusCode.should.equal(201)
  const startedRecord = startResponse.json<TimeRecordResponse>()
  startedRecord.id.should.not.equal('00000000-0000-0000-0000-000000000000')
  startedRecord.startedAt.should.equal(開始時刻のJSON)
  startedRecord.should.have.property('endedAt', null)

  await app.close()
  app = createApp(verifier)

  const response = await app.inject({
    method: 'GET', url: '/api/time-records', headers: { authorization: authorization() },
  })
  response.statusCode.should.equal(200)
  response.json<TimeRecordResponse[]>().should.deep.equal([startedRecord])
})
