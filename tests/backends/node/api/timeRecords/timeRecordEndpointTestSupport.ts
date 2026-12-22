import Fastify, { type FastifyInstance } from 'fastify'
import { TimeRecord, User, type Project } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { afterEach, beforeEach, vi, type Mock } from 'vitest'
import type { IdTokenVerifier } from '../../../../../src/backends/node/api/authentication/bearerAuthentication.js'
import { registerTimeRecordEndpoints } from '../../../../../src/backends/node/api/timeRecords/timeRecordEndpoints.js'
import { TimeRecordOperationsFactory } from '../../../../../src/backends/node/application/timeRecords/timeRecordOperationsFactory.js'
import { ProjectOperationsFactory } from '../../../../../src/backends/node/application/projects/projectOperationsFactory.js'
import { InMemoryUserProjectRepositoryProvider } from '../../../../../src/backends/node/infrastructure/projects/inMemoryUserProjectRepositoryProvider.js'
import { InMemoryUserTimeRecordRepositoryProvider } from '../../../../../src/backends/node/infrastructure/timeRecords/inMemoryUserTimeRecordRepositoryProvider.js'
import { timeProvider } from '../../../../../src/backends/node/infrastructure/timeRecords/timeProvider.js'
import { authorization, createTokenVerifierMock, defaultUser } from '../authentication/endpointAuthenticationTestSupport.js'

/** HTTP応答の識別子と時刻を、JSONに含まれる文字列のまま照合するための型。 */
export interface TimeRecordResponse {
  /** 記録の開始から終了までを同じ作業として照合する識別子。 */
  id: string
  /** APIがUTC・ミリ秒3桁で返す開始時刻。 */
  startedAt: string
  /** 終了済みならUTCの終了時刻、未終了ならJSONのnull。 */
  endedAt: string | null
}

/** 開始APIで発行させ、終了ルートの指定にも使う固定の記録識別子。 */
export const 記録ID = '019cde5b-4c00-4000-8000-000000000001'
/** 本人の一件目と明確に区別するための二件目の識別子。 */
export const 別の記録ID = '019cdeac-b600-4000-8000-000000000002'
/** 固定の開始時刻をHTTP応答で照合するためのUTC表記。 */
export const 開始時刻のJSON = '2026-08-01T09:00:00.000Z'
/** 固定の終了時刻をHTTP応答で照合するためのUTC表記。 */
export const 終了時刻のJSON = '2026-08-01T10:30:00.000Z'
/** HTTPテスト開始時の時計と、保存済みの記録の準備に使う時点。 */
export const 開始時刻 = Temporal.Instant.from(開始時刻のJSON)
/** 開始から90分後に終了した記録の準備と応答の照合に使う時点。 */
export const 終了時刻 = Temporal.Instant.from(終了時刻のJSON)

/**
 * 既定の時計と固定の発行識別子を持ち、認証結果と利用者別の保存内容を指定できる、独立した記録APIのテスト環境を各ケースで利用できます。
 * テストの定義時に呼び出し、返却した操作は各ケースの初期化後から終了まで利用します。保存済みの前提はHTTP要求なしで用意できます。
 * @returns 各ケースのアプリ、認証の代役、本人別の保存済み状態を操作するテスト用の入口。
 */
export function setupTimeRecordEndpointTests() {
  /** 各ケース固有の、記録APIへのHTTP要求を受け付けるアプリ。ケース終了後は利用できません。 */
  let app: FastifyInstance
  /** 各ケース固有の、利用者別の保存済み記録をHTTP要求の前後で照合するための保存先。 */
  let repositories: InMemoryUserTimeRecordRepositoryProvider
  /** 本人のプロジェクトをHTTPを経由せず準備する保存先。 */
  let projectRepositories: InMemoryUserProjectRepositoryProvider
  /** 既定では受け取ったテスト用トークンを識別子とする、差し替え可能な検証器。 */
  let verifyToken: Mock<IdTokenVerifier['verify']>

  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(開始時刻.epochMilliseconds)
    repositories = new InMemoryUserTimeRecordRepositoryProvider()
    projectRepositories = new InMemoryUserProjectRepositoryProvider()
    verifyToken = createTokenVerifierMock()
    app = Fastify()
    /** 固定の識別子を発行し、テスト時計の時刻を利用する、利用者別の記録操作の提供元。 */
    const operations = new TimeRecordOperationsFactory(repositories, () => 記録ID, timeProvider)
    registerTimeRecordEndpoints(app, operations, new ProjectOperationsFactory(projectRepositories), { verify: verifyToken })
  })

  afterEach(async () => {
    try {
      await app.close()
    } finally {
      vi.useRealTimers()
    }
  })

  /**
   * 利用者を指定して、HTTPを経由せず本人の保存先を取得します。
   * @param user 保存した利用者の識別子。省略時は既定の利用者。
   * @returns 指定した本人に対応する記録保存先。
   */
  function repository(user = defaultUser) {
    return repositories.for(new User(user))
  }

  /**
   * 指定した利用者の保存先へ記録を引数の順に追加します。
   * @param user 保存した利用者の識別子。
   * @param records 保存済みの記録。
   */
  async function arrangeSavedRecordsFor(user: string, ...records: TimeRecord[]) {
    /** 本人の保存先。 */
    const savedRecords = repository(user)
    for (const record of records) await savedRecords.add(record)
  }

  return {
    /** 現在のケースで記録APIへのHTTP要求を受け付けるアプリ。 */
    get app() {
      return app
    },
    /** 現在のケースで認証結果または失敗を指定し、認証要求を観測できる代役。 */
    get verifyToken() {
      return verifyToken
    },
    /**
     * 既定の利用者の保存先に記録を引数の順で追加します。
     * @param records 保存済みとして扱う記録。
     * @returns 期待値の照合に使用する保存済みの記録。
     */
    async arrangeSavedRecords(...records: TimeRecord[]) {
      await arrangeSavedRecordsFor(defaultUser, ...records)
      return records
    },
    arrangeSavedRecordsFor,
    /**
     * 既定の利用者の保存先にプロジェクトを追加します。
     * @param project 保存済みとして扱うプロジェクト。
     */
    arrangeSavedProject(project: Project) {
      projectRepositories.for(new User(defaultUser)).add(project)
    },
    repository,
  }
}

