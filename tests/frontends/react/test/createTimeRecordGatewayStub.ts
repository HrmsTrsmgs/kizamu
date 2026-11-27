import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import type { TimeRecordGateway } from '../../../../src/frontends/react/src/presentation/timeRecords/timeRecordGateway'

const 記録 = TimeRecord.start('record', Temporal.Instant.from('2026-08-01T09:00:00Z'))
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')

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
