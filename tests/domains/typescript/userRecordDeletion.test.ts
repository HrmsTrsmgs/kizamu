import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, expect, it } from 'vitest'
import { Project, TimeRecord, type User } from 'kizamu-domain-typescript'

/** 削除の対象になる記録の開始時刻。 */
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
/** 削除の対象になる記録の終了時刻。 */
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:00:00Z')
/** 削除の対象になる記録の開始と終了の間にある時刻。 */
const 記録の途中の時刻 = Temporal.Instant.from('2026-08-01T09:30:00Z')

describe('利用者による記録の削除と復元', () => {
  /** 記録を所有し、削除と復元を行う本人。 */
  let tested: UserRecordDeletionProposal
  /** 本人とは別の利用者。 */
  let 別の利用者: UserRecordDeletionProposal
  /** 本人が登録した通常のプロジェクト。 */
  let 開発: Project

  beforeEach(() => {
    tested = createUser('user-a')
    別の利用者 = createUser('user-b')
    開発 = tested.registerProject('開発')
  })

  // [記録の削除・利用者 1] Userに本人の記録の削除を追加するときに、仮の入口を本物の操作へ置き換えて解除します。
  it.skip('本人が記録を削除すると本人の一覧からその記録だけがなくなります', () => {
    const 残す記録 = arrangeEndedRecord()
    const 削除する記録 = arrangeEndedRecord()

    tested.deleteRecord(削除する記録)

    tested.timeRecords().should.toStrictEqual([残す記録])
  })

  // [記録の削除・利用者 2] Userに本人の記録の削除を追加するときに、仮の入口を本物の操作へ置き換えて解除します。
  it.skip('進行中の記録を削除すると本人の一覧からなくなります', () => {
    const 進行中の記録 = tested.startRecording(開始時刻, 開発)

    tested.deleteRecord(進行中の記録)

    tested.timeRecords().should.toStrictEqual([])
  })

  // [記録の削除・利用者 3] 他人の記録の削除を拒否するときに、仮の入口を本物の操作へ置き換えて解除します。
  it.skip('別の利用者が記録の削除を要求すると拒否され所有者の一覧に記録が残ります', () => {
    const 本人の記録 = arrangeEndedRecord()

    expect(() => { 別の利用者.deleteRecord(本人の記録) }).toThrow(RecordNotOwnedError)

    tested.timeRecords().should.toStrictEqual([本人の記録])
  })

  // [記録の削除・利用者 4] Userに削除した記録の復元を追加するときに、仮の入口を本物の操作へ置き換えて解除します。
  it.skip('削除した記録を元に戻すと識別子と時刻と所属を保って本人の一覧に戻ります', () => {
    const 記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(記録)

    tested.restoreRecord(記録)

    tested.timeRecords().should.toStrictEqual([new TimeRecord(記録.id, 開始時刻, 終了時刻, 開発)])
  })

  // [記録の削除・利用者 5] Userに削除した記録の復元を追加するときに、仮の入口を本物の操作へ置き換えて解除します。
  it.skip('進行中に削除した記録を元に戻すと進行中のまま一覧に戻ります', () => {
    const 進行中の記録 = tested.startRecording(開始時刻, 開発)
    tested.deleteRecord(進行中の記録)

    tested.restoreRecord(進行中の記録)

    tested.timeRecords().map(record => record.isRecording).should.deep.equal([true])
  })

  // [記録の削除・利用者 6] 復元の対象を直近の削除一件に限るときに、仮の入口を本物の操作へ置き換えて解除します。
  it.skip('別の記録を削除した後は前に削除した記録を元に戻せません', () => {
    const 先に削除した記録 = arrangeEndedRecord()
    const 直近に削除した記録 = arrangeEndedRecord()
    tested.deleteRecord(先に削除した記録)
    tested.deleteRecord(直近に削除した記録)

    expect(() => { tested.restoreRecord(先に削除した記録) }).toThrow(RecordNotRestorableError)

    tested.timeRecords().should.toStrictEqual([])
  })

  // [記録の削除・利用者 7] 復元した記録を復元の対象から外すときに、仮の入口を本物の操作へ置き換えて解除します。
  it.skip('一度元に戻した記録をもう一度戻すことはできず一覧の記録は一件のままです', () => {
    const 記録 = arrangeEndedRecord()
    tested.deleteRecord(記録)
    tested.restoreRecord(記録)

    expect(() => { tested.restoreRecord(記録) }).toThrow(RecordNotRestorableError)

    tested.timeRecords().should.toStrictEqual([記録])
  })

  // [記録の削除・利用者 8] 他人が削除した記録の復元を拒否するときに、仮の入口を本物の操作へ置き換えて解除します。
  it.skip('別の利用者は本人が削除した記録を元に戻せません', () => {
    const 記録 = arrangeEndedRecord()
    tested.deleteRecord(記録)

    expect(() => { 別の利用者.restoreRecord(記録) }).toThrow(RecordNotRestorableError)

    tested.timeRecords().should.toStrictEqual([])
    別の利用者.timeRecords().should.toStrictEqual([])
  })

  // [記録の削除・利用者 9] 同じ所属の記録と重なる復元を拒否するときに、仮の入口を本物の操作へ置き換えて解除します。
  it.skip('同じプロジェクトの別の記録と時間が重なる場合は元に戻せません', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 重なる記録 = tested.startRecording(記録の途中の時刻, 開発)

    expect(() => { tested.restoreRecord(削除した記録) }).toThrow(RecordOverlapError)

    tested.timeRecords().should.toStrictEqual([重なる記録])
  })

  // [記録の削除・利用者 10] プロジェクト未指定同士で重なる復元を拒否するときに、仮の入口を本物の操作へ置き換えて解除します。
  it.skip('プロジェクト未指定の記録同士で時間が重なる場合は元に戻せません', () => {
    const 削除した記録 = arrangeEndedRecord()
    tested.deleteRecord(削除した記録)
    const 重なる記録 = tested.startRecording(記録の途中の時刻)

    expect(() => { tested.restoreRecord(削除した記録) }).toThrow(RecordOverlapError)

    tested.timeRecords().should.toStrictEqual([重なる記録])
  })

  // [記録の削除・利用者 11] 同じ所属の記録と重なる復元を拒否するときに、仮の入口を本物の操作へ置き換えて解除します。
  it.skip('異なるプロジェクトの記録と時間が重なっても元に戻せます', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 調査の記録 = tested.startRecording(記録の途中の時刻, tested.registerProject('調査'))

    tested.restoreRecord(削除した記録)

    tested.timeRecords().should.have.deep.members([削除した記録, 調査の記録])
  })

  // [記録の削除・利用者 12] 同じ所属の記録と重なる復元を拒否するときに、仮の入口を本物の操作へ置き換えて解除します。
  it.skip('終了時刻と同じ時刻に始まる同じプロジェクトの記録があっても元に戻せます', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 直後の記録 = tested.startRecording(終了時刻, 開発)

    tested.restoreRecord(削除した記録)

    tested.timeRecords().should.have.deep.members([削除した記録, 直後の記録])
  })

  /**
   * 開始時刻から終了時刻までの、本人の終了済みの記録を用意します。
   * @param project 記録の所属先。省略時はプロジェクト未指定。
   * @returns 本人の一覧にある終了済みの記録。
   */
  function arrangeEndedRecord(project?: Project): TimeRecord {
    return tested.endRecording(tested.startRecording(開始時刻, project), 終了時刻)
  }
})

