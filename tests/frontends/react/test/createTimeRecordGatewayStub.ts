import type { TimeRecordGateway } from '../../../../src/frontends/react/src/presentation/timeRecords/timeRecordGateway'
import { presentedRecord, timestamp } from './timeRecords'

const 開始時刻 = timestamp('2026-08-01T09:00:00Z')
const 終了時刻 = timestamp('2026-08-01T10:30:00Z')

export function createTimeRecordGatewayStub(
  overrides: Partial<TimeRecordGateway> = {},
): TimeRecordGateway {
  return {
    getTimeRecords: async () => [],
    startTimeRecord: async () => presentedRecord('record', 開始時刻),
    endTimeRecord: async () => presentedRecord('record', 開始時刻, 終了時刻),
    ...overrides,
  }
}
