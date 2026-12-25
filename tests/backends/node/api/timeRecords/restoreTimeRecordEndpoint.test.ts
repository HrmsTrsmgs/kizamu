import { constants as HttpStatus } from 'node:http2'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { describe, test } from 'vitest'
import {
  deleteFromSameOrigin, postFromSameOrigin, postWithFetchSite, postWithoutAuthorization, setupTimeRecordEndpointTests,
  記録ID, 別の記録ID, 開始時刻, 終了時刻,
} from './timeRecordEndpointTestSupport.js'

/** 復元APIを登録し、利用者別の保存内容とHTTP応答を同じテストで観測する環境。 */
const api = setupTimeRecordEndpointTests()
/** 削除してから復元を要求する終了済みの記録。 */
const 記録 = new TimeRecord(記録ID, 開始時刻, 終了時刻)
/** 復元を要求する記録と識別子だけが異なる終了済みの記録。 */
const 別の記録 = new TimeRecord(別の記録ID, 開始時刻, 終了時刻)
/** 固定した記録IDを指定する復元要求の経路。 */
const 復元API = `/api/time-records/${記録ID}/restore`

describe('記録の復元API', () => {
  // [記録の削除・HTTP 7] 記録の復元APIを追加するときに解除します。
  test.skip('削除した記録を元に戻すと HTTP No Content が返り所有者の記録に戻ります', async () => {
    await arrangeDeletedRecord(記録)

    const response = await postFromSameOrigin(api.app, 復元API)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NO_CONTENT)
    ;(await api.repository().all()).should.toStrictEqual([記録])
  })

  // [記録の削除・HTTP 8] 復元の対象を直近の削除一件に限るときに、HTTP 7の後で解除します。
  test.skip('直近に削除した記録ではない記録の復元を要求すると HTTP Not Found が返り記録は戻りません', async () => {
    await arrangeDeletedRecord(記録)
    await arrangeDeletedRecord(別の記録)

    const response = await postFromSameOrigin(api.app, 復元API)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
    ;(await api.repository().all()).should.toStrictEqual([])
  })

  // [記録の削除・HTTP 9] 他人が削除した記録を復元の対象外にするときに、HTTP 7の後で解除します。
  test.skip('別の利用者が削除した記録の復元を要求すると HTTP Not Found が返り記録は戻りません', async () => {
    await arrangeDeletedRecord(記録, 'first-user')

    const response = await postFromSameOrigin(api.app, 復元API, 'second-user')

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
    ;(await api.repository('first-user').all()).should.toStrictEqual([])
    ;(await api.repository('second-user').all()).should.toStrictEqual([])
  })

  // [記録の削除・HTTP 10] 記録の復元APIで同じプロジェクトの記録との重なりを拒否するときに解除します。
  test.skip('同じプロジェクトの別の記録と時間が重なる記録の復元を要求すると HTTP Conflict が返り既存の記録は変わりません', async () => {
    const 開発 = new Project('開発', 'development')
    const 重なる記録 = new TimeRecord(別の記録ID, 開始時刻.add({ minutes: 30 }), null, 開発)
    await arrangeDeletedRecord(記録.assignProject(開発))
    await api.arrangeSavedRecords(重なる記録)

    const response = await postFromSameOrigin(api.app, 復元API)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CONFLICT)
    ;(await api.repository().all()).should.toStrictEqual([重なる記録])
  })

  // [記録の削除・HTTP 11] 記録の復元APIに認証を適用するときに解除します。
  test.skip('認証情報なしで記録の復元を要求すると HTTP Unauthorized が返り記録は戻りません', async () => {
    await arrangeDeletedRecord(記録)

    const response = await postWithoutAuthorization(api.app, 復元API)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
    ;(await api.repository().all()).should.toStrictEqual([])
  })

  // [記録の削除・HTTP 12] 記録の復元APIに要求元の制限を適用するときに解除します。
  test.skip('復元APIは同一オリジンでない要求に HTTP Forbidden を返し保存状態を変えません', async () => {
    await arrangeDeletedRecord(記録)

    const response = await postWithFetchSite(api.app, 復元API, 'cross-site')

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
    ;(await api.repository().all()).should.toStrictEqual([])
  })

  /**
   * 指定の記録を保存し、削除APIで削除しておきます。削除できなければテストを失敗させます。
   * @param record 保存してから削除する記録。
   * @param user 記録を所有し、削除する利用者。省略時は既定の利用者。
   */
  async function arrangeDeletedRecord(record: TimeRecord, user?: string) {
    await (user === undefined ? api.arrangeSavedRecords(record) : api.arrangeSavedRecordsFor(user, record))
    const response = await deleteFromSameOrigin(api.app, `/api/time-records/${record.id}`, user)
    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NO_CONTENT)
  }
})