/**
 * 記録の削除と復元のテストが前提とする、利用者の公開操作の仮の契約です。
 * 登録、開始、終了、一覧の操作は、保存の作業で追加される公開操作と同じ形にしています。
 * 本物の操作とエラーが共有Domainに入ったら、対応する宣言をここから取り除きます。
 */
interface UserRecordDeletionProposal extends User {
  /**
   * プロジェクトを本人に登録します。
   * @param name 登録するプロジェクトの名前。
   * @returns 識別子を持つ登録済みのプロジェクト。
   */
  registerProject(name: string): Project
  /**
   * 本人の作業記録を取得します。
   * @returns 本人の作業記録の一覧。
   */
  timeRecords(): readonly TimeRecord[]
  /**
   * 本人の作業記録を開始します。
   * @param at 開始時刻。
   * @param project 記録の所属先。省略時はプロジェクト未指定。
   * @returns 開始した作業記録。
   */
  startRecording(at: Temporal.Instant, project?: Project): TimeRecord
  /**
   * 本人の作業記録を終了します。
   * @param record 終了する本人の記録。
   * @param at 終了時刻。
   * @returns 終了した作業記録。
   */
  endRecording(record: TimeRecord, at: Temporal.Instant): TimeRecord
  /**
   * 本人の作業記録を削除し、直近に削除した一件として復元の対象にします。
   * @param record 削除する本人の記録。進行中でも指定できます。
   * @throws {RecordNotOwnedError} 記録が本人に属していない場合。
   */
  deleteRecord(record: TimeRecord): void
  /**
   * 直近に削除した本人の記録を、削除前の内容のまま一覧に戻します。
   * @param record 元に戻す記録。
   * @throws {RecordNotRestorableError} 本人が直近に削除した記録ではない場合。
   * @throws {RecordOverlapError} 同じ所属の別の記録と時間が重なる場合。
   */
  restoreRecord(record: TimeRecord): void
}

/**
 * 解除するときに `new User(id)` へ置き換える、利用者の生成の仮の入口です。
 * @param id 利用者の識別子。
 * @returns 利用者の公開操作の仮の契約。
 * @throws {Error} 仮の入口のため常に送出します。
 */
function createUser(id: string): UserRecordDeletionProposal {
  throw new Error(`利用者 ${id} の記録操作は未実装です`)
}

/** 利用者が所有しない作業記録を操作の対象に指定したことを示す、仮の失敗型。 */
class RecordNotOwnedError extends Error {}

/** 利用者が直近に削除した記録ではないため元に戻せないことを示す、仮の失敗型。 */
class RecordNotRestorableError extends Error {}

/** 同じ所属の別の記録と時間が重なることを示す、仮の失敗型。 */
class RecordOverlapError extends Error {}
