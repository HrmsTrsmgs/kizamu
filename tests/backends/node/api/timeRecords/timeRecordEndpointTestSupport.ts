import Fastify, { type FastifyInstance } from 'fastify'
import { User } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { afterEach, beforeEach, vi, type Mock } from 'vitest'
import type { IdTokenVerifier } from '../../../../../src/backends/node/api/authentication/bearerAuthentication.js'
import { registerTimeRecordEndpoints } from '../../../../../src/backends/node/api/timeRecords/timeRecordEndpoints.js'
import { TimeRecordOperationsFactory } from '../../../../../src/backends/node/application/timeRecordOperationsFactory.js'
import { ProjectOperationsFactory } from '../../../../../src/backends/node/application/projectOperationsFactory.js'
import { InMemoryUserProjectRepositoryProvider } from '../../../../../src/backends/node/infrastructure/projects/inMemoryUserProjectRepositoryProvider.js'
import { InMemoryUserTimeRecordRepositoryProvider } from '../../../../../src/backends/node/infrastructure/timeRecords/inMemoryUserTimeRecordRepositoryProvider.js'
import { timeProvider } from '../../../../../src/backends/node/infrastructure/timeRecords/timeProvider.js'

export interface TimeRecordResponse {
  id: string
  startedAt: string
  endedAt: string | null
}

export const 記録ID = '019cde5b-4c00-4000-8000-000000000001'
export const 別の記録ID = '019cdeac-b600-4000-8000-000000000002'
export const 開始時刻のJSON = '2026-08-01T09:00:00.000Z'
export const 終了時刻のJSON = '2026-08-01T10:30:00.000Z'
export const 開始時刻 = Temporal.Instant.from(開始時刻のJSON)
export const 終了時刻 = Temporal.Instant.from(終了時刻のJSON)
export const 同一オリジンを示さないヘッダー値 = ['same-site', 'cross-site', 'none', 'unknown', undefined]

const defaultUser = 'test-user'

/** HTTPのルートを登録し、検証結果だけを差し替えます。保存済みの前提はRepositoryから直接用意できます。 */
export function setupTimeRecordEndpointTests() {
  let app: FastifyInstance
  let repositories: InMemoryUserTimeRecordRepositoryProvider
  let verifyToken: Mock<IdTokenVerifier['verify']>

  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(開始時刻.epochMilliseconds)
    repositories = new InMemoryUserTimeRecordRepositoryProvider()
    verifyToken = vi.fn(async token => new User(token))
    app = Fastify()
    const operations = new TimeRecordOperationsFactory(repositories, () => 記録ID, timeProvider)
    registerTimeRecordEndpoints(app, operations, new ProjectOperationsFactory(new InMemoryUserProjectRepositoryProvider()), { verify: verifyToken })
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
    get verifyToken() {
      return verifyToken
    },
    repository(user = defaultUser) {
      return repositories.for(new User(user))
    },
  }
}

/** 検証器に渡すテスト専用の識別値です。実際のGoogleトークンはアプリの接続テストで扱います。 */
export function authorization(user = defaultUser) {
  return 'Bearer ' + user
}

export function getTimeRecordsResponse(app: FastifyInstance, user = defaultUser) {
  return app.inject({ method: 'GET', url: '/api/time-records', headers: { authorization: authorization(user) } })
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
