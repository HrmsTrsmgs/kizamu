import { Temporal } from 'temporal-polyfill'
import type { TimeProvider } from '../../application/timeRecords/timeRecordOperations.js'

/**
 * 作業の開始・終了に利用する現在のシステム時刻を提供します。
 * @returns 呼び出し時点のシステム時刻をミリ秒精度で表す瞬間。
 */
export const timeProvider: TimeProvider = () => Temporal.Instant.fromEpochMilliseconds(Date.now())
