// @vitest-environment node
import { beforeEach, describe, it } from 'vitest'
import { TimeRecordLoadTracker } from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecordLoadTracker'
import { presentedRecord, timestamp } from '../../test/timeRecords'

const 開始時刻 = timestamp('2026-08-01T09:00:00Z')
const 記録 = presentedRecord('記録', 開始時刻)
const 終了済み記録 = presentedRecord('記録', 開始時刻, timestamp('2026-08-01T10:30:00Z'))
const 次の記録 = presentedRecord('次の記録', timestamp('2026-08-01T11:00:00Z'))

describe('TimeRecordLoadTracker', () => {
  let tested: TimeRecordLoadTracker

  beforeEach(() => {
    tested = new TimeRecordLoadTracker()
  })

  it('複数の記録一覧を並行して取得すると、各要求の開始後に届いた記録の更新だけが到着順に残ります', () => {
    const 先の取得 = tested.start()
    tested.recordUpdate(記録)
    const 後の取得 = tested.start()
    tested.recordUpdate(終了済み記録)
    tested.recordUpdate(次の記録)

    先の取得.updatedRecords.should.toStrictEqual([記録, 終了済み記録, 次の記録])
    後の取得.updatedRecords.should.toStrictEqual([終了済み記録, 次の記録])
  })

  it('一覧取得の開始から完了まで応答を反映でき、完了後は反映しません', () => {
    const load = tested.start()
    load.isCurrent().should.equal(true)

    load.finish()

    load.isCurrent().should.equal(false)
  })

  it('以前の一覧取得を無効にしても、その後の一覧取得の応答は反映でき、更新を引き継ぎます', () => {
    const 先の取得 = tested.start()
    const 重なった取得 = tested.start()

    tested.invalidate()
    const 後の取得 = tested.start()
    tested.recordUpdate(記録)

    先の取得.isCurrent().should.equal(false)
    重なった取得.isCurrent().should.equal(false)
    先の取得.updatedRecords.should.toStrictEqual([])
    重なった取得.updatedRecords.should.toStrictEqual([])
    後の取得.isCurrent().should.equal(true)
    後の取得.updatedRecords.should.toStrictEqual([記録])
  })

  it('無効化した取得の完了によって、新しい取得を無効にしません', () => {
    const 先の取得 = tested.start()
    tested.invalidate()
    const 後の取得 = tested.start()

    先の取得.finish()

    後の取得.isCurrent().should.equal(true)
  })

  it('記録一覧の取得が一件完了すると、それ以降の記録の更新は取得中の要求だけに加わります', () => {
    const 先の取得 = tested.start()
    const 後の取得 = tested.start()
    tested.recordUpdate(記録)

    後の取得.finish()
    tested.recordUpdate(終了済み記録)
    先の取得.finish()
    tested.recordUpdate(次の記録)

    後の取得.updatedRecords.should.toStrictEqual([記録])
    先の取得.updatedRecords.should.toStrictEqual([記録, 終了済み記録])
  })
})