/**
 * 指定した利用者のBearer認証情報で記録一覧を要求します。
 * @param app テストの HTTP 要求を受ける Fastify インスタンス。
 * @param user 認証ヘッダーと保存先を対応付けるテスト用の利用者識別子。
 * @returns 指定した本人の一覧APIから返るHTTP応答の待機処理。
 */
export function getTimeRecordsResponse(app: FastifyInstance, user = defaultUser) {
  return app.inject({ method: 'GET', url: '/api/time-records', headers: {
    /** 要求に付ける Authorization ヘッダーの値。 */
    authorization: authorization(user)
  } })
}

/**
 * 同一オリジンを示し、認証情報だけを省いた更新要求を送ります。
 * @param app テストの HTTP 要求を受ける Fastify インスタンス。
 * @param url テスト要求を送る API の URL。
 * @returns 認証情報を付けない更新要求へのHTTP応答の待機処理。
 */
export function postWithoutAuthorization(app: FastifyInstance, url: string) {
  return app.inject({ method: 'POST', url, headers: { 'sec-fetch-site': 'same-origin' } })
}

/**
 * 本人のBearer認証情報と同一オリジンを示すヘッダーで更新を要求します。
 * @param app テストの HTTP 要求を受ける Fastify インスタンス。
 * @param url テスト要求を送る API の URL。
 * @param user 認証ヘッダーと保存先を対応付けるテスト用の利用者識別子。
 * @param payload JSONの本文として送る値。省略した場合は本文を送りません。
 * @returns 認証情報と同一オリジンの値を持つ更新要求へのHTTP応答の待機処理。
 */
export function postFromSameOrigin(app: FastifyInstance, url: string, user = defaultUser, payload?: object) {
  return postWithFetchSite(app, url, 'same-origin', user, payload)
}

/**
 * 本人のBearer認証情報と同一オリジンを示すヘッダーで削除を要求します。
 * @param app テストの HTTP 要求を受ける Fastify インスタンス。
 * @param url テスト要求を送る API の URL。
 * @param user 認証ヘッダーと保存先を対応付けるテスト用の利用者識別子。
 * @returns 削除要求へのHTTP応答の待機処理。
 */
export function deleteFromSameOrigin(app: FastifyInstance, url: string, user = defaultUser) {
  return app.inject({
    method: 'DELETE', url, headers: { authorization: authorization(user), 'sec-fetch-site': 'same-origin' },
  })
}

/**
 * 利用者を認証したまま、Sec-Fetch-Siteの内容または欠落だけを変えて更新を要求します。
 * @param secFetchSite undefined の場合はヘッダー自体を送りません。
 * @param app テストの HTTP 要求を受ける Fastify インスタンス。
 * @param url テスト要求を送る API の URL。
 * @param user 認証ヘッダーと保存先を対応付けるテスト用の利用者識別子。
 * @param payload JSONの本文として送る値。省略した場合は本文を送りません。
 * @returns 指定された認証・要求元条件での更新要求へのHTTP応答の待機処理。
 */
export function postWithFetchSite(
  app: FastifyInstance, url: string, secFetchSite: string | undefined, user = defaultUser, payload?: object,
) {
  /** オリジン情報の有無にかかわらず同じ利用者として認証する基本ヘッダー。 */
  const headers = {
    /** 要求に付ける Authorization ヘッダーの値。 */
    authorization: authorization(user)
  }
  return app.inject({
    method: 'POST', url,
    ...(payload === undefined ? {} : { payload }),
    headers: secFetchSite === undefined ? headers : { ...headers, 'sec-fetch-site': secFetchSite },
  })
}
