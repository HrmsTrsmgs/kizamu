// @vitest-environment node
import { describe, it } from 'vitest'
import {
  timeRecordListReducer,
  type TimeRecordListViewAction,
} from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecordListReducer'
import { presentedRecord, timestamp } from '../../test/timeRecords'

const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
const 開始時刻 = timestamp('2026-08-01T09:00:00Z')
const 終了時刻 = timestamp('2026-08-01T10:30:00Z')
const 記録 = presentedRecord(記録ID, 開始時刻)
const 終了済み記録 = presentedRecord(記録ID, 開始時刻, 終了時刻)

describe('timeRecordListReducer', () => {
  describe('取得した一覧に同じIDの記録が複数あるとき', () => {
    const 変更しない記録 = presentedRecord('保存済み', 開始時刻, 終了時刻)
    const 別表記の開始時刻 = timestamp('2026-08-01T18:00:00.0000000+09:00')
    const 最後の更新 = presentedRecord(記録ID, 別表記の開始時刻, 終了時刻)

    const 一覧取得 = {
      type: 'recordsLoaded',
      records: [記録, 変更しない記録, 記録],
      updatedRecords: [記録, 最後の更新],
    } satisfies TimeRecordListViewAction

    it('一覧の各位置を保ち同じIDの記録だけを最後に受け取った記録で置き換えます', () => {
      const tested = timeRecordListReducer([], 一覧取得)

      tested.should.toStrictEqual([最後の更新, 変更しない記録, 最後の更新])
      tested[0].should.equal(最後の更新)
      tested[1].should.equal(変更しない記録)
      tested[2].should.equal(最後の更新)
    })

    it('置き換えた記録の開始時刻は最後の更新のISO表記を保持します', () => {
      const tested = timeRecordListReducer([], 一覧取得)

      tested[0].isoText.startedAt.should.equal(別表記の開始時刻.isoText)
    })
  })

  it('取得した一覧にない記録は、一覧取得中の更新に最初に現れた順に一度ずつ追加します', () => {
    const 過去の記録 = presentedRecord('保存済み', 開始時刻, 終了時刻)
    const 別の記録 = presentedRecord('別の記録', 開始時刻)
    const 次の記録 = presentedRecord('次の記録', 開始時刻)

    const tested = timeRecordListReducer([], {
      type: 'recordsLoaded',
      records: [過去の記録],
      updatedRecords: [記録, 別の記録, 記録, 次の記録, 終了済み記録, 終了済み記録],
    })

    tested.should.toStrictEqual([過去の記録, 終了済み記録, 別の記録, 次の記録])
    tested[1].should.equal(終了済み記録)
  })

  it('新しく取得した一覧を応答順で保持します', () => {
    const 別の記録 = presentedRecord('別の記録', 開始時刻)

    const tested = timeRecordListReducer([終了済み記録], { type: 'recordsLoaded', records: [別の記録, 記録] })

    tested.should.toStrictEqual([別の記録, 記録])
  })

  it('開始した記録は既存の記録一覧の末尾に追加します', () => {
    const 別の記録 = presentedRecord('別の記録', 開始時刻)

    const tested = timeRecordListReducer([終了済み記録], { type: 'recordStarted', record: 別の記録 })

    tested.should.toStrictEqual([終了済み記録, 別の記録])
  })

  it('終了した記録は一覧の元の位置で更新します', () => {
    const 別の記録 = presentedRecord('別の記録', 開始時刻)

    const tested = timeRecordListReducer([別の記録, 記録], { type: 'recordEnded', record: 終了済み記録 })

    tested.should.toStrictEqual([別の記録, 終了済み記録])
  })
})
