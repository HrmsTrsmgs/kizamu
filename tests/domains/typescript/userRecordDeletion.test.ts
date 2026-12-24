import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, expect, it } from 'vitest'
import { Project, TimeRecord, User, RecordNotOwnedError, RecordNotRestorableError, RecordOverlapError } from 'kizamu-domain-typescript'

/** 削除の対象になる記録の開始時刻。 */
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
/** 削除の対象になる記録の終了時刻。 */
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:00:00Z')
/** 削除の対象になる記録の開始と終了の間にある時刻。 */
const 記録の途中の時刻 = Temporal.Instant.from('2026-08-01T09:30:00Z')
/** 削除の対象になる記録より前に始まる記録の開始時刻。 */
const 直前の記録の開始時刻 = Temporal.Instant.from('2026-08-01T08:00:00Z')
/** 削除の対象になる記録の時間内に収まる記録の開始時刻。 */
const 時間内の記録の開始時刻 = Temporal.Instant.from('2026-08-01T09:15:00Z')
/** 削除の対象になる記録の時間内に収まる記録の終了時刻。 */
const 時間内の記録の終了時刻 = Temporal.Instant.from('2026-08-01T09:45:00Z')
/** 削除の対象になる記録より後に終わる記録の終了時刻。 */
const 後の記録の終了時刻 = Temporal.Instant.from('2026-08-01T11:00:00Z')

