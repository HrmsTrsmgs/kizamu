import type { Temporal } from 'temporal-polyfill'
import { Project } from './project.js'
import { TimeRecord } from './timeRecord.js'

/** 作業時間を記録する利用者。 */
export class User {
  /** 本人が登録したプロジェクト。 */
  private readonly registeredProjects: Project[] = []

  /** 本人の作業記録。 */
  private readonly records: TimeRecord[] = []

  /** 公開する lastDeletedRecord の値。 */
  private deletedRecord: TimeRecord | null = null

  /**
   * 利用者別のプロジェクトと記録を照合するための利用者を作成します。保存したプロジェクトと記録を指定すると、それらを持つ利用者を組み立てます。
   * 直近に削除した記録は読み込まず、組み立てた利用者では lastDeletedRecord は null のままです。
   * @param id 同じ利用者を複数の操作にまたがって識別する値。
   * @param projects 本人が登録したプロジェクト。省略時は空。
   * @param records 本人の一覧にある作業記録。省略時は空。
   * @param lastDeletedRecord 本人が直近に削除した作業記録。未実装のため、現在は読み込まず無視します。
   */
  constructor(
    readonly id: string,
    projects: readonly Project[] = [],
    records: readonly TimeRecord[] = [],
    lastDeletedRecord: TimeRecord | null = null,
  ) {
    this.registeredProjects.push(...projects)
    this.records.push(...records)
    void lastDeletedRecord
  }

  /**
   * 本人が登録したプロジェクトの一覧を取得します。
   * @returns 本人のプロジェクト。
   */
  get projects(): readonly Project[] { return this.registeredProjects }

  /**
   * 本人の作業記録を取得します。
   * @returns 本人の作業記録。
   */
  timeRecords(): readonly TimeRecord[] { return this.records }

  /**
   * 本人が直近に削除した作業記録を取得します。次の削除で置き換えられ、元に戻すと null に戻ります。
   * @returns 直近に削除した作業記録。未削除の場合や元に戻した後は null。
   */
  get lastDeletedRecord(): TimeRecord | null { return this.deletedRecord }

  /**
   * 本人の作業記録を開始します。
   * @param at 開始時刻。
   * @param project 本人の所属先。保存済みの識別子で照合するため、読み込み直して別のインスタンスになったものも指定できます。省略時は未指定。
   * @returns 開始した作業記録。
   * @throws ProjectNotOwnedError プロジェクトが本人に属していない場合。
   */
  startRecording(at: Temporal.Instant, project?: Project): TimeRecord {
    if (project && !this.registeredProjects.some(registered => registered.isSameAs(project)))
      throw new ProjectNotOwnedError()
    const record = new TimeRecord(Math.random().toString(36), at, null, project)
    this.records.push(record)
    return record
  }

  /**
   * 本人の作業記録を終了します。
   * @param record 本人の終了対象の記録。
   * @param at 終了時刻。
   * @returns 終了した作業記録。
   * @throws RecordNotOwnedError 記録が本人に属していない場合。
   */
  endRecording(record: TimeRecord, at: Temporal.Instant): TimeRecord {
    const index = this.indexOfOwnRecord(record)
    const ended = record.end(at)
    this.records[index] = ended
    return ended
  }

  /**
   * 本人の作業記録を一覧から削除します。
   * 本人の一覧にない記録を指定すると RecordNotOwnedError を送出し、本人の一覧は変えません。
   * 削除した記録は直近の一件として保持し、以前の一件は置き換えます。
   * @param record 削除する本人の作業記録。記録中の記録も指定できます。
   * @throws RecordNotOwnedError 記録が本人の一覧にない場合。
   */
  deleteRecord(record: TimeRecord): void {
    this.records.splice(this.indexOfOwnRecord(record), 1)
    this.deletedRecord = record
  }

  /**
   * 直近に削除した本人の作業記録を、削除前の識別子・時刻・所属を保って本人の一覧に戻します。
   * 指定された記録が直近に削除した一件でない場合は RecordNotRestorableError を送出します。
   * 同じプロジェクトの記録と時間が重なる場合は RecordOverlapError を送出します。
   * 終了していない記録は以後も続くものとして扱い、一方の終了と他方の開始が同じ時刻なら重なりとみなしません。
   * プロジェクト未指定の記録は、重なりを理由に拒否しません。
   * 拒否した場合は本人の一覧と直近の削除記録を変えません。
   * 元に戻した記録は直近の一件から外れるため、もう一度戻すことはできません。
   * @param record 元に戻す、直近に削除した本人の作業記録。値をそのまま一覧に加えます。
   * @throws RecordNotRestorableError 記録が直近に削除した一件でない場合。
   * @throws RecordOverlapError 同じプロジェクトの記録と時間が重なる場合。
   */
  restoreRecord(record: TimeRecord): void {
    if (record !== this.deletedRecord) throw new RecordNotRestorableError()
    const project = record.project
    if (project !== undefined && this.records.some(
      other => other.project?.isSameAs(project) && record.overlapsInTime(other),
    )) throw new RecordOverlapError()
    this.records.push(record)
    this.deletedRecord = null
  }

  /**
   * 本人の作業記録の一覧内の位置を取得します。
   * @param record 位置を調べる作業記録。同じインスタンスを一覧から探します。
   * @returns 一覧内の記録の位置。
   * @throws RecordNotOwnedError 記録が本人の一覧にない場合。
   */
  private indexOfOwnRecord(record: TimeRecord): number {
    const index = this.records.indexOf(record)
    if (index === -1) throw new RecordNotOwnedError()
    return index
  }

  /**
   * 指定された名前のプロジェクトを本人に登録します。
   * @param name 登録するプロジェクトの名前。
   * @returns 識別子を持つ登録済みプロジェクト。
   */
  registerProject(name: string): Project {
    const project = new Project(name, Math.random().toString(36))
    this.registeredProjects.push(project)
    return project
  }
}

/** 利用者が所有しないプロジェクトを操作の対象に指定したことを示します。 */
export class ProjectNotOwnedError extends Error {}

/** 利用者が所有しない作業記録を操作の対象に指定したことを示します。 */
export class RecordNotOwnedError extends Error {}

/** 利用者が直近に削除した記録ではないため元に戻せないことを示します。 */
export class RecordNotRestorableError extends Error {}

/** 同じプロジェクトの記録と時間が重なるため、削除した記録を元に戻せないことを示します。 */
export class RecordOverlapError extends Error {}
