import { constants as HttpStatus } from 'node:http2'
import type { FastifyInstance } from 'fastify'
import { afterEach, beforeEach, describe, expect, expectTypeOf, test, vi } from 'vitest'
import { createApp } from '../../../src/backends/node/app.js'
import type { IdTokenVerifier } from '../../../src/backends/node/api/authentication/bearerAuthentication.js'
import { GoogleIdTokenVerifier } from '../../../src/backends/node/infrastructure/authentication/googleIdTokenVerifier.js'
import { createDefaultClaims, createGoogleIdTokenFixture, googleIdTokenDefaults } from './test/googleIdTokenFixture.js'
import {
  開始時刻, 開始時刻のJSON, 終了時刻, 終了時刻のJSON, type TimeRecordResponse,
} from './api/timeRecords/timeRecordEndpointTestSupport.js'
import { uuidV4Pattern } from './test/uuidPatterns.js'

test('アプリは認証インターフェースを満たす検証器を受け付けます', () => {
  expectTypeOf<Parameters<typeof createApp>[0]>().toEqualTypeOf<IdTokenVerifier | undefined>()
})

test('既定の認証構成で組み立てたアプリは未認証の一覧要求にHTTP Unauthorizedを返します', async () => {
  /** 認証設定を差し替えない状態で、未認証の要求を送るアプリ。 */
  const tested = createApp()
  try {
    /** 資格情報を省いた一覧要求が既定構成で拒否されるか確認する応答。 */
    const response = await tested.inject({ method: 'GET', url: '/api/time-records' })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
  } finally {
    await tested.close()
  }
})

