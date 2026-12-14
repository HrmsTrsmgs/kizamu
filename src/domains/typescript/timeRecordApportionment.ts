import { Temporal } from 'temporal-polyfill'
import type { TimeRecord } from './timeRecord.js'

/** 元の作業記録と、その記録に按分された時間です。 */
export interface TimeRecordApportionmentResult {
  /** 開始時刻と終了時刻を保持する元の作業記録です。 */
  readonly record: TimeRecord
  /** 重複区間の取り分を含む作業時間です。 */
  readonly duration: Temporal.Duration
}

/** 複数の作業記録が重なる区間を均等に按分します。 */
export class TimeRecordApportionment {
  /** 終了済みの作業記録ごとに按分後の時間を返します。 */
  static calculate(records: readonly TimeRecord[]): readonly TimeRecordApportionmentResult[] {
    const apportionedNanoseconds = records.map(() => 0n)
    const endedRecords = records.map((record, index) => {
      const endedAt = record.endedAt
      if (endedAt === null) throw new Error('終了済みの作業記録だけを按分できます。')
      return { record, index, endedAt }
    })
    const boundaries = [...new Set(endedRecords.flatMap(({ record, endedAt }) => [
      record.startedAt.epochNanoseconds,
      endedAt.epochNanoseconds,
    ]))].sort((left, right) => left < right ? -1 : left > right ? 1 : 0)

    for (const [index, intervalStart] of boundaries.slice(0, -1).entries()) {
      const intervalEnd = boundaries[index + 1]
      const activeRecordIndexes = endedRecords.flatMap(({ record, index: recordIndex, endedAt }) => {
        return record.startedAt.epochNanoseconds <= intervalStart
          && endedAt.epochNanoseconds >= intervalEnd
          ? [recordIndex]
          : []
      })

      for (const recordIndex of activeRecordIndexes) {
        apportionedNanoseconds[recordIndex] += (intervalEnd - intervalStart) / BigInt(activeRecordIndexes.length)
      }
    }

    return records.map((record, index) => ({
      record,
      duration: Temporal.Duration.from({
        seconds: Number(apportionedNanoseconds[index] / 1_000_000_000n),
        nanoseconds: Number(apportionedNanoseconds[index] % 1_000_000_000n),
      }),
    }))
  }
}
