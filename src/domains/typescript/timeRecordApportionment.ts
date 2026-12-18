import { Temporal } from 'temporal-polyfill'
import type { TimeRecord } from './timeRecord.js'

/** 元の作業記録と、その記録に按分された時間です。 */
export interface TimeRecordApportionmentResult {
  /** 開始時刻と終了時刻を保持する元の作業記録です。 */
  readonly record: TimeRecord
  /** 重複区間の取り分を含む作業時間です。 */
  readonly duration: Temporal.Duration
  /** 記録の並行数が一定の時間帯を時系列で表します。 */
  readonly periods: readonly TimeRecordApportionmentPeriod[]
}

/** 作業記録の並行数が一定の時間帯です。 */
export interface TimeRecordApportionmentPeriod {
  readonly startedAt: Temporal.Instant
  readonly endedAt: Temporal.Instant
  readonly concurrentCount: number
}

/** 複数の作業記録が重なる区間を均等に按分します。 */
export class TimeRecordApportionment {
  /** 終了済みの作業記録ごとに按分後の時間を返します。 */
  static calculate(records: readonly TimeRecord[]): readonly TimeRecordApportionmentResult[] {
    const allocations = records.map(record => {
      const endedAt = record.endedAt
      if (endedAt === null) throw new Error('終了済みの作業記録だけを按分できます。')
      return {
        record,
        start: record.startedAt.epochNanoseconds,
        end: endedAt.epochNanoseconds,
        periods: new Array<TimeRecordApportionmentPeriod>(),
      }
    })
    const boundaries = [...new Set(allocations.flatMap(({ start, end }) => [start, end]))]
      .sort((left, right) => left < right ? -1 : left > right ? 1 : 0)

    for (const [index, intervalStart] of boundaries.slice(0, -1).entries()) {
      const intervalEnd = boundaries[index + 1]
      const active = allocations.filter(({ start, end }) => start <= intervalStart && end >= intervalEnd)
      for (const allocation of active) {
        allocation.periods.push({
          startedAt: Temporal.Instant.fromEpochNanoseconds(intervalStart),
          endedAt: Temporal.Instant.fromEpochNanoseconds(intervalEnd),
          concurrentCount: active.length,
        })
      }
    }

    return allocations.map(({ record, periods }) => {
      const apportionedNanoseconds = periods.reduce((total, period) =>
        total + (period.endedAt.epochNanoseconds - period.startedAt.epochNanoseconds) / BigInt(period.concurrentCount), 0n)
      return {
        record,
        periods,
        duration: Temporal.Duration.from({
          seconds: Number(apportionedNanoseconds / 1_000_000_000n),
          nanoseconds: Number(apportionedNanoseconds % 1_000_000_000n),
        }),
      }
    })
  }
}
