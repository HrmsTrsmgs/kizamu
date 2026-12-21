import type { Temporal } from 'temporal-polyfill'
import type { Project } from './project.js'

/** 開始時刻から終了時刻までの作業を表します。終了操作は新しい記録を返します。 */
export class TimeRecord {
  /**
   * 進行中の記録について、識別子と所属を保ち、元の記録を変えずに開始時刻を修正します。
   * @param startedAt 修正後の開始時刻。
   * @throws TimeRecordAlreadyEndedError この記録に既に終了時刻がある場合。
   * @returns 指定した開始時刻を持つ進行中の新しい記録。
   */
  correctStartTime(startedAt: Temporal.Instant): TimeRecord {
    if (!this.isRecording) throw new TimeRecordAlreadyEndedError()
    return new TimeRecord(this.id, startedAt, null, this.project)
  }

  /**
   * 識別子と時刻を維持したまま記録の所属を変更します。元の記録は変更しません。
   * @param project 割り当てるプロジェクト。null は所属の解除を表します。
   * @returns 指定した所属を持つ新しい作業記録。
   */
  assignProject(project: Project | null): TimeRecord {
    return new TimeRecord(this.id, this.startedAt, this.endedAt, project ?? undefined)
  }

  /**
   * 識別子と所属を維持したまま、開始時刻と終了時刻を指定した値に修正します。元の記録は変更しません。
   * @param startedAt 修正後の開始時刻。
   * @param endedAt 修正後の終了時刻。
   * @throws RangeError 修正後の終了時刻が開始時刻以前の場合。
   * @returns 指定した開始・終了時刻を持ち、元の識別子と所属を維持した新しい記録。
   */
  correctTimes(startedAt: Temporal.Instant, endedAt: Temporal.Instant): TimeRecord {
    if (endedAt.epochNanoseconds <= startedAt.epochNanoseconds) throw new RangeError()
    return new TimeRecord(this.id, startedAt, endedAt, this.project)
  }

  /**
   * 指定された識別子・時刻・所属を持つ記録を復元します。
   * @param id 開始時から終了後まで同じ記録を指す識別子。
   * @param startedAt 作業を開始した時点。
   * @param endedAt 作業を終了した時点。記録中の場合は null。
   * @param project 作業の所属先。所属が未指定のときは省略します。
   */
  constructor(
    readonly id: string,
    readonly startedAt: Temporal.Instant,
    readonly endedAt: Temporal.Instant | null,
    readonly project?: Project,
  ) {}

  /** 終了時刻が未設定の間は true を返します。 */
  get isRecording(): boolean {
    return this.endedAt === null
  }

  /**
   * 指定された識別子と開始時刻で、プロジェクト未指定の記録を開始します。
   * @param id 時間記録を特定する識別子。
   * @param startedAt この記録の開始を表す絶対時刻。
   * @returns 指定した識別子と開始時刻を持つ、プロジェクト未指定の進行中の記録。
   */
  static start(id: string, startedAt: Temporal.Instant): TimeRecord {
    return new TimeRecord(id, startedAt, null)
  }

  /**
   * 開始から終了までの通算の経過時間を、日をまたぐ場合も時間単位で返します。
   * @param asOf 記録中の経過時間を求める基準時刻。終了済みの場合は終了時刻を使います。
   * @returns 開始から終了または基準時刻までの経過時間を、時を最大単位として表した期間。
   */
  durationAt(asOf: Temporal.Instant): Temporal.Duration {
    return (this.endedAt ?? asOf).since(this.startedAt, { largestUnit: 'hour' })
  }

  /**
   * 識別子、開始時刻、所属を引き継いだ終了済みの記録を返します。元の記録は引き続き記録中です。
   * @throws TimeRecordAlreadyEndedError この記録に既に終了時刻がある場合。
   * @param endedAt この記録の終了を表す絶対時刻。
   * @returns 指定された終了時刻を持ち、元の識別子・開始時刻・所属を維持した新しい記録。
   */
  end(endedAt: Temporal.Instant): TimeRecord {
    if (!this.isRecording) throw new TimeRecordAlreadyEndedError()
    return new TimeRecord(this.id, this.startedAt, endedAt, this.project)
  }
}

/** 終了済みの作業記録に進行中専用の操作を行おうとしたことを示します。 */
export class TimeRecordAlreadyEndedError extends Error {}
