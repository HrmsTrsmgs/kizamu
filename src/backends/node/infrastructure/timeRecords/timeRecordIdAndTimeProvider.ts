import { randomUUID } from 'node:crypto'
import { Temporal } from 'temporal-polyfill'
import type { TimeRecordIdAndTimeProvider } from '../../application/timeRecordOperations.js'

export const timeRecordIdAndTimeProvider: TimeRecordIdAndTimeProvider = {
  newId: () => randomUUID(),
  now: () => Temporal.Instant.fromEpochMilliseconds(Date.now()),
}
