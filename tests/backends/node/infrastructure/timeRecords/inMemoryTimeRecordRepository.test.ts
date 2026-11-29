import { beforeEach, describe, test } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord, TimeRecordAlreadyEndedError } from 'kizamu-domain-typescript'
import { TimeRecordNotFoundError } from '../../../../../src/backends/node/application/timeRecordRepository.js'
import { InMemoryTimeRecordRepository } from '../../../../../src/backends/node/infrastructure/timeRecords/inMemoryTimeRecordRepository.js'

describe('メモリ上の記録', () => {
  const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
  const 次の開始時刻 = Temporal.Instant.from('2026-08-01T09:30:00Z')
  const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
  let tested: InMemoryTimeRecordRepository
  let 最初の記録: TimeRecord
  let 次の記録: TimeRecord

  beforeEach(() => {
    tested = new InMemoryTimeRecordRepository()
    最初の記録 = TimeRecord.start('first', 開始時刻)
    次の記録 = TimeRecord.start('second', 次の開始時刻)
  })

  test('作業記録を追加していない場合は空の一覧を取得できます', () => {
    tested.all().should.toStrictEqual([])
  })

  test('空の保存先で記録を更新するとTimeRecordNotFoundErrorが投げられます', () => {
    const 更新する = () => tested.update(最初の記録.id, record => record.end(終了時刻))

    更新する.should.throw(TimeRecordNotFoundError)
    tested.all().should.toStrictEqual([])
  })

  test('作業記録を一件追加すると一覧にはその記録だけが含まれます', () => {
    tested.add(最初の記録)

    tested.all().should.toStrictEqual([最初の記録])
  })

  test('作業記録を二件追加すると開始時刻によらず一覧には追加順に並びます', () => {
    tested.add(次の記録)
    tested.add(最初の記録)

    tested.all().should.toStrictEqual([次の記録, 最初の記録])
  })

  test('一覧の取得後に記録を追加・更新しても取得済みの一覧は取得時点の内容を保ちます', () => {
    tested.add(最初の記録)
    const 一覧 = tested.all()

    tested.add(次の記録)
    const 終了した記録 = 最初の記録.end(終了時刻)
    tested.update(最初の記録.id, (record) => record.end(終了時刻))

    一覧.should.toStrictEqual([最初の記録])
    tested.all().should.toStrictEqual([終了した記録, 次の記録])
  })

  test('更新処理が失敗しても保存済みの記録と一覧の順序は変わりません', () => {
    const 終了済みの記録 = new TimeRecord(最初の記録.id, 開始時刻, 終了時刻)
    tested.add(終了済みの記録)
    tested.add(次の記録)

    const 更新する = () => tested.update(終了済みの記録.id, record => record.end(終了時刻.add({ minutes: 30 })))

    更新する.should.throw(TimeRecordAlreadyEndedError)
    tested.all().should.toStrictEqual([終了済みの記録, 次の記録])
  })

  describe('二件の記録が保存済みのとき', () => {
    beforeEach(() => {
      tested.add(最初の記録)
      tested.add(次の記録)
    })

    test('指定した記録を更新すると更新後の記録が返り一覧の元の位置に保存されます', () => {
      const 終了した記録 = 最初の記録.end(終了時刻)

      tested.update(最初の記録.id, record => record.end(終了時刻)).should.toStrictEqual(終了した記録)

      tested.all().should.toStrictEqual([終了した記録, 次の記録])
    })

    test('未保存の記録を更新するとTimeRecordNotFoundErrorが投げられ、保存済みの記録は変わりません', () => {
      const 更新する = () => tested.update('unsaved', (record) => record.end(終了時刻))
      更新する.should.throw(TimeRecordNotFoundError)
      tested.all().should.toStrictEqual([最初の記録, 次の記録])
    })
  })
})
