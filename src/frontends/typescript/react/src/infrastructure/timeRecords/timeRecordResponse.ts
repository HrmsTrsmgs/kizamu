import { Temporal } from 'temporal-polyfill'
import { TimeRecord } from 'kizamu-domain-typescript'

/** 記録 API の JSON に必要な識別子と日時の表現。 */
type TimeRecordResponse = {
  /** 開始から終了まで同じ記録を特定する識別子。 */
  id: string
  /** 開始を表す日時文字列。復元時に日時点として解析します。 */
  startedAt: string
  /** 終了を表す日時文字列。進行中の記録では明示的に null を受け取ります。 */
  endedAt: string | null
}

/**
 * 一覧応答のすべての要素を検証し、応答順で記録に復元します。不正な要素があれば一覧の読み取りは失敗します。
 * @param body 応答の形式を検査する前の JSON 値。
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
 */
export function readTimeRecordResponse(body: unknown): TimeRecord {
  if (!isTimeRecordResponse(body)) {
    throw new Error()
  }
  return toTimeRecord(body)
}

/**
 * 日時を解析する前に、識別子・開始・終了の各項目が存在し、期待する型か確認します。
 * @param value 時間記録の応答形式を満たすか調べる値。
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

/** 開始と終了の日時文字列を日時点に変換し、未終了を表す null は維持します。 */
function toTimeRecord({ id, startedAt, endedAt }: TimeRecordResponse): TimeRecord {
  return new TimeRecord(
    id,
    Temporal.Instant.from(startedAt),
    endedAt === null ? null : Temporal.Instant.from(endedAt),
  )
}
