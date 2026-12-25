import { constants as HttpStatus } from 'node:http2'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { describe, test } from 'vitest'
import { authorization } from '../authentication/endpointAuthenticationTestSupport.js'
import {
  deleteFromSameOrigin, postFromSameOrigin, setupTimeRecordEndpointTests,
  記録ID, 別の記録ID, 開始時刻, 終了時刻, type TimeRecordResponse,
} from './timeRecordEndpointTestSupport.js'

/** 削除APIを登録し、利用者別の保存内容とHTTP応答を同じテストで観測する環境。 */
const api = setupTimeRecordEndpointTests()
/** 削除の対象になる終了済みの記録。 */
const 記録 = new TimeRecord(記録ID, 開始時刻, 終了時刻)
/** 削除の対象と識別子だけが異なる終了済みの記録。 */
const 別の記録 = new TimeRecord(別の記録ID, 開始時刻, 終了時刻)
/** 固定した記録IDを指定する削除要求の経路。 */
const 削除API = `/api/time-records/${記録ID}`

describe('記録の削除API', () => {
  // [記録の削除・HTTP 1] 記録の削除APIを追加するときに解除します。
  test.skip('記録を削除すると HTTP No Content が返り所有者の記録からその記録だけがなくなります', async () => {
    await api.arrangeSavedRecords(記録, 別の記録)

    const response = await deleteFromSameOrigin(api.app, 削除API)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NO_CONTENT)
    ;(await api.repository().all()).should.toStrictEqual([別の記録])
  })

  // [記録の削除・HTTP 2] 記録の削除APIで進行中の記録を削除できるようにするときに解除します。
  test.skip('進行中の記録を削除した後は同じプロジェクトで新しい記録を開始できます', async () => {
    const projectId = 'development'
    await arrangeActiveRecordIn(projectId)

    const deleteResponse = await deleteFromSameOrigin(api.app, `/api/time-records/${別の記録ID}`)
    const startResponse = await postFromSameOrigin(api.app, '/api/time-records/start', undefined, { projectId })

    deleteResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_NO_CONTENT)
    startResponse.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
    ;(await api.repository().all()).map(({ id }) => id).should.deep.equal([startResponse.json<TimeRecordResponse>().id])
  })

  /**
   * 既定の利用者のプロジェクトに、別の記録IDを持つ進行中の記録が一件ある状態を用意します。
   * @param projectId 記録の所属先として登録するプロジェクトの識別子。
   */
  async function arrangeActiveRecordIn(projectId: string) {
    const project = new Project('開発', projectId)
    api.arrangeSavedProject(project)
    await api.arrangeSavedRecords(new TimeRecord(別の記録ID, 開始時刻, null, project))
  }

  // [記録の削除・HTTP 3] 記録の削除APIで他人の記録を対象外にするときに、HTTP 1の後で解除します。
  test.skip('別の利用者が記録の削除を要求すると HTTP Not Found が返り所有者の記録は変わりません', async () => {
    await api.arrangeSavedRecordsFor('first-user', 記録)

    const response = await deleteFromSameOrigin(api.app, 削除API, 'second-user')

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
    ;(await api.repository('first-user').all()).should.toStrictEqual([記録])
  })

  // [記録の削除・HTTP 4] 記録の削除APIで存在しない記録を扱うときに、HTTP 1の後で解除します。
  test.skip('所有者が保存先にない記録の削除を要求すると HTTP Not Found が返り元の記録は変わりません', async () => {
    await api.arrangeSavedRecords(別の記録)

    const response = await deleteFromSameOrigin(api.app, 削除API)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
    ;(await api.repository().all()).should.toStrictEqual([別の記録])
  })

  // [記録の削除・HTTP 5] 記録の削除APIに認証を適用するときに解除します。
  test.skip('認証情報なしで記録の削除を要求すると HTTP Unauthorized が返り所有者の記録は変わりません', async () => {
    await api.arrangeSavedRecords(記録)

    const response = await api.app.inject({
      method: 'DELETE', url: 削除API, headers: { 'sec-fetch-site': 'same-origin' },
    })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
    ;(await api.repository().all()).should.toStrictEqual([記録])
  })

  // [記録の削除・HTTP 6] 記録の削除APIに要求元の制限を適用するときに解除します。
  test.skip('削除APIは同一オリジンでない要求に HTTP Forbidden を返し保存状態を変えません', async () => {
    await api.arrangeSavedRecords(記録)

    const response = await api.app.inject({
      method: 'DELETE', url: 削除API, headers: { authorization: authorization(), 'sec-fetch-site': 'cross-site' },
    })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
    ;(await api.repository().all()).should.toStrictEqual([記録])
  })
})
