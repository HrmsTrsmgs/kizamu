import type { TimeRecord } from 'kizamu-domain-typescript'
import type { TimeRecordViewData } from './timeRecordViewData'

export type TimeRecordGateway = {
  getTimeRecords: () => Promise<readonly TimeRecordViewData[]>
  startTimeRecord: () => Promise<TimeRecordViewData>
  endTimeRecord: (record: TimeRecord) => Promise<TimeRecordViewData>
}
