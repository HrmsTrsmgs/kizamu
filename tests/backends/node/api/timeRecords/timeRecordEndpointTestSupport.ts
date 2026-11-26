import { constants as HttpStatus } from 'node:http2'
import type { FastifyInstance } from 'fastify'
import { afterEach, beforeEach, vi, type Mock } from 'vitest'
import { createApp } from '../../../../../src/backends/node/app.js'
import { GoogleIdTokenVerifier } from '../../../../../src/backends/node/infrastructure/authentication/googleIdTokenVerifier.js'
import { createDefaultClaims, createGoogleIdTokenFixture, googleIdTokenDefaults } from '../../test/googleIdTokenFixture.js'

export interface TimeRecordResponse {
  id: string
  startedAt: string
  endedAt: string | null
}

export const 開始時刻 = new Date('2026-08-01T09:00:00.000Z')
export const 終了時刻 = new Date('2026-08-01T10:30:00.000Z')
export const 同一オリジンを示さないヘッダー値 = ['same-site', 'cross-site', 'none', 'unknown', undefined]

const defaultUser: string = googleIdTokenDefaults.subject
const googleTokens = createGoogleIdTokenFixture('endpoint-test-key')
const publicKeyFetch: typeof fetch = async () => googleTokens.publicKeyResponse()

export function createTestVerifier(fetchPublicKeys: typeof fetch = publicKeyFetch) {
  return new GoogleIdTokenVerifier(googleIdTokenDefaults.clientId, fetchPublicKeys)
}

export function createTestApp(fetchPublicKeys: typeof fetch = publicKeyFetch) {
  return createApp(createTestVerifier(fetchPublicKeys))
}

export function setupTimeRecordEndpointTests() {
  let app: FastifyInstance
  let fetchPublicKeys: Mock<typeof fetch>

  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(開始時刻)
    fetchPublicKeys = vi.fn(publicKeyFetch)
    app = createTestApp(fetchPublicKeys)
  })

  afterEach(async () => {
    try {
      await app.close()
    } finally {
      vi.useRealTimers()
    }
  })

  return {
    get app() {
      return app
    },
    get fetchPublicKeys() {
      return fetchPublicKeys
    },
  }
}

export function authorization(user = defaultUser, expiresInSeconds: number = googleIdTokenDefaults.validitySeconds) {
  const nowSeconds = Math.floor(Date.now() / 1000)
  return 'Bearer ' + googleTokens.createToken(createDefaultClaims({
    subject: user, nowSeconds, expiresAtSeconds: nowSeconds + expiresInSeconds,
  }))
}

export async function readTimeRecords(app: FastifyInstance, user = defaultUser): Promise<TimeRecordResponse[]> {
  const response = await app.inject({ method: 'GET', url: '/api/time-records', headers: { authorization: authorization(user) } })
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  return response.json<TimeRecordResponse[]>()
}

export function postWithoutAuthorization(app: FastifyInstance, url: string) {
  return app.inject({ method: 'POST', url, headers: { 'sec-fetch-site': 'same-origin' } })
}

export function postFromSameOrigin(app: FastifyInstance, url: string, user = defaultUser) {
  return postWithFetchSite(app, url, 'same-origin', user)
}

export function postWithFetchSite(app: FastifyInstance, url: string, secFetchSite: string | undefined, user = defaultUser) {
  const headers = { authorization: authorization(user) }
  return app.inject({
    method: 'POST', url,
    headers: secFetchSite === undefined ? headers : { ...headers, 'sec-fetch-site': secFetchSite },
  })
}

export async function prepareStartedRecord(app: FastifyInstance, user = defaultUser): Promise<TimeRecordResponse> {
  const response = await postFromSameOrigin(app, '/api/time-records/start', user)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
  return response.json<TimeRecordResponse>()
}

export async function prepareStartedRecordAndAdvanceClock(
  app: FastifyInstance,
  endRequestedAt: Date,
  user = defaultUser,
): Promise<TimeRecordResponse> {
  const startedRecord = await prepareStartedRecord(app, user)
  vi.setSystemTime(endRequestedAt)
  return startedRecord
}
