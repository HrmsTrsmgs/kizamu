import { beforeEach, describe, test } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord, User } from 'kizamu-domain-typescript'
import { TimeRecordOperations } from '../../../../../src/backends/node/application/timeRecordOperations.js'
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
    new User('first-user'),
    { find: () => state, getOrCreate: () => state },
    () => `issued-${nextId++}`,
    () => now,
  )
})

test('二件の記録を開始すると、一覧には開始した記録が保存順に返されます', () => {
  const first = tested.start()
  const second = tested.start()

  tested.getRecords().should.toStrictEqual([first, second])
})

describe.each([
  { status: '記録中', previousEndedAt: null, requestedAt: 終了時刻 },
  { status: '終了済み', previousEndedAt: 終了時刻, requestedAt: 再終了時刻 },
])('$statusの記録が先に保存されているとき', ({ previousEndedAt, requestedAt }) => {
  let 最初の記録: TimeRecord
  let 次の記録: TimeRecord

  beforeEach(() => {
    最初の記録 = new TimeRecord('1', 開始時刻, previousEndedAt)
    次の記録 = new TimeRecord('2', 次の開始時刻, null)
    state.add(最初の記録)
    state.add(次の記録)
    now = requestedAt
  })

  test('先に保存した記録を終了すると、一覧ではその記録だけに今回の終了時刻が反映されます', () => {
    tested.end(最初の記録.id)

    tested.getRecords().should.toStrictEqual([new TimeRecord(最初の記録.id, 開始時刻, requestedAt), 次の記録])
  })
})
