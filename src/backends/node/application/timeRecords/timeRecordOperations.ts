import { TimeRecord } from 'kizamu-domain-typescript'
import type { Project } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'
import type { TimeRecordRepository } from './timeRecordRepository.js'

/** 作業を開始するたびに記録の識別子を発行します。 */
export type TimeRecordIdProvider = () => string
/** 開始・終了を行った瞬間を取得する時計。 */
export type TimeProvider = () => Temporal.Instant

/** 保存先とプロジェクトごとに、進行中の開始処理を保持します。 */
const pendingStarts = new WeakMap<TimeRecordRepository, Map<string, Promise<void>>>()

/** 指定した利用者本人の作業記録を操作します。 */
export class TimeRecordOperations {
  /** 利用者の保存先と、操作時に使う識別子発行元・時計を受け取ります。 */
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
   * @param project 記録先として指定されたプロジェクト。
   * @throws {TimeRecordAlreadyRecordingError} 指定したプロジェクトで既に記録中の場合。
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

  /** 保存されている作業記録を取得します。一覧の順序は未定義です。 */
  async getRecords(): Promise<readonly TimeRecord[]> {
    return this.repository.all()
  }
}

/** 指定した作業記録がすでに終了していることを示します。 */
export { TimeRecordAlreadyEndedError } from 'kizamu-domain-typescript'

/** 指定したプロジェクトの作業記録がすでに進行中であることを示します。 */
export class TimeRecordAlreadyRecordingError extends Error {
  constructor() {
    super('このプロジェクトの作業記録はすでに進行中です。')
  }
}
