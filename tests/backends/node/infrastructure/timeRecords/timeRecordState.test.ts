import { beforeEach, describe, test } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordNotFoundError } from '../../../../../src/backends/node/application/timeRecordOperations.js'
import { InMemoryTimeRecordState } from '../../../../../src/backends/node/infrastructure/timeRecords/timeRecordState.js'

describe('メモリ上の記録', () => {
  const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
  const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
  let tested: InMemoryTimeRecordState
  let first: TimeRecord
  let second: TimeRecord
  let ended: TimeRecord

  beforeEach(() => {
    tested = new InMemoryTimeRecordState()
    first = TimeRecord.start('first', 開始時刻)
    second = TimeRecord.start('second', 開始時刻)
    tested.add(first)
    tested.add(second)
    ended = first.end(終了時刻)
  })

  test('保存した記録を終了済みの記録に置き換えると、同じ識別子で終了済みの記録を取得できます', () => {
    tested.replace(ended)

    ;({ record: tested.find('first') }).should.toStrictEqual({ record: ended })
  })

  test('保存した記録を終了済みの記録に置き換えても、一覧には追加した順に並びます', () => {
    tested.replace(ended)

    tested.all().should.toStrictEqual([ended, second])
  })

  test('未保存の記録を更新するとTimeRecordNotFoundErrorが投げられ、保存済みの記録は変わりません', () => {
    const 未保存の記録 = TimeRecord.start('unsaved', 開始時刻)

    const 更新する = () => tested.replace(未保存の記録)
    更新する.should.throw(TimeRecordNotFoundError)

    tested.all().should.toStrictEqual([first, second])
  })
})
