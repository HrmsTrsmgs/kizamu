import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { test } from 'vitest'
import { toTimeRecordResponse } from '../../../../../src/backends/node/api/timeRecords/timeRecordResponse.js'

const 開始時刻 = Temporal.Instant.from('2026-08-01T18:00:00.1234+09:00')
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00.5678Z')

test.each([
  { name: '記録中', endedAt: null, endedAtJson: null },
  { name: '終了済み', endedAt: 終了時刻, endedAtJson: '2026-08-01T10:30:00.567Z' },
])('$nameの作業記録を識別子とミリ秒3桁の時刻を持つ応答に変換します', ({ endedAt, endedAtJson }) => {
  const record = new TimeRecord('record', 開始時刻, endedAt)

  toTimeRecordResponse(record).should.deep.equal({
    id: 'record',
    startedAt: '2026-08-01T09:00:00.123Z',
    endedAt: endedAtJson,
  })
})
