// @vitest-environment node
import { beforeEach, describe, it } from 'vitest'
import { createTimeRecordGatewayMock } from '../../test/createTimeRecordGatewayMock'
import { AuthenticationRequiredError } from '../../../../../../src/frontends/typescript/react/src/presentation/authentication/authenticationRequiredError'
import { TimeRecorderViewModel } from '../../../../../../src/frontends/typescript/react/src/presentation/timeRecords/timeRecorderViewModel'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'

/** 一覧で削除の対象より前に並ぶ終了済みの記録。 */
const 前の記録 = new TimeRecord('前', Temporal.Instant.from('2026-08-01T06:00:00Z'), Temporal.Instant.from('2026-08-01T07:00:00Z'))
/** 通常の削除の対象にする終了済みの記録。 */
const 対象の記録 = new TimeRecord('対象', Temporal.Instant.from('2026-08-01T07:00:00Z'), Temporal.Instant.from('2026-08-01T08:00:00Z'))
/** 一覧で削除の対象より後に並ぶ終了済みの記録。 */
const 後の記録 = new TimeRecord('後', Temporal.Instant.from('2026-08-01T08:00:00Z'), Temporal.Instant.from('2026-08-01T09:00:00Z'))
/** 開始の応答で返り、進行中の一覧にも使う記録。 */
const 進行中の記録 = TimeRecord.start('進行中', Temporal.Instant.from('2026-08-01T09:00:00Z'))
/** 進行中の記録の終了応答として返す記録。 */
const 終了した記録 = 進行中の記録.end(Temporal.Instant.from('2026-08-01T10:00:00Z'))

