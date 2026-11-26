import type { Temporal } from 'temporal-polyfill'

export class TimeRecord {
  constructor(
    readonly id: string,
    readonly startedAt: Temporal.Instant,
    readonly endedAt: Temporal.Instant | null,
  ) {}

  /** 作業記録が記録中かどうかを取得します。 */
  get isRecording(): boolean {
    return this.endedAt === null
  }

  static start(id: string, startedAt: Temporal.Instant): TimeRecord {
    return new TimeRecord(id, startedAt, null)
  }

  durationAt(asOf: Temporal.Instant): Temporal.Duration {
    return (this.endedAt ?? asOf).since(this.startedAt, { largestUnit: 'hour' })
  }

  end(endedAt: Temporal.Instant): TimeRecord {
    return new TimeRecord(this.id, this.startedAt, endedAt)
  }
}
