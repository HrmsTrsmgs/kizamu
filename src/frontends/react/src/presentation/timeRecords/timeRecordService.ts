import type { TimeRecord } from 'kizamu-domain-typescript'
import type { TimeRecordPresentation } from './timeRecordPresentation'

export type TimeRecordService = {
  getTimeRecords: () => Promise<readonly TimeRecordPresentation[]>
  startTimeRecord: () => Promise<TimeRecordPresentation>
  endTimeRecord: (record: TimeRecord) => Promise<TimeRecordPresentation>
}
