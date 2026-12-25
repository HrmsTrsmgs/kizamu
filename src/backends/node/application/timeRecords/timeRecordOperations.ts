import { TimeRecord } from 'kizamu-domain-typescript'
import type { Project } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'
import type { TimeRecordRepository } from './timeRecordRepository.js'

/**
 * 作業を開始するたびに記録の識別子を発行します。
 * @returns 新しい作業記録に割り当てる識別子。
 */
export type TimeRecordIdProvider = () => string
/**
 * 開始・終了を行った瞬間を取得する時計。
 * @returns 操作を受けた時点の絶対時刻。
 */
export type TimeProvider = () => Temporal.Instant

/** 指定した利用者本人の作業記録を操作します。 */
export class TimeRecordOperations {
  /**
   * 一人の利用者の作業記録を扱う操作を生成します。
   * @param repository 記録の追加・更新・取得を行う本人の保存先。
   * @param idProvider 新たな作業記録に識別子を割り当てるための関数。
   * @param timeProvider 開始・終了の操作時点を確定する時計。
   */
  constructor(
    /** この利用者の作業記録の保存先。 */
    private readonly repository: TimeRecordRepository,
    /** 開始のたびに新しい記録 ID を発行する関数。 */
    private readonly idProvider: TimeRecordIdProvider,
    /** 開始・終了の要求時点で現在の瞬間を取得する関数。 */
    private readonly timeProvider: TimeProvider,
  ) {}

  /**
   * 新しい ID と現在時刻で未終了の記録を作り、保存した記録を返します。
   * @param project 記録先として指定されたプロジェクト。省略時は所属なしで開始します。
   * @returns 発行した識別子と開始時刻を持つ、保存済みの進行中の記録。
   * @throws {TimeRecordAlreadyRecordingError} 指定したプロジェクトに識別子があり、同じ所属識別子を持つ進行中の記録がある場合。
   */
  start(project?: Project): TimeRecord {
    /** 開始結果として返す、同じ ID と開始時刻を持つ保存対象。 */
    const record = new TimeRecord(this.idProvider(), this.timeProvider(), null, project)
    if (project?.id !== undefined && this.repository.all().some((savedRecord) =>
      savedRecord.isRecording && savedRecord.project?.id === project.id)) {
      throw new TimeRecordAlreadyRecordingError()
    }

    this.repository.add(record)
    return record
  }

  /**
   * この利用者の記録を、終了要求時点の時刻で終了します。
   * @param id 終了する記録の識別子。
   * @returns 保存先で更新された終了済みの記録。
   * @throws {TimeRecordNotFoundError} この利用者の保存先に指定した記録がない場合。
   * @throws {TimeRecordAlreadyEndedError} 指定した記録が終了済みの場合。
   */
  end(id: string): TimeRecord {
    return this.repository.update(id,
      /** @param record 処理の対象となる一件の時間記録。 */
      (record) => record.end(this.timeProvider()))
  }

  /**
   * 進行中の作業記録の開始時刻を修正し、同じ識別子と所属の進行中の記録として保存します。
   * @param id 開始時刻を修正する記録の識別子。
   * @param startedAt 修正後の開始時刻。
   * @throws {import('./timeRecordRepository.js').TimeRecordNotFoundError} この利用者の保存先に指定した記録がない場合。
   * @throws {import('kizamu-domain-typescript').TimeRecordAlreadyEndedError} 指定した記録が終了済みの場合。
   * @remarks 重複判定の所属と期間の検査は未実装です。現在は完了記録がある場合に重複を通知します。
   */
  correctStartTime(id: string, startedAt: Temporal.Instant): void {
    this.repository.update(id,
      /** @param record 処理の対象となる一件の時間記録。 */
      (record) => {
        /** 開始時刻を修正した進行中の記録。 */
        const corrected = record.correctStartTime(startedAt)
        if (this.repository.all().some((other) => other.endedAt !== null)) {
          throw new TimeRecordOverlapError()
        }
        return corrected
      })
  }

  /**
   * 指定した作業記録の開始時刻と終了時刻を修正します。
   * @param id 時刻を修正する記録の識別子。
   * @param startedAt 修正後の開始時刻。
   * @param endedAt 修正後の終了時刻。
   * @throws {TimeRecordNotFoundError} この利用者の保存先に指定した記録がない場合。
   * @throws {TimeRecordOverlapError} 同じプロジェクトまたは双方が所属なしの別の記録について、修正後の終了時刻がその開始時刻より後で、かつ、その記録が進行中か、修正後の開始時刻がその終了時刻より前の場合。終了時刻が開始時刻以前でも先に検査します。
   * @throws {RangeError} 上記の重複条件に該当せず、修正後の終了時刻が開始時刻と同じか、それより前の場合。
   */
  correctTimes(id: string, startedAt: Temporal.Instant, endedAt: Temporal.Instant): void {
    this.repository.update(id,
      /** @param record 処理の対象となる一件の時間記録。 */
      (record) => {
        if (this.repository.all().some((other) => other.id !== record.id && other.project?.id === record.project?.id && endedAt.epochNanoseconds > other.startedAt.epochNanoseconds && (other.endedAt === null || startedAt.epochNanoseconds < other.endedAt.epochNanoseconds))) {
          throw new TimeRecordOverlapError()
        }
        return record.correctTimes(startedAt, endedAt)
      })
  }

  /**
   * 保存されている作業記録を保存順に取得します。
   * @returns 本人の保存先から取得した現在の作業記録一覧。
   */
  getRecords(): readonly TimeRecord[] {
    return this.repository.all()
  }
}

/** 指定した作業記録がすでに終了していることを示します。 */
export { TimeRecordAlreadyEndedError } from 'kizamu-domain-typescript'

/** 指定したプロジェクトの作業記録がすでに進行中であることを示します。 */
export class TimeRecordAlreadyRecordingError extends Error {
  /** すでに記録中であることを表す既定のメッセージ付きのエラーを生成します。 */
  constructor() {
    super('このプロジェクトの作業記録はすでに進行中です。')
  }
}

/** 修正後の期間が修正対象以外の記録と重なることを示します。 */
export class TimeRecordOverlapError extends Error {}
