import { beforeEach, describe, test } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordNotFoundError } from '../../../../../src/backends/node/application/timeRecordOperations.js'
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

  test('作業記録を一件追加すると一覧にはその記録だけが含まれます', () => {
    tested.add(最初の記録)

    tested.all().should.toStrictEqual([最初の記録])
  })

  test('作業記録を二件追加すると開始時刻によらず一覧には追加順に並びます', () => {
    tested.add(次の記録)
    tested.add(最初の記録)

    tested.all().should.toStrictEqual([次の記録, 最初の記録])
  })

  describe('二件の記録が保存済みのとき', () => {
    beforeEach(() => {
      tested.add(最初の記録)
      tested.add(次の記録)
    })

    test('複数の作業記録から識別子で検索すると該当する記録を取得できます', () => {
      ;({ record: tested.find(次の記録.id) }).should.toStrictEqual({ record: 次の記録 })
    })

    test('保存されていない識別子で作業記録を検索するとundefinedが返ります', () => {
      ;({ record: tested.find('unsaved') }).should.have.property('record', undefined)
    })

    describe('最初の記録を終了済みの記録に置き換えるとき', () => {
      let 終了した記録: TimeRecord

      beforeEach(() => {
        終了した記録 = 最初の記録.end(終了時刻)
      })

      test('保存した記録を終了済みの記録に置き換えると、同じ識別子で終了済みの記録を取得できます', () => {
        tested.replace(終了した記録)

        ;({ record: tested.find(最初の記録.id) }).should.toStrictEqual({ record: 終了した記録 })
      })

      test('保存した記録を終了済みの記録に置き換えても、一覧には追加した順に並びます', () => {
        tested.replace(終了した記録)

        tested.all().should.toStrictEqual([終了した記録, 次の記録])
      })
    })

    test('未保存の記録を更新するとTimeRecordNotFoundErrorが投げられ、保存済みの記録は変わりません', () => {
      const 未保存の記録 = TimeRecord.start('unsaved', 開始時刻)

      const 更新する = () => tested.replace(未保存の記録)
      更新する.should.throw(TimeRecordNotFoundError)
      tested.all().should.toStrictEqual([最初の記録, 次の記録])
    })
  })
})
