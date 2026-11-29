import { constants as HttpStatus } from 'node:http2'
import type { FastifyInstance } from 'fastify'
import { afterEach, beforeEach, describe, expectTypeOf, test, vi } from 'vitest'
import { createApp } from '../../../src/backends/node/app.js'
import type { IdTokenVerifier } from '../../../src/backends/node/api/authentication/bearerAuthentication.js'
import { GoogleIdTokenVerifier } from '../../../src/backends/node/infrastructure/authentication/googleIdTokenVerifier.js'
import { createDefaultClaims, createGoogleIdTokenFixture, googleIdTokenDefaults } from './test/googleIdTokenFixture.js'
import {
  開始時刻, 開始時刻のJSON, 終了時刻, 終了時刻のJSON, type TimeRecordResponse,
} from './api/timeRecords/timeRecordEndpointTestSupport.js'

test('アプリは認証インターフェースを満たす検証器を受け付けます', () => {
  expectTypeOf<Parameters<typeof createApp>[0]>().toEqualTypeOf<IdTokenVerifier | undefined>()
})

test('既定の認証構成で組み立てたアプリは未認証の一覧要求にHTTP Unauthorizedを返します', async () => {
  const tested = createApp()
  try {
    const response = await tested.inject({ method: 'GET', url: '/api/time-records' })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
  } finally {
    await tested.close()
  }
})

describe('Googleの署名検証と実際の記録サービスをつないだアプリ', () => {
  const googleTokens = createGoogleIdTokenFixture('app-test-key')
  let tested: FastifyInstance

  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(開始時刻.epochMilliseconds)
    tested = createTestApp()
  })

  afterEach(async () => {
    try {
      await tested.close()
    } finally {
      vi.useRealTimers()
    }
  })

  test('認証済み利用者がプロジェクトを登録すると HTTP Created とプロジェクト名のJSONが返されます', async () => {
    const response = await tested.inject({
      method: 'POST', url: '/api/projects', headers: 認証済みのヘッダー(), payload: { name: '開発' },
    })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
    response.json<{ name: string }>().name.should.equal('開発')
  })

  test('プロジェクトを登録した利用者が一覧を要求すると本人が登録したプロジェクトだけがJSON配列で返ります', async () => {
    await プロジェクトを登録する('first-user', '開発')
    await プロジェクトを登録する('second-user', '調査')

    const response = await tested.inject({ method: 'GET', url: '/api/projects', headers: 認証済みのヘッダー('first-user') })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    response.json<{ name: string }[]>().should.deep.equal([{ name: '開発' }])
  })

  test('認証情報なしでプロジェクト登録を要求すると HTTP Unauthorized が返ります', async () => {
    const response = await tested.inject({
      method: 'POST', url: '/api/projects', headers: { 'sec-fetch-site': 'same-origin' }, payload: { name: '開発' },
    })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
  })

  test('無効なBearer認証情報でプロジェクト登録を要求すると HTTP Unauthorized が返ります', async () => {
    const response = await tested.inject({
      method: 'POST', url: '/api/projects', headers: { authorization: 'Bearer invalid', 'sec-fetch-site': 'same-origin' }, payload: { name: '開発' },
    })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
  })

  test.each(['same-site', 'cross-site', 'none', 'unknown', undefined])('同一オリジンを示さずにプロジェクト登録を要求すると HTTP Forbidden が返ります (%s)', async (origin) => {
    const response = await tested.inject({
      method: 'POST', url: '/api/projects', headers: { authorization: 認証済みのヘッダー().authorization, ...(origin === undefined ? {} : { 'sec-fetch-site': origin }) }, payload: { name: '開発' },
    })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
  })

  test('同じ認証済み利用者が開始と終了のAPIを呼ぶと一覧APIのJSONに終了済みの記録が残ります', async () => {
    const startResponse = await tested.inject({
      method: 'POST', url: '/api/time-records/start', headers: 認証済みのヘッダー(),
    })
    startResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
    const startedRecord = startResponse.json<TimeRecordResponse>()
    startedRecord.id.should.match(/^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i)

    vi.setSystemTime(終了時刻.epochMilliseconds)
    const endResponse = await tested.inject({
      method: 'POST', url: '/api/time-records/' + startedRecord.id + '/end', headers: 認証済みのヘッダー(),
    })
    endResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)

    const response = await tested.inject({ method: 'GET', url: '/api/time-records', headers: 認証済みのヘッダー() })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    response.json<TimeRecordResponse[]>().should.deep.equal([
      { id: startedRecord.id, startedAt: 開始時刻のJSON, endedAt: 終了時刻のJSON },
    ])
  })

  test('同じ利用者でも、別に起動したアプリの一覧には元のアプリで開始した記録は含まれません', async () => {
    const headers = 認証済みのヘッダー()
    const startResponse = await tested.inject({ method: 'POST', url: '/api/time-records/start', headers })
    startResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
    const independentApp = createTestApp()

    try {
      const response = await independentApp.inject({ method: 'GET', url: '/api/time-records', headers })

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
      response.json<TimeRecordResponse[]>().should.deep.equal([])
    } finally {
      await independentApp.close()
    }
  })

  function createTestApp() {
    const verifier = new GoogleIdTokenVerifier(googleIdTokenDefaults.clientId, async () => googleTokens.publicKeyResponse())
    return createApp(verifier)
  }

  async function プロジェクトを登録する(subject: string, name: string) {
    const response = await tested.inject({
      method: 'POST', url: '/api/projects', headers: 認証済みのヘッダー(subject), payload: { name },
    })
    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
  }

  function 認証済みのヘッダー(subject: string = googleIdTokenDefaults.subject) {
    const nowSeconds = Math.floor(Date.now() / 1000)
    const token = googleTokens.createToken(createDefaultClaims({ subject, nowSeconds }))
    return { authorization: 'Bearer ' + token, 'sec-fetch-site': 'same-origin' }
  }
})
