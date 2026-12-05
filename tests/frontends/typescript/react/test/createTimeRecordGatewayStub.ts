import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import type { TimeRecordGateway } from '../../../../../src/frontends/typescript/react/src/presentation/timeRecords/timeRecordGateway'

/** 開始要求への既定の応答として返す未終了の記録。 */
const 記録 = TimeRecord.start('record', Temporal.Instant.from('2026-08-01T09:00:00Z'))
/** 既定の終了応答が持つ、開始から90分後の時刻。 */
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')

/**
 * 空の一覧と固定の開始・終了応答を返す代役を作ります。
 * @param overrides テストの前提に合わせて個別に置き換える操作。
 */
export function createTimeRecordGatewayStub(
  overrides: Partial<TimeRecordGateway> = {},
): TimeRecordGateway {
  return {
    getTimeRecords: async () => [],
    startTimeRecord: async () => 記録,
    endTimeRecord: async () => 記録.end(終了時刻),
    ...overrides,
  }
}
