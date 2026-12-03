import { randomUUID } from 'node:crypto'
import type { TimeRecordIdProvider } from '../../application/timeRecords/timeRecordOperations.js'

/** 記録を開始するたびに新しいバージョン4のUUIDを発行します。 */
export const timeRecordIdProvider: TimeRecordIdProvider = () => randomUUID()
