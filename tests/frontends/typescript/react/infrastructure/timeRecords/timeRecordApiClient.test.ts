import { constants as HttpStatus } from 'node:http2'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { describe, it } from 'vitest'
import { setupFetchMock } from '../fetchMock'
import { AuthenticationRequiredError } from '../../../../../../src/frontends/typescript/react/src/presentation/authentication/authenticationRequiredError'
import { readFetchRequest } from '../httpRequest'
import { createTimeRecordApiClient } from '../../../../../../src/frontends/typescript/react/src/infrastructure/timeRecords/timeRecordApiClient'
import type { TimeRecordGateway } from '../../../../../../src/frontends/typescript/react/src/presentation/timeRecords/timeRecordGateway'
import { Temporal } from 'temporal-polyfill'

/** 要求の対象と応答で同じ記録を指す ID。 */
const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
/** 別の記録の終了結果が返る場合を作る比較用 ID。 */
const 次の記録ID = '019cdeac-b600-7000-8000-000000000002'
/** 開始応答を復元した日時点と照合する文字列。 */
const 開始時刻 = '2026-08-01T09:00:00Z'
/** 終了を確認できた応答で使用する日時文字列。 */
const 終了時刻 = '2026-08-01T10:30:00Z'
/** 終了時刻を明示的に null とした正常な開始応答。 */
const 記録中の応答 = {
  /** 時間記録の識別子。 */
  id: 記録ID,
  /** この記録の開始時刻を表す応答項目。 */
  startedAt: 開始時刻,
  /** この記録の終了時刻。記録中は null。 */
  endedAt: null
}
/** 要求した ID と確定した終了時刻を含む正常な終了応答。 */
const 終了済みの応答 = {
  /** 時間記録の識別子。 */
  id: 記録ID,
  /** この記録の開始時刻を表す応答項目。 */
  startedAt: 開始時刻,
  /** この記録の終了時刻。記録中は null。 */
  endedAt: 終了時刻
}
/** 必須の終了時刻プロパティを省略した不正な応答。 */
const 終了時刻のない応答 = {
  /** 時間記録の識別子。 */
  id: 記録ID,
  /** この記録の開始時刻を表す応答項目。 */
  startedAt: 開始時刻
}
/** 終了や削除の要求対象に渡し、開始応答の復元結果とも比較する記録。 */
const 記録中の記録 = TimeRecord.start(記録ID, Temporal.Instant.from(開始時刻))
/** テスト用トークンで作成した記録 API クライアント。 */
const tested = createTimeRecordApiClient('id-token')

/** 各 API 操作と対応する要求・応答の組。 */
type TimeRecordRequestCase = {
  /** 失敗した操作を特定するためのケース名。 */
  name: string
  /** 対象サービスで一覧取得・開始・終了のいずれかを実行します。 */
  operation: (/** テストする時間記録 API クライアント。 */ service: TimeRecordGateway) => Promise<unknown>
  /** 操作が要求を送るべき相対 URL。 */
  path: string
  /** この要求に期待する HTTP メソッド。 */
  method: string
  /** その操作の正常な戻り値を作るために返す JSON。 */
  response: unknown
}

/** 三つの公開操作の要求先・メソッド・正常応答を対応づけた表。 */
const 記録APIの操作: readonly TimeRecordRequestCase[] = [
  {
    name: '記録一覧の取得',
    /**
     * 指定の通信サービスで記録の一覧取得を要求します。
     * @returns 一覧取得・復元の結果を返すPromise。
     */
    operation:
      /** @param service テストする時間記録 API クライアント。 */
      service => service.getTimeRecords(),
    path: '/api/time-records',
    method: 'GET',
    response: [記録中の応答],
  },
  {
    name: '記録の開始',
    /**
     * 指定の通信サービスで記録の開始を要求します。
     * @returns 開始要求に対する記録の復元結果を返すPromise。
     */
    operation:
      /** @param service テストする時間記録 API クライアント。 */
      service => service.startTimeRecord(),
    path: '/api/time-records/start',
    method: 'POST',
    response: 記録中の応答,
  },
  {
    name: '記録の終了',
    /**
     * 保持している進行中の記録を対象に終了を要求します。
     * @returns 終了要求に対する記録の復元結果を返すPromise。
     */
    operation:
      /** @param service テストする時間記録 API クライアント。 */
      service => service.endTimeRecord(記録中の記録),
    path: `/api/time-records/${記録ID}/end`,
    method: 'POST',
    response: 終了済みの応答,
  },
]

