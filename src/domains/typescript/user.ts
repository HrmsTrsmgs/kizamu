import { Temporal } from 'temporal-polyfill'
import { Project } from './project.js'
import { TimeRecord } from './timeRecord.js'

/** 作業時間を記録する利用者。 */
export class User {
  /** 本人が登録したプロジェクト。 */
  private readonly registeredProjects: Project[] = []

  /** 本人の作業記録。 */
  private readonly records: TimeRecord[] = []

  /** 本人が直近に削除した作業記録。次の削除で置き換えられ、元に戻すと null に戻る。未削除の場合も null。 */
  private lastDeletedRecord: TimeRecord | null = null

  /**
   * 利用者別のプロジェクトと記録を照合するための利用者を作成します。
   * @param id 同じ利用者を複数の操作にまたがって識別する値。
   */
  constructor(readonly id: string) {}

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
   * 本人の作業記録を開始します。
   * @param at 開始時刻。
   * @param project 本人の所属先。省略時は未指定。
   * @returns 開始した作業記録。
   */
  startRecording(at: Temporal.Instant, project?: Project): TimeRecord {
    if (project && !this.registeredProjects.includes(project)) throw new ProjectNotOwnedError()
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
    this.lastDeletedRecord = record
  }

  /**
   * 直近に削除した本人の作業記録を、削除前の識別子・時刻・所属を保って本人の一覧に戻します。
   * 指定された記録が直近に削除した一件でない場合は RecordNotRestorableError を送出します。
   * 削除した記録がプロジェクトに属し、本人の一覧に同じプロジェクトの記録で削除した記録と時間が重なるものが一件でもある場合は RecordOverlapError を送出します。記録は、削除した記録の終了時刻より前に開始し、削除した記録の開始時刻より後に終了する（または終了していない）場合に重なるとみなします。削除した記録が記録中の場合は終了していないものとして扱います。削除した記録の終了時刻に開始する記録と、削除した記録の開始時刻に終了する記録は重なりとみなしません。
   * いずれの場合も本人の一覧と直近の削除記録は変えません。
   * 元に戻した記録は直近の一件から外れるため、もう一度戻すことはできません。
   * プロジェクト未指定の記録は、一覧にある記録によらず復元を拒否しません。
   * @param record 元に戻す、直近に削除した本人の作業記録。値をそのまま一覧に加えます。
   * @throws RecordNotRestorableError 記録が直近に削除した一件でない場合。
   * @throws RecordOverlapError 削除した記録がプロジェクトに属し、本人の一覧に削除した記録と時間が重なる同じプロジェクトの記録が一件でもある場合。
   */
  restoreRecord(record: TimeRecord): void {
    if (record !== this.lastDeletedRecord) throw new RecordNotRestorableError()
    if (record.project !== undefined && this.records.some(other => other.project === record.project && (record.endedAt === null || Temporal.Instant.compare(other.startedAt, record.endedAt) < 0) && (other.endedAt === null || Temporal.Instant.compare(other.endedAt, record.startedAt) > 0))) throw new RecordOverlapError()
    this.records.push(record)
    this.lastDeletedRecord = null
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

/** 本人の一覧に、削除した記録と時間が重なる同じプロジェクトの記録が残っているため、削除した記録を元に戻せないことを示します。 */
export class RecordOverlapError extends Error {}
