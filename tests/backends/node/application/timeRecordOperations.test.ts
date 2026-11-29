import { beforeEach, describe, test, vi } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordAlreadyEndedError, TimeRecordOperations } from '../../../../src/backends/node/application/timeRecordOperations.js'
import { TimeRecordNotFoundError } from '../../../../src/backends/node/application/timeRecordRepository.js'
import { createTimeRecordRepositoryMock } from '../test/createTimeRecordRepositoryMock.js'

const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
const 次の開始時刻 = Temporal.Instant.from('2026-08-01T09:30:00Z')
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
const 再終了時刻 = Temporal.Instant.from('2026-08-01T11:00:00Z')
const state = createTimeRecordRepositoryMock()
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

test('記録を開始するたびに返した記録を要求順に保存先へ追加します', () => {
  const first = tested.start()
  const second = tested.start()

  state.add.mock.calls.should.toStrictEqual([[first], [second]])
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

test('終了時に保存先で予期しない障害が起きると元のエラーを呼び出し元に返します', () => {
  const failure = new Error('storage failure')
  state.update.mockImplementation(() => { throw failure })

  const 終了する = () => tested.end('record')

  終了する.should.throw(failure)
})

test.each([
  { name: '空の一覧', records: [] },
  {
    name: '保存順で記録中と終了済みの記録を含む一覧',
    records: [
      TimeRecord.start('first', 次の開始時刻),
      new TimeRecord('second', 開始時刻, 終了時刻),
    ],
  },
])('保存先が$nameを返すとそのまま記録一覧として取得できます', ({ records }) => {
  state.all.mockReturnValue(records)

  tested.getRecords().should.toStrictEqual(records)
  state.all.should.have.callCount(1)
})

test('保存先が変更されると次の一覧取得は新しい記録を含み取得済みの一覧は変わりません', () => {
  const first = TimeRecord.start('first', 開始時刻)
  const second = TimeRecord.start('second', 次の開始時刻)
  state.all.mockReturnValueOnce([first]).mockReturnValueOnce([first, second])

  const 一覧 = tested.getRecords()
  const 次の一覧 = tested.getRecords()

  一覧.should.toStrictEqual([first])
  次の一覧.should.toStrictEqual([first, second])
  state.all.should.have.callCount(2)
})

function 保存済みの記録を用意する(record: TimeRecord) {
  state.update.mockImplementation((_, update) => update(record))
}