describe('Googleの署名検証と実際の記録サービスをつないだアプリ', () => {
  /** このアプリで使うテスト用の署名鍵と、それに対応する公開鍵応答の組。 */
  const googleTokens = createGoogleIdTokenFixture('app-test-key')
  /** 実際の署名検証とメモリ上の保存先を、各ケースごとに接続したアプリ。 */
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

  test('認証済み利用者がプロジェクトを登録すると HTTP Created と識別子付きのJSONが返されます', async () => {
    /** 有効な本人の資格情報でプロジェクトを登録した結果。 */
    const response = await tested.inject({
      method: 'POST', url: '/api/projects', headers: 認証済みのヘッダー(), payload: {
        /** この要求または応答で扱うプロジェクト名。 */
        name: '開発'
      },
    })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
    /** 登録応答から検証する名前と識別子。 */
    const project = response.json<{
      /** API から返ったプロジェクト名。 */
      name: string,
      /** 文字列の識別子であることをテストで確かめる応答値。 */
      id: unknown
    }>()
    project.name.should.equal('開発')
    expect(project.id).to.be.a('string').and.match(/\S/)
  })

  test('プロジェクトを登録した利用者が一覧を要求すると本人が登録したプロジェクトだけがJSON配列で返ります', async () => {
    await プロジェクトを登録する('first-user', '開発')
    await プロジェクトを登録する('second-user', '調査')

    /** 二人分の登録後、一人目の資格情報で取得したプロジェクト一覧。 */
    const response = await tested.inject({ method: 'GET', url: '/api/projects', headers: 認証済みのヘッダー('first-user') })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    /** 本人の一覧応答から検証する名前と識別子の組。 */
    const projects = response.json<{
      /** API から返ったプロジェクト名。 */
      name: string,
      /** 文字列の識別子であることをテストで確かめる応答値。 */
      id: unknown
    }[]>()
    projects.should.have.length(1)
    projects[0]?.name.should.equal('開発')
    expect(projects[0]?.id).to.be.a('string').and.match(/\S/)
  })

  test('認証情報なしでプロジェクト登録を要求すると HTTP Unauthorized が返ります', async () => {
    /** 同一オリジンだが資格情報を欠く登録要求に対する応答。 */
    const response = await tested.inject({
      method: 'POST', url: '/api/projects', headers: { 'sec-fetch-site': 'same-origin' }, payload: {
        /** この要求または応答で扱うプロジェクト名。 */
        name: '開発'
      },
    })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
  })

  test('無効なBearer認証情報でプロジェクト登録を要求すると HTTP Unauthorized が返ります', async () => {
    /** 無効なBearer資格情報でプロジェクト登録を要求した結果。 */
    const response = await tested.inject({
      method: 'POST', url: '/api/projects', headers: {
        /** 要求に付ける Authorization ヘッダーの値。 */
        authorization: 'Bearer invalid',
        'sec-fetch-site': 'same-origin'
      }, payload: {
        /** この要求または応答で扱うプロジェクト名。 */
        name: '開発'
      },
    })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
  })

  test.each(['same-site', 'cross-site', 'none', 'unknown', undefined])('同一オリジンを示さずにプロジェクト登録を要求すると HTTP Forbidden が返ります (%s)', async (
    /** 要求元の条件を指定する Sec-Fetch-Site ヘッダーの値。 */
    origin
  ) => {
    /** 有効な資格情報を保持したまま、要求元の条件を変えた登録応答。 */
    const response = await tested.inject({
      method: 'POST', url: '/api/projects', headers: {
        /** 要求に付ける Authorization ヘッダーの値。 */
        authorization: 認証済みのヘッダー().authorization,
        ...(origin === undefined ? {} : { 'sec-fetch-site': origin })
      }, payload: {
        /** この要求または応答で扱うプロジェクト名。 */
        name: '開発'
      },
    })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
  })

  test('同じ認証済み利用者が開始と終了のAPIを呼ぶと一覧APIのJSONに終了済みの記録が残ります', async () => {
    /** 発行されたIDを終了APIの経路に引き継ぐための開始応答。 */
    const startResponse = await tested.inject({
      method: 'POST', url: '/api/time-records/start', headers: 認証済みのヘッダー(),
    })
    startResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
    /** 開始応答から取得した記録。終了の指定と取得後の一覧の照合で同じIDを使います。 */
    const startedRecord = startResponse.json<TimeRecordResponse>()
    startedRecord.id.should.match(uuidV4Pattern)

    vi.setSystemTime(終了時刻.epochMilliseconds)
    /** 時計を終了時刻まで進めて、先に開始した一件を終了した応答。 */
    const endResponse = await tested.inject({
      method: 'POST', url: '/api/time-records/' + startedRecord.id + '/end', headers: 認証済みのヘッダー(),
    })
    endResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)

    /** 開始と終了の両操作後に、同じ利用者の保存内容を取得した一覧応答。 */
    const response = await tested.inject({ method: 'GET', url: '/api/time-records', headers: 認証済みのヘッダー() })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    response.json<TimeRecordResponse[]>().should.deep.equal([
      {
        /** 時間記録の識別子。 */
        id: startedRecord.id,
        /** この記録の開始時刻を表す応答項目。 */
        startedAt: 開始時刻のJSON,
        /** この記録の終了時刻。記録中は null。 */
        endedAt: 終了時刻のJSON
      },
    ])
  })

  test('同じ利用者でも、別に起動したアプリの一覧には元のアプリで開始した記録は含まれません', async () => {
    /** 二つの独立したアプリに、同じ利用者としてアクセスするためのヘッダー。 */
    const headers = 認証済みのヘッダー()
    /** 最初のアプリで作業記録が作成されたことを示す開始応答。 */
    const startResponse = await tested.inject({ method: 'POST', url: '/api/time-records/start', headers })
    startResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
    /** 元のアプリとは別のメモリ保存先と同じ署名検証の条件を持つアプリ。 */
    const independentApp = createTestApp()

    try {
      /** 独立したアプリを同じ利用者で照会し、最初のアプリの記録が含まれるかを確かめる応答。 */
      const response = await independentApp.inject({ method: 'GET', url: '/api/time-records', headers })

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
      response.json<TimeRecordResponse[]>().should.deep.equal([])
    } finally {
      await independentApp.close()
    }
  })

  /** テスト鍵の取得だけを差し替え、実際のトークン検証から業務APIまでを接続します。 */
  function createTestApp() {
    /** テスト鍵の公開情報を取得し、対象クライアント向けの署名を検証する実際の検証器。 */
    const verifier = new GoogleIdTokenVerifier(googleIdTokenDefaults.clientId, async () => googleTokens.publicKeyResponse())
    return createApp(verifier)
  }

  /**
   * 名前と所有者の異なる一覧を準備するため、指定した利用者として登録成功まで確認します。
   * @param subject Google ID トークンの sub で識別する利用者。
   * @param name 登録または入力するプロジェクト名。
   */
  async function プロジェクトを登録する(subject: string, name: string) {
    /** 各利用者のプロジェクトを準備する登録要求の応答。作成済みであることを確認します。 */
    const response = await tested.inject({
      method: 'POST', url: '/api/projects', headers: 認証済みのヘッダー(subject), payload: {
        /** この要求または応答で扱うプロジェクト名。 */
        name
      },
    })
    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
  }

  /**
   * 指定した利用者用の署名済み資格情報と、更新要求に必要な同一オリジンの値を用意します。
   * @param subject Google ID トークンの sub で識別する利用者。
   */
  function 認証済みのヘッダー(subject: string = googleIdTokenDefaults.subject) {
    /** テスト時計の現在時刻を、クレームの単位であるUnix秒へ変換した値。 */
    const nowSeconds = Math.floor(Date.now() / 1000)
    /** 今回の本人識別子と基準時刻を使ってテスト鍵で署名したIDトークン。 */
    const token = googleTokens.createToken(createDefaultClaims({ subject, nowSeconds }))
    return {
      /** 要求に付ける Authorization ヘッダーの値。 */
      authorization: 'Bearer ' + token,
      /** 同一オリジンの要求かを判定する Fetch Metadata の値。 */
      'sec-fetch-site': 'same-origin'
    }
  }
})
