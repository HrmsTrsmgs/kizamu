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

/** 保存先とプロジェクトごとに、進行中の開始処理を保持します。 */
const pendingStarts = new WeakMap<TimeRecordRepository, Map<string, Promise<void>>>()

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
  async start(project?: Project): Promise<TimeRecord> {
    const record = new TimeRecord(this.idProvider(), this.timeProvider(), null, project)
    if (project?.id === undefined) return this.addRecord(record)
    const projectId = project.id

    let pending = pendingStarts.get(this.repository)
    if (pending === undefined) {
      pending = new Map<string, Promise<void>>()
      pendingStarts.set(this.repository, pending)
    }
    const previous = pending.get(projectId)
    let release = () => {}
    const current = new Promise<void>(resolve => { release = resolve })
    pending.set(projectId, current)
    try {
      await previous
      return await this.addRecord(record)
    } finally {
      release()
      if (pending.get(projectId) === current) pending.delete(projectId)
    }
  }

  private async addRecord(record: TimeRecord): Promise<TimeRecord> {
    const project = record.project
    if (project?.id !== undefined && (await this.repository.all()).some((savedRecord) =>
      savedRecord.isRecording && savedRecord.project?.id === project.id)) {
      throw new TimeRecordAlreadyRecordingError()
    }

    await this.repository.add(record)
    return record
  }


  /**
   * この利用者の記録を、終了要求時点の時刻で終了します。
   * @param id 終了する記録の識別子。
   * @returns 保存先で更新された終了済みの記録。
   * @throws {TimeRecordNotFoundError} この利用者の保存先に指定した記録がない場合。
   * @throws {TimeRecordAlreadyEndedError} 指定した記録が終了済みの場合。
   */
  async end(id: string): Promise<TimeRecord> {
    return this.repository.update(id,
      /** @param record 処理の対象となる一件の時間記録。 */
      (record) => record.end(this.timeProvider()))
  }

  /**
   * 保存されている作業記録を取得します。一覧の順序は未定義です。
   * @returns 本人の保存先から取得した現在の作業記録一覧。
   */
  async getRecords(): Promise<readonly TimeRecord[]> {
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