describe('利用者による記録の削除と復元', () => {
  /** 記録を所有し、削除と復元を行う本人。 */
  let tested: User
  /** 本人とは別の利用者。 */
  let 別の利用者: User
  /** 本人が登録した通常のプロジェクト。 */
  let 開発: Project

  beforeEach(() => {
    tested = new User('user-a')
    別の利用者 = new User('user-b')
    開発 = tested.registerProject('開発')
  })

  it('本人が記録を削除すると本人の一覧からその記録だけがなくなります', () => {
    const 残す記録 = arrangeEndedRecord()
    const 削除する記録 = arrangeEndedRecord()

    tested.deleteRecord(削除する記録)

    tested.timeRecords().should.toStrictEqual([残す記録])
  })

  it('進行中の記録を削除すると本人の一覧からなくなります', () => {
    const 進行中の記録 = tested.startRecording(開始時刻, 開発)

    tested.deleteRecord(進行中の記録)

    tested.timeRecords().should.toStrictEqual([])
  })

  it('別の利用者が記録の削除を要求すると拒否され所有者の一覧に記録が残ります', () => {
    const 本人の記録 = arrangeEndedRecord()

    const 操作 = () => { 別の利用者.deleteRecord(本人の記録) }

    操作.should.throw(RecordNotOwnedError)

    tested.timeRecords().should.toStrictEqual([本人の記録])
  })

  it('削除した記録を元に戻すと識別子と時刻と所属を保って本人の一覧に戻ります', () => {
    const 記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(記録)

    tested.restoreRecord(記録)

    tested.timeRecords().should.toStrictEqual([new TimeRecord(記録.id, 開始時刻, 終了時刻, 開発)])
  })

  it('進行中に削除した記録を元に戻すと進行中のまま一覧に戻ります', () => {
    const 進行中の記録 = tested.startRecording(開始時刻, 開発)
    tested.deleteRecord(進行中の記録)

    tested.restoreRecord(進行中の記録)

    tested.timeRecords().map(record => record.isRecording).should.deep.equal([true])
  })

  it('別の記録を削除した後は前に削除した記録を元に戻せません', () => {
    const 先に削除した記録 = arrangeEndedRecord()
    const 直近に削除した記録 = arrangeEndedRecord()
    tested.deleteRecord(先に削除した記録)
    tested.deleteRecord(直近に削除した記録)

    expect(() => { tested.restoreRecord(先に削除した記録) }).toThrow(RecordNotRestorableError)

    tested.timeRecords().should.toStrictEqual([])
  })

  it('一度元に戻した記録をもう一度戻すことはできず一覧の記録は一件のままです', () => {
    const 記録 = arrangeEndedRecord()
    tested.deleteRecord(記録)
    tested.restoreRecord(記録)

    expect(() => { tested.restoreRecord(記録) }).toThrow(RecordNotRestorableError)

    tested.timeRecords().should.toStrictEqual([記録])
  })

  it('別の利用者は本人が削除した記録を元に戻せません', () => {
    const 記録 = arrangeEndedRecord()
    tested.deleteRecord(記録)

    expect(() => { 別の利用者.restoreRecord(記録) }).toThrow(RecordNotRestorableError)

    tested.timeRecords().should.toStrictEqual([])
    別の利用者.timeRecords().should.toStrictEqual([])
  })

  it('同じプロジェクトの別の記録と時間が重なる場合は元に戻せません', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 重なる記録 = tested.startRecording(記録の途中の時刻, 開発)

    expect(() => { tested.restoreRecord(削除した記録) }).toThrow(RecordOverlapError)

    tested.timeRecords().should.toStrictEqual([重なる記録])
  })

  it('記録中に削除した記録は同じプロジェクトで後から始めた記録があると元に戻せません', () => {
    const 削除した記録 = tested.startRecording(開始時刻, 開発)
    tested.deleteRecord(削除した記録)
    const 重なる記録 = tested.startRecording(記録の途中の時刻, 開発)

    expect(() => { tested.restoreRecord(削除した記録) }).toThrow(RecordOverlapError)

    tested.timeRecords().should.toStrictEqual([重なる記録])
  })

  it('プロジェクト未指定の記録同士は時間が重なっても元に戻せます', () => {
    const 削除した記録 = arrangeEndedRecord()
    tested.deleteRecord(削除した記録)
    const 重なる記録 = tested.startRecording(記録の途中の時刻)

    tested.restoreRecord(削除した記録)

    tested.timeRecords().should.have.deep.members([削除した記録, 重なる記録])
  })

  it('異なるプロジェクトの記録と時間が重なっても元に戻せます', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 調査の記録 = tested.startRecording(記録の途中の時刻, tested.registerProject('調査'))

    tested.restoreRecord(削除した記録)

    tested.timeRecords().should.have.deep.members([削除した記録, 調査の記録])
  })

  it('終了時刻と同じ時刻に始まる同じプロジェクトの記録があっても元に戻せます', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 直後の記録 = tested.startRecording(終了時刻, 開発)

    tested.restoreRecord(削除した記録)

    tested.timeRecords().should.have.deep.members([削除した記録, 直後の記録])
  })

  it('削除した記録の開始時刻に終わった同じプロジェクトの記録があっても元に戻せます', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 直前の記録 = tested.endRecording(tested.startRecording(直前の記録の開始時刻, 開発), 開始時刻)

    tested.restoreRecord(削除した記録)

    tested.timeRecords().should.have.deep.members([削除した記録, 直前の記録])
  })

  it('削除した記録の時間内に終わった同じプロジェクトの記録がある場合は元に戻せません', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 重なる記録 = tested.endRecording(tested.startRecording(時間内の記録の開始時刻, 開発), 時間内の記録の終了時刻)

    expect(() => { tested.restoreRecord(削除した記録) }).toThrow(RecordOverlapError)

    tested.timeRecords().should.toStrictEqual([重なる記録])
  })

  // [記録の削除・利用者 追加1] 削除の拒否で復元の対象が変わらないことを守るテストとして解除します。
  it.skip('別の利用者の記録の削除を拒否された後も直近に削除した記録を元に戻せます', () => {
    const 削除した記録 = arrangeEndedRecord()
    tested.deleteRecord(削除した記録)
    const 別の利用者の記録 = 別の利用者.startRecording(開始時刻)
    expect(() => { tested.deleteRecord(別の利用者の記録) }).toThrow(RecordNotOwnedError)

    tested.restoreRecord(削除した記録)

    tested.timeRecords().should.toStrictEqual([削除した記録])
  })

  // [記録の削除・利用者 追加2] 対象違いの復元の拒否で復元の対象が変わらないことを守るテストとして解除します。
  it.skip('直近でない記録の復元を拒否された後も直近に削除した記録を元に戻せます', () => {
    const 先に削除した記録 = arrangeEndedRecord()
    const 直近に削除した記録 = arrangeEndedRecord()
    tested.deleteRecord(先に削除した記録)
    tested.deleteRecord(直近に削除した記録)
    expect(() => { tested.restoreRecord(先に削除した記録) }).toThrow(RecordNotRestorableError)

    tested.restoreRecord(直近に削除した記録)

    tested.timeRecords().should.toStrictEqual([直近に削除した記録])
  })

  // [記録の削除・利用者 追加3] 前に削除した記録を破棄し続けることを守るテストとして解除します。
  it.skip('直近に削除した記録を元に戻した後も前に削除した記録は元に戻せません', () => {
    const 先に削除した記録 = arrangeEndedRecord()
    const 直近に削除した記録 = arrangeEndedRecord()
    tested.deleteRecord(先に削除した記録)
    tested.deleteRecord(直近に削除した記録)
    tested.restoreRecord(直近に削除した記録)

    expect(() => { tested.restoreRecord(先に削除した記録) }).toThrow(RecordNotRestorableError)

    tested.timeRecords().should.toStrictEqual([直近に削除した記録])
  })

  // [記録の削除・利用者 追加4] 復元した記録を削除し直せることを守るテストとして解除します。
  it.skip('元に戻した記録をもう一度削除すると再び元に戻せます', () => {
    const 記録 = arrangeEndedRecord()
    tested.deleteRecord(記録)
    tested.restoreRecord(記録)
    tested.deleteRecord(記録)

    tested.restoreRecord(記録)

    tested.timeRecords().should.toStrictEqual([記録])
  })

  // [記録の削除・利用者 追加5] 復元の対象の確認を重なりの判定より先に行うことを守るテストとして解除します。
  it.skip('元に戻したプロジェクトの記録をもう一度戻そうとすると重なりではなく対象外として拒否されます', () => {
    const 記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(記録)
    tested.restoreRecord(記録)

    expect(() => { tested.restoreRecord(記録) }).toThrow(RecordNotRestorableError)

    tested.timeRecords().should.toStrictEqual([記録])
  })

  // [記録の削除・利用者 追加6] 削除前からある重なりの拒否を守るテストとして解除します。
  it.skip('削除する前から同じプロジェクトの記録と重なっていた記録は元に戻せません', () => {
    const 削除する記録 = arrangeEndedRecord(開発)
    const 重なる記録 = tested.startRecording(記録の途中の時刻, 開発)
    tested.deleteRecord(削除する記録)

    expect(() => { tested.restoreRecord(削除する記録) }).toThrow(RecordOverlapError)

    tested.timeRecords().should.toStrictEqual([重なる記録])
  })

  // [記録の削除・利用者 追加7] 開始をまたぐ記録との重なりを守るテストとして解除します。
  it.skip('削除した記録の開始をまたぐ同じプロジェクトの終了済みの記録がある場合は元に戻せません', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 重なる記録 = tested.endRecording(tested.startRecording(直前の記録の開始時刻, 開発), 記録の途中の時刻)

    expect(() => { tested.restoreRecord(削除した記録) }).toThrow(RecordOverlapError)

    tested.timeRecords().should.toStrictEqual([重なる記録])
  })

  // [記録の削除・利用者 追加8] 終了をまたぐ記録との重なりを守るテストとして解除します。
  it.skip('削除した記録の終了をまたぐ同じプロジェクトの終了済みの記録がある場合は元に戻せません', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 重なる記録 = tested.endRecording(tested.startRecording(記録の途中の時刻, 開発), 後の記録の終了時刻)

    expect(() => { tested.restoreRecord(削除した記録) }).toThrow(RecordOverlapError)

    tested.timeRecords().should.toStrictEqual([重なる記録])
  })

  // [記録の削除・利用者 追加9] 時間全体を含む記録との重なりを守るテストとして解除します。
  it.skip('削除した記録の時間全体を含む同じプロジェクトの終了済みの記録がある場合は元に戻せません', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 重なる記録 = tested.endRecording(tested.startRecording(直前の記録の開始時刻, 開発), 後の記録の終了時刻)

    expect(() => { tested.restoreRecord(削除した記録) }).toThrow(RecordOverlapError)

    tested.timeRecords().should.toStrictEqual([重なる記録])
  })

  // [記録の削除・利用者 追加10] 前に始まった記録中の記録との重なりを守るテストとして解除します。
  it.skip('削除した記録より前に始まった同じプロジェクトの記録中の記録がある場合は元に戻せません', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 重なる記録 = tested.startRecording(直前の記録の開始時刻, 開発)

    expect(() => { tested.restoreRecord(削除した記録) }).toThrow(RecordOverlapError)

    tested.timeRecords().should.toStrictEqual([重なる記録])
  })

  // [記録の削除・利用者 追加11] 複数の記録を重なりの対象にすることを守るテストとして解除します。
  it.skip('同じプロジェクトに重ならない記録があっても重なる記録が一件あれば元に戻せません', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 直前の記録 = tested.endRecording(tested.startRecording(直前の記録の開始時刻, 開発), 開始時刻)
    const 重なる記録 = tested.endRecording(tested.startRecording(時間内の記録の開始時刻, 開発), 時間内の記録の終了時刻)
    const 直後の記録 = tested.startRecording(終了時刻, 開発)

    expect(() => { tested.restoreRecord(削除した記録) }).toThrow(RecordOverlapError)

    tested.timeRecords().should.have.deep.members([直前の記録, 重なる記録, 直後の記録])
  })

  // [記録の削除・利用者 追加12] 重なりの拒否で復元の対象が変わらないことを守るテストとして解除します。
  it.skip('重なりで復元を拒否された記録は重なる記録を削除した記録の開始時刻で終了すると元に戻せます', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 重なる記録 = tested.startRecording(直前の記録の開始時刻, 開発)
    expect(() => { tested.restoreRecord(削除した記録) }).toThrow(RecordOverlapError)
    const 終了した記録 = tested.endRecording(重なる記録, 開始時刻)

    tested.restoreRecord(削除した記録)

    tested.timeRecords().should.have.deep.members([削除した記録, 終了した記録])
  })

  // [記録の削除・利用者 追加13] 記録中に削除した記録と終了済みの記録の重なりを守るテストとして解除します。
  it.skip('記録中に削除した記録は開始より後に終わった同じプロジェクトの記録があると元に戻せません', () => {
    const 削除した記録 = tested.startRecording(開始時刻, 開発)
    tested.deleteRecord(削除した記録)
    const 重なる記録 = tested.endRecording(tested.startRecording(時間内の記録の開始時刻, 開発), 時間内の記録の終了時刻)

    expect(() => { tested.restoreRecord(削除した記録) }).toThrow(RecordOverlapError)

    tested.timeRecords().should.toStrictEqual([重なる記録])
  })

  // [記録の削除・利用者 追加14] 記録中に削除した記録の開始時刻の境界を守るテストとして解除します。
  it.skip('記録中に削除した記録は開始時刻に終わった同じプロジェクトの記録があっても元に戻せます', () => {
    const 削除した記録 = tested.startRecording(開始時刻, 開発)
    tested.deleteRecord(削除した記録)
    const 直前の記録 = tested.endRecording(tested.startRecording(直前の記録の開始時刻, 開発), 開始時刻)

    tested.restoreRecord(削除した記録)

    tested.timeRecords().should.have.deep.members([削除した記録, 直前の記録])
  })

  // [記録の削除・利用者 追加15] 一覧側だけが未指定の重なりを許すことを守るテストとして解除します。
  it.skip('プロジェクトの記録はプロジェクト未指定の記録と時間が重なっても元に戻せます', () => {
    const 削除した記録 = arrangeEndedRecord(開発)
    tested.deleteRecord(削除した記録)
    const 未指定の記録 = tested.startRecording(記録の途中の時刻)

    tested.restoreRecord(削除した記録)

    tested.timeRecords().should.have.deep.members([削除した記録, 未指定の記録])
  })

  // [記録の削除・利用者 追加16] 戻す側だけが未指定の重なりを許すことを守るテストとして解除します。
  it.skip('プロジェクト未指定の記録はプロジェクトの記録と時間が重なっても元に戻せます', () => {
    const 削除した記録 = arrangeEndedRecord()
    tested.deleteRecord(削除した記録)
    const 開発の記録 = tested.startRecording(記録の途中の時刻, 開発)

    tested.restoreRecord(削除した記録)

    tested.timeRecords().should.have.deep.members([削除した記録, 開発の記録])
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
