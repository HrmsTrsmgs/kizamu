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
import { uuidV4Pattern } from './test/uuidPatterns.js'

test('アプリは認証インターフェースを満たす検証器を受け付けます', () => {
  expectTypeOf<Parameters<typeof createApp>[0]>().toEqualTypeOf<IdTokenVerifier | undefined>()
})

describe('既定の認証構成で組み立てたアプリ', () => {
  /** 認証設定を差し替えない状態で、未認証の要求を送るアプリ。 */
  let tested: FastifyInstance

  beforeEach(() => {
    tested = createApp()
  })

  afterEach(async () => {
    await tested.close()
  })

  test('既定の認証構成で組み立てたアプリは未認証の一覧要求にHTTP Unauthorizedを返します', async () => {
    /** 資格情報を省いた一覧要求が既定構成で拒否されるか確認する応答。 */
    const response = await tested.inject({ method: 'GET', url: '/api/time-records' })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
  })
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

  test('認証済み利用者が登録したプロジェクトは同じ利用者の一覧APIのJSONで取得できます', async () => {
    /** 登録と一覧の両操作を同じ利用者に結び付ける資格情報。 */
    const headers = 認証済みのヘッダー('first-user')
    /** 登録経路を実際の保存先に接続した応答。 */
    const registered = await tested.inject({
      method: 'POST', url: '/api/projects', headers, payload: { name: '開発' },
    })
    registered.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
    /** 登録結果に含まれた、一覧でも同じ値になる識別子と名前。 */
    const project = registered.json<{
      /** 登録APIから返った識別子。 */
      id: unknown,
      /** 登録APIから返った名前。 */
      name: string
    }>()
    project.should.have.property('id').that.is.a('string').and.matches(/\S/)
    project.should.have.property('name', '開発')

    /** 同じ利用者で一覧経路を呼び出した応答。 */
    const response = await tested.inject({ method: 'GET', url: '/api/projects', headers })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    response.json().should.toStrictEqual([project])
  })

  test('本人のプロジェクトを指定して開始すると記録の所属をJSONで返します', async () => {
    const projectId = await arrangeRegisteredProjectId()

    const response = await プロジェクトを指定して開始を求める(projectId)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
    response.json().should.have.property('projectId', projectId)
  })

  test('他の利用者のプロジェクトを指定して開始するとHTTP Not Foundを返します', async () => {
    const projectId = await arrangeRegisteredProjectId(認証済みのヘッダー('another-user'))

    const response = await プロジェクトを指定して開始を求める(projectId)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
  })

  test('二つのプロジェクトで開始し一方を終了すると一覧のJSONでは所属を保ったまま他方だけが記録中です', async () => {
    const 開発ID = await arrangeRegisteredProjectId()
    const 調査ID = await arrangeRegisteredProjectId(undefined, '調査')

    const 開発の記録ID = await 記録を開始する(開発ID)
    const 調査の記録ID = await 記録を開始する(調査ID)
    await 記録を終了する(調査の記録ID, 終了時刻)

    ;(await 記録一覧を取得する()).should.have.deep.members([
      { id: 開発の記録ID, projectId: 開発ID, endedAt: null },
      { id: 調査の記録ID, projectId: 調査ID, endedAt: 終了時刻のJSON },
    ])
  })

  // 07-接続-10 未指定の同時記録は未検証です。Nodeで記録IDを指定した終了と一覧を確認するときに解除します。
  test.skip('プロジェクト未指定で二件を開始すると指定した記録だけを終了でき他方は一覧で記録中のままです', async () => {
    const 先の記録ID = await 記録を開始する()
    const 後の記録ID = await 記録を開始する()

    await 記録を終了する(先の記録ID, 終了時刻)

    ;(await 記録一覧を取得する()).should.have.deep.members([
      { id: 先の記録ID, projectId: null, endedAt: 終了時刻のJSON },
      { id: 後の記録ID, projectId: null, endedAt: null },
    ])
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

  test('同じ利用者でも別に起動したアプリの一覧JSONには元のアプリで登録したプロジェクトは含まれません', async () => {
    /** 独立した二つのアプリに、同じ本人としてアクセスする資格情報。 */
    const headers = 認証済みのヘッダー()
    await arrangeRegisteredProject(headers)
    await withIndependentApp(async independentApp => {
      /** 元のアプリとは別の保存先から取得する一覧応答。 */
      const response = await independentApp.inject({ method: 'GET', url: '/api/projects', headers })

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
      response.json().should.toStrictEqual([])
    })
  })

  test('同じ利用者でも、別に起動したアプリの一覧JSONには元のアプリで開始した記録は含まれません', async () => {
    /** 二つの独立したアプリに、同じ利用者としてアクセスするためのヘッダー。 */
    const headers = 認証済みのヘッダー()
    await arrangeStartedRecord(headers)
    await withIndependentApp(async independentApp => {
      /** 独立したアプリを同じ利用者で照会し、最初のアプリの記録が含まれるかを確かめる応答。 */
      const response = await independentApp.inject({ method: 'GET', url: '/api/time-records', headers })

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
      response.json<TimeRecordResponse[]>().should.deep.equal([])
    })
  })

  /**
   * 本人として開始APIを呼び、終了や一覧との照合に使う識別子が空でない文字列であることを確認します。
   * @param projectId 記録の所属先。省略時は未指定で開始します。
   * @returns 開始応答から読み取った記録IDを返すPromise。
   */
  async function 記録を開始する(projectId?: string) {
    const response = projectId === undefined
      ? await tested.inject({ method: 'POST', url: '/api/time-records/start', headers: 認証済みのヘッダー() })
      : await プロジェクトを指定して開始を求める(projectId)
    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
    const startedRecord = response.json<TimeRecordResponse>()
    startedRecord.should.have.property('id').that.is.a('string').and.not.equal('')
    return startedRecord.id
  }

  /**
   * 本人の記録を指定の時刻に終了します。
   * @param recordId 終了要求に使う記録の識別子。
   * @param endedAt 終了要求時にサーバーが参照する時刻。
   * @returns 終了APIの成功応答を確認するまでのPromise。
   */
  async function 記録を終了する(recordId: string, endedAt: typeof 終了時刻) {
    vi.setSystemTime(endedAt.epochMilliseconds)
    const response = await tested.inject({
      method: 'POST', url: '/api/time-records/' + recordId + '/end', headers: 認証済みのヘッダー(),
    })
    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  }

  /**
   * 本人の記録一覧を取得し、所属先の省略とnullを同じ未指定として扱います。
   * @returns 各記録の識別子と所属、終了状態を返すPromise。
   */
  async function 記録一覧を取得する() {
    const response = await tested.inject({ method: 'GET', url: '/api/time-records', headers: 認証済みのヘッダー() })
    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    return response.json<(TimeRecordResponse & { projectId?: string | null })[]>()
      .map(({ id, projectId, endedAt }) => ({ id, projectId: projectId ?? null, endedAt }))
  }

  /**
   * 元のアプリに開始済みの記録を用意します。
   * @param headers 元のアプリに記録を保存する利用者の要求ヘッダー。
   * @returns 元のアプリで記録が開始されたことの確認が完了するまでの待機処理。
   */
  async function arrangeStartedRecord(headers: ReturnType<typeof 認証済みのヘッダー>) {
    const response = await tested.inject({ method: 'POST', url: '/api/time-records/start', headers })
    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
  }

  /**
   * 元のアプリとは別の保存先を持つアプリを用意し、確認後に閉じます。
   * @param inspect 独立したアプリを使って検証する処理。
   * @returns 検証と独立したアプリの破棄が完了するまでの待機処理。
   */
  async function withIndependentApp(inspect: (app: FastifyInstance) => Promise<void>) {
    const independentApp = createTestApp()
    try {
      await inspect(independentApp)
    } finally {
      await independentApp.close()
    }
  }

  /**
   * 外部通信なしでテスト用の認証条件と実際の業務APIを検証できるアプリを用意します。
   * @returns テスト用の鍵取得先と実際の認証・業務操作を接続したアプリ。
   */
  function createTestApp() {
    return createApp(new GoogleIdTokenVerifier(googleIdTokenDefaults.clientId, async () => googleTokens.publicKeyResponse()))
  }

  /**
   * 利用者のプロジェクトを登録して識別子を返します。
   * @param headers 登録する利用者の要求ヘッダー。省略すると既定の本人を使います。
   * @param name 登録するプロジェクトの名前。省略時は開発。
   * @returns 登録応答に含まれる空でないプロジェクト識別子の待機処理。
   * @throws Error 登録応答に有効なプロジェクト識別子がない場合。
   */
  async function arrangeRegisteredProjectId(headers = 認証済みのヘッダー(), name?: string) {
    const response = await arrangeRegisteredProject(headers, name)
    const projectId = response.json<{ id: unknown }>().id
    if (typeof projectId !== 'string' || !/\S/.test(projectId)) throw new Error('プロジェクト登録応答に識別子がありません。')
    return projectId
  }

  /**
   * 利用者の元のアプリにプロジェクトを登録しておきます。
   * @param headers プロジェクトを登録する本人の要求ヘッダー。
   * @param name 登録する名前。省略時は開発。
   * @returns 登録成功が確認済みのHTTP応答の待機処理。
   */
  async function arrangeRegisteredProject(headers: ReturnType<typeof 認証済みのヘッダー>, name = '開発') {
    const response = await tested.inject({
      method: 'POST', url: '/api/projects', headers, payload: { name },
    })
    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
    return response
  }

  /**
   * 認証済みの利用者として、指定したIDで記録の開始を要求します。
   * @param projectId 開始要求に含める所属先の識別子。
   * @returns 記録の開始要求へのHTTP応答の待機処理。
   */
  function プロジェクトを指定して開始を求める(projectId: string) {
    return tested.inject({
      method: 'POST', url: '/api/time-records/start', headers: 認証済みのヘッダー(), payload: { projectId },
    })
  }

  /**
   * 指定した利用者用の署名済み資格情報と、更新要求に必要な同一オリジンの値を用意します。
   * @param subject Google ID トークンの sub で識別する利用者。
   * @returns 認証情報と同一オリジンの値を含む要求ヘッダー。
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
