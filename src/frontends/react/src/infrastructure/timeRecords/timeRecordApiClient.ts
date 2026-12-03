import { requestAuthenticatedJson } from '../authentication/authenticatedJsonApiClient'
import type { TimeRecordGateway } from '../../presentation/timeRecords/timeRecordGateway'
import { readTimeRecordListResponse, readTimeRecordResponse } from './timeRecordResponse'

/**
 * 指定したトークンの利用者に対する一覧取得・開始・終了の接続先を作ります。
 * @param token 認証結果として Google から受け取る ID トークン。
 */
export function createTimeRecordApiClient(token: string): TimeRecordGateway {
  return {
    /** 取得した JSON を応答順に作業記録へ復元します。 */
    async getTimeRecords() {
      /** 一覧全体を検証する前の JSON 応答。 */
      const body = await requestAuthenticatedJson('/api/time-records', token)
      return readTimeRecordListResponse(body)
    },
    /** 新しい記録の開始を要求し、サーバーが返した記録を取得します。 */
    startTimeRecord() {
      return postTimeRecord('/api/time-records/start', token)
    },
    /**
     * 指定した記録の終了を要求します。別の ID や未終了の応答はエラーにします。
     * @param target 終了させる時間記録。
     */
    async endTimeRecord(target) {
      /** 終了要求の対象と終了状態を照合するための、サーバーが返した記録。 */
      const record = await postTimeRecord(`/api/time-records/${target.id}/end`, token)
      if (record.id !== target.id || record.isRecording) {
        throw new Error()
      }
      return record
    },
  }
}

/**
 * 本文なしの POST を認証付きで送り、一件の作業記録として応答を読み取ります。
 * @param path 呼び出す API のパス。
 * @param token 認証結果として Google から受け取る ID トークン。
 */
async function postTimeRecord(path: string, token: string) {
  /** 記録の識別子と時刻を検証する前の POST 応答。 */
  const body = await requestAuthenticatedJson(path, token, { method: 'POST' })
  return readTimeRecordResponse(body)
}
