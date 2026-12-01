import type { Temporal } from 'temporal-polyfill'
import type { Project } from './project.js'

export class TimeRecord {
  constructor(
    readonly id: string,
    readonly startedAt: Temporal.Instant,
    readonly endedAt: Temporal.Instant | null,
    readonly project?: Project,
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
    if (!this.isRecording) throw new TimeRecordAlreadyEndedError()
    return new TimeRecord(this.id, this.startedAt, endedAt, this.project)
  }
}

/** 終了済みの作業記録を再度終了しようとしたことを示します。 */
export class TimeRecordAlreadyEndedError extends Error {}
