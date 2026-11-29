import { randomUUID } from 'node:crypto'
import type { TimeRecordIdProvider } from '../../application/timeRecordOperations.js'

export const timeRecordIdProvider: TimeRecordIdProvider = () => randomUUID()
