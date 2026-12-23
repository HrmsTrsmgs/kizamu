import { requestAuthenticated, requestAuthenticatedJson } from '../authentication/authenticatedJsonApiClient'
import type { TimeRecordGateway } from '../../presentation/timeRecords/timeRecordGateway'
import { readTimeRecordListResponse, readTimeRecordResponse } from './timeRecordResponse'

/**
 * 指定したトークンの利用者に対する一覧取得・開始・終了・削除・復元の接続先を作ります。
 * 各操作は、HTTP 401 で再認証が必要な場合は AuthenticationRequiredError で、それ以外の通信・応答形式の失敗は通常の例外で Promise が拒否されます。
 * @param token 認証結果として Google から受け取る ID トークン。
 * @returns このトークンで作業記録の取得、開始、終了、削除、復元を要求する接続先。
 */
export function createTimeRecordApiClient(token: string): TimeRecordGateway {
  return {
    /**
     * ログイン中の利用者の作業記録一覧を取得します。
     * @returns サーバーの応答順の作業記録一覧を返す Promise。通信・応答形式の失敗は拒否で伝えます。
     */
    async getTimeRecords() {
      /** 一覧全体を検証する前の JSON 応答。 */
      const body = await requestAuthenticatedJson('/api/time-records', token)
      return readTimeRecordListResponse(body)
    },
    /**
     * 所属未指定の作業記録の開始を要求します。現在は所属先を指定した開始に対応していません。
     * @returns サーバーで開始が確定した作業記録を返す Promise。
     */
    startTimeRecord() {
      return postTimeRecord('/api/time-records/start', token)
    },
    /**
     * 指定した記録の終了を要求します。別の ID や未終了の応答はエラーにします。
     * @param target 終了させる時間記録。
     * @returns 対象と同じ ID を持つ終了済みの記録を返す Promise。識別子や終了状態の不一致は拒否で伝えます。
     */
    async endTimeRecord(target) {
      /** 終了要求の対象と終了状態を照合するための、サーバーが返した記録。 */
      const record = await postTimeRecord(`/api/time-records/${target.id}/end`, token)
      if (record.id !== target.id || record.isRecording) {
        throw new Error()
      }
      return record
    },
    /**
     * 指定した記録の削除を要求します。成功応答は本文を読まずに完了として扱います。
     * @param target 削除する時間記録。
     * @returns サーバーが削除を受理した時点で解決する Promise。再認証や失敗は拒否で伝えます。
     */
    async deleteTimeRecord(target) {
      await requestAuthenticated(`/api/time-records/${target.id}`, token, { method: 'DELETE' })
    },
    /**
     * 直近に削除した記録の復元を要求します。成功応答は本文を読まずに完了として扱います。
     * @param target 元に戻す時間記録。
     * @returns サーバーが復元を受理した時点で解決する Promise。再認証や失敗は拒否で伝えます。
     */
    async restoreTimeRecord(target) {
      await requestAuthenticated(`/api/time-records/${target.id}/restore`, token, { method: 'POST' })
    },
  }
}

/**
 * 指定した API への本文なしの認証付き POST 要求の結果として、一件の作業記録を取得します。
 * @param path 呼び出す API のパス。
 * @param token 認証結果として Google から受け取る ID トークン。
 * @returns サーバーの応答を復元した作業記録を返す Promise。再認証が必要なら AuthenticationRequiredError、それ以外の通信や応答の変換に失敗した場合は別の例外で拒否されます。
 */
async function postTimeRecord(path: string, token: string) {
  /** 記録の識別子と時刻を検証する前の POST 応答。 */
  const body = await requestAuthenticatedJson(path, token, { method: 'POST' })
  return readTimeRecordResponse(body)
}
