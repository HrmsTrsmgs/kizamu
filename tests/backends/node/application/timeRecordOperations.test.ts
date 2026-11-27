import { beforeEach, describe, test, vi } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord, User } from 'kizamu-domain-typescript'
import { TimeRecordOperations } from '../../../../src/backends/node/application/timeRecordOperations.js'
import { TimeRecordNotFoundError } from '../../../../src/backends/node/application/timeRecordRepository.js'

const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
const 次の開始時刻 = Temporal.Instant.from('2026-08-01T09:30:00Z')
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
const 再終了時刻 = Temporal.Instant.from('2026-08-01T11:00:00Z')
const state = {
  add: vi.fn<(record: TimeRecord) => void>(),
  find: vi.fn<(id: string) => TimeRecord | undefined>(),
  replace: vi.fn<(record: TimeRecord) => void>(),
  all: vi.fn<() => readonly TimeRecord[]>(),
}
let now: Temporal.Instant
let tested: TimeRecordOperations

beforeEach(() => {
  vi.resetAllMocks()
  let nextId = 1
  now = 開始時刻
  tested = new TimeRecordOperations(
    new User('first-user'),
    { find: () => state, getOrCreate: () => state },
    () => 'issued-' + nextId++,
    () => now,
  )
})

test('開始を要求するたびに発行元の識別子とその時点の現在時刻が返されます', () => {
  const first = tested.start()
  now = 次の開始時刻
  const second = tested.start()

  first.id.should.equal('issued-1')
  first.startedAt.should.deep.equal(開始時刻)
  second.id.should.equal('issued-2')
  second.startedAt.should.deep.equal(次の開始時刻)
})

test('開始した記録を保存先へ追加するよう要求します', () => {
  const record = tested.start()

  state.add.mock.calls.should.toStrictEqual([[record]])
})

describe.each([
  { status: '記録中', previousEndedAt: null, requestedAt: 終了時刻 },
  { status: '終了済み', previousEndedAt: 終了時刻, requestedAt: 再終了時刻 },
])('$statusの記録の終了', ({ previousEndedAt, requestedAt }) => {
  let record: TimeRecord

  beforeEach(() => {
    record = new TimeRecord('record', 開始時刻, previousEndedAt)
    state.find.mockReturnValue(record)
    now = requestedAt
  })

  test('指定した記録を終了すると、その識別子と開始時刻と今回の終了時刻が返されます', () => {
    tested.end(record.id).should.toStrictEqual(new TimeRecord(record.id, 開始時刻, requestedAt))
  })

  test('指定した記録を終了するとその記録の更新を保存先に要求します', () => {
    tested.end(record.id)

    state.find.mock.calls.should.deep.equal([[record.id]])
    state.replace.mock.calls.should.toStrictEqual([[new TimeRecord(record.id, 開始時刻, requestedAt)]])
  })
})

test('保存先にない記録の終了を要求しても更新を要求しません', () => {
  const end = () => tested.end('missing-id')

  end.should.throw(TimeRecordNotFoundError)
  state.replace.mock.calls.should.have.length(0)
})
