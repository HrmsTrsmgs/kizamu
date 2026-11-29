import { constants as HttpStatus } from 'node:http2'
import { TimeRecord } from 'kizamu-domain-typescript'
import { beforeEach, describe, test, vi } from 'vitest'
import {
  authorization, postFromSameOrigin, postWithFetchSite,
  setupTimeRecordEndpointTests, 記録ID, 別の記録ID, 開始時刻, 開始時刻のJSON, 終了時刻, 終了時刻のJSON, type TimeRecordResponse,
} from './timeRecordEndpointTestSupport.js'

const api = setupTimeRecordEndpointTests()
const 記録 = TimeRecord.start(記録ID, 開始時刻)
const 終了済みの記録 = new TimeRecord(記録.id, 開始時刻, 終了時刻)
const 別の記録 = TimeRecord.start(別の記録ID, 開始時刻.add({ minutes: 30 }))
const 終了API = `/api/time-records/${記録ID}/end`

describe('記録中の作業が保存済みのとき', () => {
  beforeEach(() => {
    api.repository().add(記録)
    vi.setSystemTime(終了時刻.epochMilliseconds)
  })

  test.each([
    { condition: '認証情報なし', headers: {} },
    { condition: '検証で本人を特定できなかった認証情報', headers: { authorization: authorization() } },
  ])(
    '$conditionで記録の終了を要求すると HTTP Unauthorized が返り、所有者の記録は変わりません',
    async ({ headers }) => {
      api.verifyToken.mockResolvedValueOnce(null)

      const response = await api.app.inject({
        method: 'POST', url: 終了API,
        headers: { 'sec-fetch-site': 'same-origin', ...headers },
      })

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
      api.repository().all().should.toStrictEqual([記録])
    },
  )

  test('記録を終了すると HTTP OK と終了した記録のJSONが返されます', async () => {
    const response = await postFromSameOrigin(api.app, 終了API)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    response.json<TimeRecordResponse>().should.deep.equal({
      id: 記録.id, startedAt: 開始時刻のJSON, endedAt: 終了時刻のJSON,
    })
  })

  test('終了APIも同一オリジンでない要求に HTTP Forbidden を返し保存状態を変えません', async () => {
    const response = await postWithFetchSite(api.app, 終了API, 'cross-site')

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
    api.repository().all().should.toStrictEqual([記録])
  })

  test('所有者が保存先にない記録の終了を要求すると HTTP Not Found が返り元の記録は変わりません', async () => {
    const 不在の記録ID = '00000000-0000-0000-0000-000000000000'
    const response = await postFromSameOrigin(api.app, `/api/time-records/${不在の記録ID}/end`)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
    api.repository().all().should.toStrictEqual([記録])
  })

  test('終了時の予期しない保存障害は状態の衝突ではなく HTTP Internal Server Error になります', async () => {
    const 保存障害 = vi.spyOn(api.repository(), 'update')
      .mockImplementationOnce(() => { throw new Error('storage failure') })

    try {
      const response = await postFromSameOrigin(api.app, 終了API)

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_INTERNAL_SERVER_ERROR)
    } finally {
      保存障害.mockRestore()
    }
  })
})

test('終了済みの記録の終了を再び要求すると HTTP Conflict が返り保存済みの記録は変わりません', async () => {
  api.repository().add(終了済みの記録)
  api.repository().add(別の記録)
  vi.setSystemTime(終了時刻.add({ minutes: 30 }).epochMilliseconds)

  const response = await postFromSameOrigin(api.app, 終了API)

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CONFLICT)
  api.repository().all().should.toStrictEqual([終了済みの記録, 別の記録])
})

test('他の利用者が記録の終了を要求すると HTTP Not Found が返り、所有者の記録は変わりません', async () => {
  api.repository('first-user').add(記録)
  vi.setSystemTime(終了時刻.epochMilliseconds)

  const response = await postFromSameOrigin(api.app, 終了API, 'second-user')

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
  api.repository('first-user').all().should.toStrictEqual([記録])
})
