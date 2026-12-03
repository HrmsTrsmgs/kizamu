import { Temporal } from 'temporal-polyfill'
import type { TimeProvider } from '../../application/timeRecords/timeRecordOperations.js'

/** 作業の開始・終了に使うシステム時刻を、Unixエポックからのミリ秒精度で取得します。 */
export const timeProvider: TimeProvider = () => Temporal.Instant.fromEpochMilliseconds(Date.now())
