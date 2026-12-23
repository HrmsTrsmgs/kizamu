import { constants as HttpStatus } from 'node:http2'
import { TimeRecord } from 'kizamu-domain-typescript'
import { beforeEach, describe, test, vi } from 'vitest'
import { arrangeNextUnidentifiedUser, authorization } from '../authentication/endpointAuthenticationTestSupport.js'
import {
  postFromSameOrigin, postWithFetchSite,
  setupTimeRecordEndpointTests, 記録ID, 別の記録ID, 開始時刻, 開始時刻のJSON, 終了時刻, 終了時刻のJSON, type TimeRecordResponse,
} from './timeRecordEndpointTestSupport.js'

/** 終了APIを登録し、利用者別の保存内容とHTTP応答を同じテストで観測する環境。 */
const api = setupTimeRecordEndpointTests()
/** 本人の保存先に追加しておく、終了操作の対象となる未終了記録。 */
const 記録 = TimeRecord.start(記録ID, 開始時刻)
/** 終了の重複要求で競合を発生させるため、同じIDで終了時刻を持たせた記録。 */
const 終了済みの記録 = new TimeRecord(記録.id, 開始時刻, 終了時刻)
/** 重複要求が他の作業に影響しないことを確認する、別の未終了記録。 */
const 別の記録 = TimeRecord.start(別の記録ID, 開始時刻.add({
  /** テストで基準時刻をずらす分数。 */
  minutes: 30
}))
/** 固定した記録IDを指定する終了要求の経路。 */
const 終了API = `/api/time-records/${記録ID}/end`

describe('記録中の作業が保存済みのとき', () => {
  beforeEach(async () => {
    await api.arrangeSavedRecords(記録)
  })

  test.each([
    {
      /** テスト結果に表示する入力条件。 */
      condition: '認証情報なし',
      /** 認証条件を再現するためにテスト要求へ付ける HTTP ヘッダー。 */
      headers: {}
    },
    {
      /** テスト結果に表示する入力条件。 */
      condition: '検証で本人を特定できなかった認証情報',
      /** 認証条件を再現するためにテスト要求へ付ける HTTP ヘッダー。 */
      headers: {
        /** 要求に付ける Authorization ヘッダーの値。 */
        authorization: authorization()
      }
    },
  ])(
    '$conditionで記録の終了を要求すると HTTP Unauthorized が返り、所有者の記録は変わりません',
    async ({ headers }) => {
      arrangeNextUnidentifiedUser(api.verifyToken)

      /** 認証できなかった終了要求の結果。所有者の保存内容と合わせて確認します。 */
      const response = await api.app.inject({
        method: 'POST', url: 終了API,
        headers: { 'sec-fetch-site': 'same-origin', ...headers },
      })

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
      ;(await api.repository().all()).should.toStrictEqual([記録])
    },
  )

  test('記録を終了すると HTTP OK と終了した記録のJSONが返されます', async () => {
    arrangeCurrentTime(終了時刻)

    /** 同一オリジンから認証して終了したときの、終了時刻を含む応答。 */
    const response = await postFromSameOrigin(api.app, 終了API)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    response.json<TimeRecordResponse>().should.deep.equal({
      /** 時間記録の識別子。 */
      id: 記録.id,
      /** この記録の開始時刻を表す応答項目。 */
      startedAt: 開始時刻のJSON,
      /** この記録の終了時刻。記録中は null。 */
      endedAt: 終了時刻のJSON,
    })
  })

  test('終了APIは同一オリジンでない要求に本人確認の前に HTTP Forbidden を返し保存状態を変えません', async () => {
    /** 別オリジンからの終了要求に対する拒否応答。 */
    const response = await postWithFetchSite(api.app, 終了API, 'cross-site')

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
    api.verifyToken.should.not.toHaveBeenCalled()
    ;(await api.repository().all()).should.toStrictEqual([記録])
  })

  test('所有者が保存先にない記録の終了を要求すると HTTP Not Found が返り元の記録は変わりません', async () => {
    /** 形式は有効でも所有者の保存先には追加していない識別子。 */
    const 不在の記録ID = '00000000-0000-0000-0000-000000000000'
    /** 所有者の保存先に存在しないIDを指定したときの応答。 */
    const response = await postFromSameOrigin(api.app, `/api/time-records/${不在の記録ID}/end`)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
    ;(await api.repository().all()).should.toStrictEqual([記録])
  })

  test('終了時の予期しない保存障害は状態の衝突ではなく HTTP Internal Server Error になります', async () => {
    /** テスト後に元へ戻す保存処理。 */
    const 保存障害 = arrangeUnexpectedStorageFailure()

    try {
      /** 更新処理で予期しない例外が発生したときのHTTP応答。 */
      const response = await postFromSameOrigin(api.app, 終了API)

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_INTERNAL_SERVER_ERROR)
    } finally {
      保存障害.mockRestore()
    }
  })

  /**
   * 次の保存要求だけが予期しない例外で失敗する状態を用意します。
   * @returns 保存処理の差し替えを解除するためにも使うスパイ。
   */
  function arrangeUnexpectedStorageFailure() {
    return vi.spyOn(api.repository(), 'update')
      .mockImplementationOnce(() => { throw new Error('storage failure') })
  }
})

test('終了済みの記録の終了を再び要求すると HTTP Conflict が返り保存済みの記録は変わりません', async () => {
  await api.arrangeSavedRecords(終了済みの記録, 別の記録)
  arrangeCurrentTime(終了時刻.add({ minutes: 30 }))

  /** 保存済みの終了時刻を持つ記録にもう一度終了を要求した結果。 */
  const response = await postFromSameOrigin(api.app, 終了API)

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CONFLICT)
  ;(await api.repository().all()).should.have.deep.members([終了済みの記録, 別の記録])
})

test('他の利用者が記録の終了を要求すると HTTP Not Found が返り、所有者の記録は変わりません', async () => {
  await api.arrangeSavedRecordsFor('first-user', 記録)

  /** 他の利用者の資格情報で本人の記録IDを指定したときの応答。 */
  const response = await postFromSameOrigin(api.app, 終了API, 'second-user')

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
  ;(await api.repository('first-user').all()).should.toStrictEqual([記録])
})

/**
 * 次の要求の現在時刻を設定します。
 * @param instant 次の記録操作で参照する現在時刻。
 */
function arrangeCurrentTime(instant: typeof 開始時刻) {
  vi.setSystemTime(instant.epochMilliseconds)
}
