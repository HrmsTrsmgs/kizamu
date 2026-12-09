import { randomUUID } from 'node:crypto'
import type { TimeRecordIdProvider } from '../../application/timeRecords/timeRecordOperations.js'

/**
 * 記録を開始するたびに新しいバージョン4のUUIDを発行します。
 * @returns 新しい作業記録を識別する UUID の文字列。
 */
export const timeRecordIdProvider: TimeRecordIdProvider = () => randomUUID()
