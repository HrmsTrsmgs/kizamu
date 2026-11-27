import { test, vi } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { timeRecordIdAndTimeProvider } from '../../../../../src/backends/node/infrastructure/timeRecords/timeRecordIdAndTimeProvider.js'

test('記録用の時計はシステムの現在時刻を返します', () => {
  vi.useFakeTimers({ toFake: ['Date'] })
  try {
    vi.setSystemTime(new Date('2026-08-01T09:00:00Z'))

    timeRecordIdAndTimeProvider.now().should.deep.equal(Temporal.Instant.from('2026-08-01T09:00:00Z'))
  } finally {
    vi.useRealTimers()
  }
})

test('新しい記録の識別子にはバージョン4のUUIDを生成します', () => {
  timeRecordIdAndTimeProvider.newId().should.match(/^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i)
})