describe('timeRecordApiClient', () => {
  /** ネットワークを使わず、要求内容を収集し指定したHTTP応答を返すモック。 */
  const http = setupFetchMock()

  describe.each(記録APIの操作)('$name', ({ operation, path, method, response }) => {
    it('操作に対応するURLとHTTPメソッドでBearer形式のIDトークンを送ります', async () => {
      http.arrangeJsonResponse(response)

      await operation(tested)

      http.request.should.have.callCount(1)
      readFetchRequest(http.request.mock.calls[0]).should.include({
        /** API クライアントが要求を送る URL。 */
        url: path,
        /** API クライアントの要求で使う HTTP メソッド。 */
        method,
        /** 要求に付ける Authorization ヘッダーの値。 */
        authorization: 'Bearer id-token'
      })
    })

    it('HTTP401の応答なら再ログインが必要なことを呼び出し元へ通知します', async () => {
      http.arrangeJsonResponse(response, HttpStatus.HTTP_STATUS_UNAUTHORIZED)

      await operation(tested).should.rejects.toThrow(AuthenticationRequiredError)
    })

    it('応答がHTTP Forbiddenなら本文が有効なJSONでも再ログイン以外のエラーを返します', async () => {
      http.arrangeJsonResponse(response, HttpStatus.HTTP_STATUS_FORBIDDEN)

      /** 同じ拒否理由を通常の失敗と再認証の両面から調べるため保持する Promise。 */
      const 操作 = operation(tested)

      await 操作.should.rejects.toThrow()
      await 操作.should.rejects.not.toThrow(AuthenticationRequiredError)
    })
  })

  it('一覧APIの応答を復元したTimeRecordの一覧として返します', async () => {
    http.arrangeJsonResponse([記録中の応答])

    ;(await tested.getTimeRecords()).should.toStrictEqual([記録中の記録])
  })

  // 07-通信-02 一覧での所属の復元は未検証です。Reactの通信クライアントで記録ごとの所属を確認するときに解除します。
  it.skip('一覧JSONでは記録ごとにprojectIdで所属を区別しnullと省略は未指定になります', async () => {
    const { nullの記録ID, 省略した記録ID } = arrangeProjectListJsonResponse('development', 'research')

    const 記録 = await tested.getTimeRecords()

    記録.map(({ id, project }) => ({ id, projectId: project ? project.id : null })).should.have.deep.members([
      { id: 記録ID, projectId: 'development' },
      { id: 次の記録ID, projectId: 'research' },
      { id: nullの記録ID, projectId: null },
      { id: 省略した記録ID, projectId: null },
    ])
  })

  /**
   * 二つの所属と、所属のnullと省略をそれぞれ別の記録として返す一覧を用意します。
   * @param developmentId 通常の記録IDに対応する開発プロジェクトの識別子。
   * @param researchId 次の記録IDに対応する調査プロジェクトの識別子。
   * @returns 所属の値がnullの記録と、所属の項目を省略した記録の識別子。
   */
  function arrangeProjectListJsonResponse(developmentId: string, researchId: string) {
    const nullの記録ID = '019cdeac-b600-7000-8000-000000000003'
    const 省略した記録ID = '019cdeac-b600-7000-8000-000000000004'
    http.arrangeJsonResponse([
      { ...終了済みの応答, projectId: developmentId },
      { ...終了済みの応答, id: 次の記録ID, projectId: researchId },
      { ...終了済みの応答, id: nullの記録ID, projectId: null },
      { ...終了済みの応答, id: 省略した記録ID },
    ])
    return { nullの記録ID, 省略した記録ID }
  }

  it('一覧APIでHTTP通信に成功してもJSONの変換に失敗した場合は呼び出し元にエラーを返します', async () => {
    http.arrangeJsonResponse([終了時刻のない応答])

    await tested.getTimeRecords().should.rejects.toThrow()
  })

  it('開始応答の識別子と開始時刻から記録中のTimeRecordを返します', async () => {
    http.arrangeJsonResponse(記録中の応答)

    ;(await tested.startTimeRecord()).should.toStrictEqual(記録中の記録)
  })

  // 07-通信-05 プロジェクト指定の開始要求は未検証です。Reactで送信先とJSONの所属を確認するときに解除します。
  it.skip('プロジェクトを指定して記録を開始すると識別子をJSONのprojectIdで送ります', async () => {
    arrangeProjectStartResponse('development')

    await tested.startTimeRecord(new Project('開発', 'development'))

    http.request.should.have.callCount(1)
    const request = readFetchRequest(http.request.mock.calls[0])
    request.should.include({
      url: '/api/time-records/start', method: 'POST', authorization: 'Bearer id-token', contentType: 'application/json',
    })
    JSON.parse(String(request.body)).should.deep.equal({ projectId: 'development' })
  })

  // 07-通信-06 プロジェクト指定の開始応答は未検証です。Reactで開始した記録の所属を確認するときに解除します。
  it.skip('指定と一致するprojectIdを持つJSON応答で開始した記録は指定と同じ識別子のプロジェクトに所属します', async () => {
    arrangeProjectStartResponse('development')

    const 記録 = await tested.startTimeRecord(new Project('開発', 'development'))

    記録.should.have.nested.property('project.id', 'development')
  })

  /**
   * 記録の開始要求に、指定した所属先の識別子を持つ進行中の記録を返します。
   * @param projectId 開始応答に含める所属先の識別子。
   */
  function arrangeProjectStartResponse(projectId: string) {
    http.arrangeJsonResponse({ ...記録中の応答, projectId }, HttpStatus.HTTP_STATUS_CREATED)
  }

  it('開始APIでHTTP通信に成功してもJSONの変換に失敗した場合は呼び出し元にエラーを返します', async () => {
    http.arrangeJsonResponse(終了時刻のない応答)

    await tested.startTimeRecord().should.rejects.toThrow()
  })

  it('終了応答の識別子と開始・終了時刻から終了済みのTimeRecordを返します', async () => {
    http.arrangeJsonResponse(終了済みの応答)

    ;(await tested.endTimeRecord(記録中の記録)).should.toStrictEqual(記録中の記録.end(Temporal.Instant.from(終了時刻)))
  })

  // 07-通信-04 終了時の所属の維持は未検証です。Reactで所属を含まない終了応答の変換を確認するときに解除します。
  it.skip('終了応答のJSONにprojectIdがなくても終了した記録は元のプロジェクトに所属します', async () => {
    http.arrangeJsonResponse(終了済みの応答)
    const 終了対象 = 記録中の記録.assignProject(new Project('開発', 'development'))

    const 終了後の記録 = await tested.endTimeRecord(終了対象)

    終了後の記録.should.have.property('endedAt').that.deep.equals(Temporal.Instant.from(終了時刻))
    終了後の記録.should.have.nested.property('project.id', 'development')
  })

  it('終了要求が成功しても応答の記録IDが指定と異なる場合は、呼び出し元にエラーを返します', async () => {
    http.arrangeJsonResponse({ ...終了済みの応答, id: 次の記録ID })

    await tested.endTimeRecord(記録中の記録).should.rejects.toThrow()
  })

  it('終了要求が成功しても応答の終了時刻がnullなら呼び出し元にエラーを返します', async () => {
    http.arrangeJsonResponse(記録中の応答)

    await tested.endTimeRecord(記録中の記録).should.rejects.toThrow()
  })

  // [記録の削除・画面の通信 1] timeRecordApiClientに記録の削除を追加するときに解除します。
  it.skip('記録の削除では指定した記録IDの記録APIへ認証付きのDELETE要求を送ります', async () => {
    http.arrangeResponse(null, HttpStatus.HTTP_STATUS_NO_CONTENT)

    await tested.deleteTimeRecord(記録中の記録)

    http.request.should.have.callCount(1)
    readFetchRequest(http.request.mock.calls[0]).should.include({
      url: `/api/time-records/${記録ID}`, method: 'DELETE', authorization: 'Bearer id-token',
    })
  })

  // [記録の削除・画面の通信 2] timeRecordApiClientに削除した記録の復元を追加するときに解除します。
  it.skip('削除した記録の復元では指定した記録IDの復元APIへ認証付きのPOST要求を送ります', async () => {
    http.arrangeResponse(null, HttpStatus.HTTP_STATUS_NO_CONTENT)

    await tested.restoreTimeRecord(記録中の記録)

    http.request.should.have.callCount(1)
    readFetchRequest(http.request.mock.calls[0]).should.include({
      url: `/api/time-records/${記録ID}/restore`, method: 'POST', authorization: 'Bearer id-token',
    })
  })

  // [記録の削除・画面の通信 3] timeRecordApiClientに記録の削除を追加するときに解除します。
  it.skip('記録の削除APIの応答がHTTP Not Foundなら再ログイン以外のエラーを返します', async () => {
    http.arrangeResponse(null, HttpStatus.HTTP_STATUS_NOT_FOUND)

    const 操作 = tested.deleteTimeRecord(記録中の記録)

    await 操作.should.rejects.toThrow()
    await 操作.should.rejects.not.toThrow(AuthenticationRequiredError)
    http.request.should.have.callCount(1)
  })

  // [記録の削除・画面の通信 4] timeRecordApiClientに記録の削除を追加するときに解除します。
  it.skip('記録の削除APIが認証を拒否すると再ログインが必要なことを呼び出し元へ通知します', async () => {
    http.arrangeResponse(null, HttpStatus.HTTP_STATUS_UNAUTHORIZED)

    await tested.deleteTimeRecord(記録中の記録).should.rejects.toThrow(AuthenticationRequiredError)
  })

  // [記録の削除・画面の通信 5] timeRecordApiClientに削除した記録の復元を追加するときに解除します。
  it.skip('記録の復元APIの応答がHTTP Conflictなら再ログイン以外のエラーを返します', async () => {
    http.arrangeResponse(null, HttpStatus.HTTP_STATUS_CONFLICT)

    const 操作 = tested.restoreTimeRecord(記録中の記録)

    await 操作.should.rejects.toThrow()
    await 操作.should.rejects.not.toThrow(AuthenticationRequiredError)
    http.request.should.have.callCount(1)
  })
})
