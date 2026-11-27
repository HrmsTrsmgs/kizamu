import type { TimeRecord } from 'kizamu-domain-typescript'

export type TimeRecordGateway = {
  getTimeRecords: () => Promise<readonly TimeRecord[]>
  startTimeRecord: () => Promise<TimeRecord>
  endTimeRecord: (record: TimeRecord) => Promise<TimeRecord>
}
