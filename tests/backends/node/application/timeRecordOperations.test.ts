import { beforeEach, describe, test, vi } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordAlreadyEndedError, TimeRecordOperations } from '../../../../src/backends/node/application/timeRecordOperations.js'
import { TimeRecordNotFoundError, type TimeRecordRepository } from '../../../../src/backends/node/application/timeRecordRepository.js'

const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
const 次の開始時刻 = Temporal.Instant.from('2026-08-01T09:30:00Z')
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
const 再終了時刻 = Temporal.Instant.from('2026-08-01T11:00:00Z')
const state = {
  add: vi.fn<TimeRecordRepository['add']>(),
  update: vi.fn<TimeRecordRepository['update']>(),
  all: vi.fn<TimeRecordRepository['all']>(),
}
let now: Temporal.Instant
let tested: TimeRecordOperations

beforeEach(() => {
  vi.resetAllMocks()
  let nextId = 1
  now = 開始時刻
  tested = new TimeRecordOperations(state, () => 'issued-' + nextId++, () => now)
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

describe('記録中の記録の終了', () => {
  const record = TimeRecord.start('record', 開始時刻)

  beforeEach(() => {
    保存済みの記録を用意する(record)
    now = 終了時刻
  })

  test('指定した記録を終了すると、その識別子と開始時刻と今回の終了時刻が返されます', () => {
    tested.end(record.id).should.toStrictEqual(new TimeRecord(record.id, 開始時刻, 終了時刻))
    state.update.mock.calls.map(([id]) => id).should.deep.equal([record.id])
  })
})

test('終了済みの記録の終了を要求すると終了済みのエラーが投げられます', () => {
  const record = new TimeRecord('record', 開始時刻, 終了時刻)
  保存済みの記録を用意する(record)
  now = 再終了時刻

  const 終了する = () => tested.end(record.id)

  終了する.should.throw(TimeRecordAlreadyEndedError)
})

test('保存先にない記録の終了を要求すると不在のエラーが投げられます', () => {
  state.update.mockImplementation(() => { throw new TimeRecordNotFoundError() })

  const 終了する = () => tested.end('missing-id')

  終了する.should.throw(TimeRecordNotFoundError)
})

function 保存済みの記録を用意する(record: TimeRecord) {
  state.update.mockImplementation((_, update) => update(record))
}
