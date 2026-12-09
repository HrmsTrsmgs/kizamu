import type { TimeRecordListResponse, TimeRecordResponse } from 'kizamu-api-typescript'
import { transformInto } from '@typesugar/mapper'
import type { TimeRecord } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'

/**
 * 作業記録を HTTP 応答形式で表します。
 * @param record 処理の対象となる一件の時間記録。
 * @returns 識別子と UTC 表記の開始・終了時刻を含む応答データ。記録中の終了時刻は null。
 */
export function toTimeRecordResponse(record: TimeRecord): TimeRecordResponse {
  return transformInto<TimeRecord, TimeRecordResponse>(record, {
    compute: {
      /**
       * 開始時刻を応答用の表記に変換します。
       * @param record 開始時刻を取り出す時間記録。
       * @returns UTC 表記の開始時刻。
       */
      startedAt: ({ startedAt }) => formatInstant(startedAt),
      /**
       * 記録中の区別を保ったまま終了時刻を応答用の表記に変換します。
       * @param record 終了時刻を取り出す時間記録。
       * @returns UTC 表記の終了時刻。記録中の場合は null。
       */
      endedAt: ({ endedAt }) => endedAt === null ? null : formatInstant(endedAt),
    },
  })
}

/**
 * 作業記録を所属情報付きの一覧応答形式で表します。
 * @param record 処理の対象となる一件の時間記録。
 * @returns 記録の識別子・時刻と所属識別子の項目を持つ一覧の要素。所属識別子がない場合は projectId が undefined となり、JSON 化すると項目自体が省略されます。
 */
export function toTimeRecordListResponse(record: TimeRecord): TimeRecordListResponse {
  return {
    ...toTimeRecordResponse(record),
    projectId: record.project?.id,
  }
}

/**
 * 瞬間を UTC の文字列に変換し、小数秒を3桁にそろえます。
 * @param instant API 応答用の文字列に変換する絶対時刻。
 * @returns 小数秒3桁の UTC 時刻文字列。
 */
function formatInstant(instant: Temporal.Instant): string {
  return instant.toString({ fractionalSecondDigits: 3 })
}
