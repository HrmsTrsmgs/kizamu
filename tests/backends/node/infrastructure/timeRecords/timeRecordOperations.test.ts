import { beforeEach, describe, test } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordAlreadyEndedError, TimeRecordOperations } from '../../../../../src/backends/node/application/timeRecordOperations.js'
import { InMemoryTimeRecordRepository } from '../../../../../src/backends/node/infrastructure/timeRecords/inMemoryTimeRecordRepository.js'

const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
const 次の開始時刻 = Temporal.Instant.from('2026-08-01T09:30:00Z')
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
const 再終了時刻 = Temporal.Instant.from('2026-08-01T11:00:00Z')

let state: InMemoryTimeRecordRepository
let now: Temporal.Instant
let tested: TimeRecordOperations

beforeEach(() => {
  state = new InMemoryTimeRecordRepository()
  let nextId = 1
  now = 開始時刻
  tested = new TimeRecordOperations(
    state,
    () => `issued-${nextId++}`,
    () => now,
  )
})

test('二件の記録を開始すると、一覧には開始した記録が保存順に返されます', () => {
  const first = tested.start()
  const second = tested.start()

  tested.getRecords().should.toStrictEqual([first, second])
})

describe('二件の記録が保存されているとき', () => {
  let 最初の記録: TimeRecord
  let 次の記録: TimeRecord

  beforeEach(() => {
    最初の記録 = TimeRecord.start('1', 開始時刻)
    次の記録 = TimeRecord.start('2', 次の開始時刻)
    state.add(最初の記録)
    state.add(次の記録)
  })

  test('先に保存した記録を終了すると、一覧ではその記録だけに今回の終了時刻が反映されます', () => {
    now = 終了時刻

    tested.end(最初の記録.id)

    tested.getRecords().should.toStrictEqual([new TimeRecord(最初の記録.id, 開始時刻, 終了時刻), 次の記録])
  })

  test('先に保存した終了済みの記録を再び終了しようとしても一覧の記録は変わりません', () => {
    const 終了済みの記録 = new TimeRecord(最初の記録.id, 開始時刻, 終了時刻)
    state.update(最初の記録.id, () => 終了済みの記録)
    now = 再終了時刻

    const 終了する = () => tested.end(終了済みの記録.id)

    終了する.should.throw(TimeRecordAlreadyEndedError)
    tested.getRecords().should.toStrictEqual([終了済みの記録, 次の記録])
  })
})
