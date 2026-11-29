import { Temporal } from 'temporal-polyfill'
import type { TimeProvider } from '../../application/timeRecordOperations.js'

export const timeProvider: TimeProvider = () => Temporal.Instant.fromEpochMilliseconds(Date.now())
