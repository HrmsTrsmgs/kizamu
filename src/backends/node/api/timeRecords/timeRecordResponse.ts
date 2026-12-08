import type { TimeRecordListResponse, TimeRecordResponse } from 'kizamu-api-typescript'
import { transformInto } from '@typesugar/mapper'
import type { TimeRecord } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'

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
 * 作業記録から一覧応答を作り、所属先の識別子を加えます。
 * @param record 処理の対象となる一件の時間記録。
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
 */
function formatInstant(instant: Temporal.Instant): string {
  return instant.toString({ fractionalSecondDigits: 3 })
}
