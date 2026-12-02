import { transformInto } from '@typesugar/mapper'
import type { TimeRecord } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'

/** 開始・終了・一覧の応答に載せる作業記録。 */
type TimeRecordResponse = {
  /** 終了要求で対象を指定するための記録 ID。 */
  id: string
  /** 開始した瞬間を UTC のミリ秒精度で表した文字列。 */
  startedAt: string
  /** 終了した瞬間を UTC のミリ秒精度で表した文字列。記録中は null。 */
  endedAt: string | null
}

/**
 * 作業記録から ID と開始・終了時刻を取り出し、HTTP 応答用の表現に変換します。
 * @param record 処理の対象となる一件の時間記録。
 */
export function toTimeRecordResponse(record: TimeRecord): TimeRecordResponse {
  return transformInto<TimeRecord, TimeRecordResponse>(record, {
    compute: {
      startedAt: ({ startedAt }) => formatInstant(startedAt),
      endedAt: ({ endedAt }) => endedAt === null ? null : formatInstant(endedAt),
    },
  })
}

/**
 * 瞬間を UTC の文字列に変換し、小数秒を3桁にそろえます。
 * @param instant API 応答用の文字列に変換する絶対時刻。
 */
function formatInstant(instant: Temporal.Instant): string {
  return instant.toString({ fractionalSecondDigits: 3 })
}