describe('TimeRecorderViewModelでの記録の削除と復元', () => {
  /** 一覧・開始・終了・削除・復元の応答と要求を制御する通信の代役。 */
  let service: ReturnType<typeof createTimeRecordGatewayMock>
  /** 削除と復元の結果を一覧と操作可否から確認する画面状態。 */
  let tested: TimeRecorderViewModel

  beforeEach(() => {
    service = createTimeRecordGatewayMock(進行中の記録, 終了した記録)
    tested = new TimeRecorderViewModel(service)
  })

  it('記録を削除するとその記録の削除を要求し一覧からなくなります', async () => {
    await arrangeLoadedRecords([前の記録, 対象の記録, 後の記録])

    await tested.deleteRecord(対象の記録)

    service.deleteTimeRecord.should.have.been.calledOnceWith(対象の記録)
    tested.getSnapshot().records.should.toStrictEqual([前の記録, 後の記録])
  })

  it('進行中の記録を削除すると待機中になり次の記録を開始できます', async () => {
    await arrangeLoadedRecords([前の記録, 進行中の記録])

    await tested.deleteRecord(進行中の記録)

    tested.getSnapshot().should.include({ activeRecord: null, canOperate: true })
  })

  it('進行中の記録を削除すると終了を要求せずに削除を要求し一覧からなくなります', async () => {
    await arrangeLoadedRecords([前の記録, 進行中の記録])

    await tested.deleteRecord(進行中の記録)

    service.deleteTimeRecord.should.have.been.calledOnceWith(進行中の記録)
    service.endTimeRecord.should.have.callCount(0)
    tested.getSnapshot().records.should.toStrictEqual([前の記録])
  })

  it('記録開始の応答を待つ間は記録の削除を要求しません', async () => {
    await arrangeLoadedRecords([対象の記録])
    const 応答 = arrangePendingStart()
    const 開始 = tested.toggleRecording()

    await tested.deleteRecord(対象の記録)

    service.deleteTimeRecord.should.have.callCount(0)
    応答.resolve(進行中の記録)
    await 開始
    tested.getSnapshot().records.should.toStrictEqual([対象の記録, 進行中の記録])
  })

  it('記録を削除すると元に戻す対象としてその記録を示します', async () => {
    await arrangeLoadedRecords([対象の記録])

    await tested.deleteRecord(対象の記録)

    tested.should.have.property('restorableRecord', 対象の記録)
  })

  it('記録の削除に失敗すると一覧を残して最新状態を未確認にします', async () => {
    await arrangeLoadedRecords([前の記録, 対象の記録])
    service.deleteTimeRecord.mockRejectedValueOnce(new Error('削除失敗'))

    await tested.deleteRecord(対象の記録)

    tested.getSnapshot().records.should.toStrictEqual([前の記録, 対象の記録])
    tested.getSnapshot().isStateUnconfirmed.should.equal(true)
    tested.should.have.property('restorableRecord', null)
  })

  it('記録の削除で認証エラーになると一覧を残して再ログインが必要になります', async () => {
    await arrangeLoadedRecords([対象の記録])
    service.deleteTimeRecord.mockRejectedValueOnce(new AuthenticationRequiredError())

    await tested.deleteRecord(対象の記録)

    tested.getSnapshot().records.should.toStrictEqual([対象の記録])
    tested.getSnapshot().should.include({ isAuthenticationRequired: true, isStateUnconfirmed: false })
  })

  it('削除した記録を元に戻すと復元を要求し一覧の元の位置に戻ります', async () => {
    await arrangeDeletedTargetFrom([前の記録, 対象の記録, 後の記録])

    await tested.restoreDeletedRecord()

    service.restoreTimeRecord.should.have.been.calledOnceWith(対象の記録)
    tested.getSnapshot().records.should.toStrictEqual([前の記録, 対象の記録, 後の記録])
  })

  it('記録開始の応答を待つ間は記録の復元を要求しません', async () => {
    await arrangeDeletedTargetFrom([対象の記録])
    const 応答 = arrangePendingStart()
    const 開始 = tested.toggleRecording()

    await tested.restoreDeletedRecord()

    service.restoreTimeRecord.should.have.callCount(0)
    応答.resolve(進行中の記録)
    await 開始
    tested.getSnapshot().records.should.toStrictEqual([進行中の記録])
  })

  it('削除した記録を元に戻した後は元に戻す対象がなくなります', async () => {
    await arrangeDeletedTargetFrom([対象の記録])

    await tested.restoreDeletedRecord()

    tested.should.have.property('restorableRecord', null)
  })

  it('記録を削除した後に次の記録を開始すると元に戻す対象がなくなります', async () => {
    await arrangeDeletedTargetFrom([対象の記録])

    await tested.toggleRecording()

    tested.getSnapshot().should.have.property('activeRecord', 進行中の記録)
    tested.should.have.property('restorableRecord', null)
  })

  it('記録開始の応答を待つ間は元に戻す対象が残ります', async () => {
    await arrangeDeletedTargetFrom([対象の記録])
    const 応答 = arrangePendingStart()

    const 開始 = tested.toggleRecording()

    tested.should.have.property('restorableRecord', 対象の記録)
    応答.resolve(進行中の記録)
    await 開始
  })

  it('記録を削除した後に進行中の記録を終了すると元に戻す対象がなくなります', async () => {
    await arrangeDeletedTargetFrom([対象の記録, 進行中の記録])

    await tested.toggleRecording()

    tested.getSnapshot().should.have.property('activeRecord', null)
    tested.should.have.property('restorableRecord', null)
  })

  it('別の記録を続けて削除すると元に戻す対象が後から削除した記録に替わります', async () => {
    await arrangeDeletedTargetFrom([対象の記録, 後の記録])

    await tested.deleteRecord(後の記録)

    tested.should.have.property('restorableRecord', 後の記録)
  })

  it('削除した記録を元に戻せないと一覧を変えずに最新状態を未確認にします', async () => {
    await arrangeDeletedTargetFrom([前の記録, 対象の記録])
    service.restoreTimeRecord.mockRejectedValueOnce(new Error('復元失敗'))

    await tested.restoreDeletedRecord()

    tested.getSnapshot().records.should.toStrictEqual([前の記録])
    tested.getSnapshot().isStateUnconfirmed.should.equal(true)
  })

  // [記録の削除・画面の状態 13] 復元の失敗後も元に戻す対象を保つことを固定するときに解除します。
  it.skip('削除した記録を元に戻せないと元に戻す対象が残ります', async () => {
    await arrangeDeletedTargetFrom([対象の記録])
    service.restoreTimeRecord.mockRejectedValueOnce(new Error('復元失敗'))

    await tested.restoreDeletedRecord()

    tested.should.have.property('restorableRecord', 対象の記録)
  })

  // [記録の削除・画面の状態 14] 復元の認証切れの扱いを固定するときに解除します。
  it.skip('記録の復元で認証エラーになると再ログインが必要になります', async () => {
    await arrangeDeletedTargetFrom([対象の記録])
    service.restoreTimeRecord.mockRejectedValueOnce(new AuthenticationRequiredError())

    await tested.restoreDeletedRecord()

    tested.getSnapshot().isAuthenticationRequired.should.equal(true)
  })

  // [記録の削除・画面の状態 15] 削除の応答待ち中の操作の抑止を固定するときに解除します。
  it.skip('記録の削除の応答を待つ間は次の記録の開始を要求しません', async () => {
    await arrangeLoadedRecords([対象の記録])
    const 応答 = arrangePendingDelete()
    const 削除 = tested.deleteRecord(対象の記録)

    await tested.toggleRecording()

    service.startTimeRecord.should.have.callCount(0)
    応答.resolve()
    await 削除
  })

  // [記録の削除・画面の状態 16] 削除の応答待ち中の操作の抑止を固定するときに解除します。
  it.skip('記録の削除の応答を待つ間は記録の終了を要求しません', async () => {
    await arrangeLoadedRecords([対象の記録, 進行中の記録])
    const 応答 = arrangePendingDelete()
    const 削除 = tested.deleteRecord(対象の記録)

    await tested.toggleRecording()

    service.endTimeRecord.should.have.callCount(0)
    応答.resolve()
    await 削除
  })

  // [記録の削除・画面の状態 17] 削除の応答待ち中の操作の抑止を固定するときに解除します。
  it.skip('記録の削除の応答を待つ間は別の記録の削除を要求しません', async () => {
    await arrangeLoadedRecords([対象の記録, 後の記録])
    const 応答 = arrangePendingDelete()
    const 削除 = tested.deleteRecord(対象の記録)

    await tested.deleteRecord(後の記録)

    service.deleteTimeRecord.should.have.been.calledOnceWith(対象の記録)
    応答.resolve()
    await 削除
  })

  // [記録の削除・画面の状態 18] 復元の応答待ち中の操作の抑止を固定するときに解除します。
  it.skip('記録の復元の応答を待つ間は次の記録の開始を要求しません', async () => {
    await arrangeDeletedTargetFrom([対象の記録])
    const 応答 = arrangePendingRestore()
    const 復元 = tested.restoreDeletedRecord()

    await tested.toggleRecording()

    service.startTimeRecord.should.have.callCount(0)
    応答.resolve()
    await 復元
  })

  // [記録の削除・画面の状態 19] 復元の応答待ち中の操作の抑止を固定するときに解除します。
  it.skip('記録の復元の応答を待つ間は記録の終了を要求しません', async () => {
    await arrangeDeletedTargetFrom([対象の記録, 進行中の記録])
    const 応答 = arrangePendingRestore()
    const 復元 = tested.restoreDeletedRecord()

    await tested.toggleRecording()

    service.endTimeRecord.should.have.callCount(0)
    応答.resolve()
    await 復元
  })

  // [記録の削除・画面の状態 20] 復元の応答待ち中の操作の抑止を固定するときに解除します。
  it.skip('記録の復元の応答を待つ間は別の記録の削除を要求しません', async () => {
    await arrangeDeletedTargetFrom([対象の記録, 後の記録])
    const 応答 = arrangePendingRestore()
    const 復元 = tested.restoreDeletedRecord()

    await tested.deleteRecord(後の記録)

    service.deleteTimeRecord.should.have.been.calledOnceWith(対象の記録)
    応答.resolve()
    await 復元
  })

  // [記録の削除・画面の状態 21] 終了の応答が確定する前は元に戻す対象を保つことを固定するときに解除します。
  it.skip('記録終了の応答を待つ間は元に戻す対象が残ります', async () => {
    await arrangeDeletedTargetFrom([対象の記録, 進行中の記録])
    const 応答 = arrangePendingEnd()

    const 終了 = tested.toggleRecording()

    tested.should.have.property('restorableRecord', 対象の記録)
    応答.resolve(終了した記録)
    await 終了
  })

  // [記録の削除・画面の状態 22] 記録の終了の失敗後も元に戻す対象を保つことを固定するときに解除します。
  it.skip('記録の終了に失敗すると元に戻す対象が残ります', async () => {
    await arrangeDeletedTargetFrom([対象の記録, 進行中の記録])
    service.endTimeRecord.mockRejectedValueOnce(new Error('終了失敗'))

    await tested.toggleRecording()

    tested.should.have.property('restorableRecord', 対象の記録)
  })

  // [記録の削除・画面の状態 23] 次の削除の失敗後も前の元に戻す対象を保つことを固定するときに解除します。
  it.skip('別の記録の削除に失敗すると前の元に戻す対象が残ります', async () => {
    await arrangeDeletedTargetFrom([対象の記録, 後の記録])
    service.deleteTimeRecord.mockRejectedValueOnce(new Error('削除失敗'))

    await tested.deleteRecord(後の記録)

    tested.should.have.property('restorableRecord', 対象の記録)
  })

  /**
   * 指定した一覧を取得して画面に反映し、記録を操作できる状態にします。
   * @param records 初回取得で返す記録の一覧。
   */
  async function arrangeLoadedRecords(records: TimeRecord[]) {
    service.getTimeRecords.mockResolvedValueOnce(records)
    await tested.loadTimeRecords()
  }

  /**
   * 開始の応答を保留し、任意の時点で確定できるようにします。
   * @returns 保留した開始の応答を成功または失敗で完了させる操作。
   */
  function arrangePendingStart() {
    const response = Promise.withResolvers<TimeRecord>()
    service.startTimeRecord.mockReturnValueOnce(response.promise)
    return response
  }

  /**
   * 終了の応答を保留し、任意の時点で確定できるようにします。
   * @returns 保留した終了の応答を成功または失敗で完了させる操作。
   */
  function arrangePendingEnd() {
    const response = Promise.withResolvers<TimeRecord>()
    service.endTimeRecord.mockReturnValueOnce(response.promise)
    return response
  }

  /**
   * 削除の応答を保留し、任意の時点で確定できるようにします。
   * @returns 保留した削除の応答を成功または失敗で完了させる操作。
   */
  function arrangePendingDelete() {
    const response = Promise.withResolvers<void>()
    service.deleteTimeRecord.mockReturnValueOnce(response.promise)
    return response
  }

  /**
   * 復元の応答を保留し、任意の時点で確定できるようにします。
   * @returns 保留した復元の応答を成功または失敗で完了させる操作。
   */
  function arrangePendingRestore() {
    const response = Promise.withResolvers<void>()
    service.restoreTimeRecord.mockReturnValueOnce(response.promise)
    return response
  }

  /**
   * 指定した一覧から対象の記録を削除し、元に戻せる状態にします。元に戻す対象にならなければテストを失敗させます。
   * @param records 初回取得で返す、対象の記録を含む一覧。
   */
  async function arrangeDeletedTargetFrom(records: TimeRecord[]) {
    await arrangeLoadedRecords(records)
    await tested.deleteRecord(対象の記録)
    tested.should.have.property('restorableRecord', 対象の記録)
  }
})
