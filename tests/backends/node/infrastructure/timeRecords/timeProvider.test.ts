import { afterEach, beforeEach, test, vi } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { timeProvider as tested } from '../../../../../src/backends/node/infrastructure/timeRecords/timeProvider.js'

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
})

afterEach(() => {
  vi.useRealTimers()
})

test('記録用の時計はシステムの現在時刻を返します', () => {
  vi.setSystemTime(new Date('2026-08-01T09:00:00Z'))

  tested().should.deep.equal(Temporal.Instant.from('2026-08-01T09:00:00Z'))
})
