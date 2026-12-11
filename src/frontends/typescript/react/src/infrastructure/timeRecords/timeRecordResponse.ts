import type { TimeRecordResponse } from 'kizamu-api-typescript'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord } from 'kizamu-domain-typescript'

/**
 * 一覧応答に含まれる作業記録を取得します。不正な要素があれば一覧全体の取得に失敗します。
 * @param body 応答の形式を検査する前の JSON 値。
 * @returns すべての要素を作業記録へ復元した、応答順の配列。
 * @throws 本文が記録の配列でないか、要素の必須項目・型・日時に不正がある場合。
 */
export function readTimeRecordListResponse(body: unknown): TimeRecord[] {
  if (!Array.isArray(body) || !body.every(isTimeRecordResponse)) {
    throw new Error()
  }
  return body.map(toTimeRecord)
}

/**
 * 一件の JSON 応答を記録に復元します。必須項目や日時が不正なら例外になります。
 * @param body 応答の形式を検査する前の JSON 値。
 * @returns 応答に含まれる識別子と日時から復元した一件の作業記録。
 * @throws 必須項目・型・日時に不正がある場合。
 */
export function readTimeRecordResponse(body: unknown): TimeRecord {
  if (!isTimeRecordResponse(body)) {
    throw new Error()
  }
  return toTimeRecord(body)
}

/**
 * 時間記録の応答として必要な項目の有無と型を判定します。
 * @param value 時間記録の応答形式を満たすか調べる値。
 * @returns 識別子・開始時刻が文字列であり、終了時刻が文字列または null の場合は true。日時の解析結果は保証しません。
 */
function isTimeRecordResponse(value: unknown): value is TimeRecordResponse {
  return typeof value === 'object'
    && value !== null
    && 'id' in value
    && typeof value.id === 'string'
    && 'startedAt' in value
    && typeof value.startedAt === 'string'
    && 'endedAt' in value
    && (typeof value.endedAt === 'string' || value.endedAt === null)
}

/**
 * 開始と終了の日時文字列を日時点に変換し、未終了を表す null は維持します。
 * @param response 識別子と開始・終了時刻の項目および型を検査済みの記録応答。
 * @returns 識別子を維持し、日時を絶対時刻に変換した作業記録。
 * @throws 日時文字列を有効な絶対時刻に変換できない場合。
 */
function toTimeRecord({ id, startedAt, endedAt }: TimeRecordResponse): TimeRecord {
  return new TimeRecord(
    id,
    Temporal.Instant.from(startedAt),
    endedAt === null ? null : Temporal.Instant.from(endedAt),
  )
}
