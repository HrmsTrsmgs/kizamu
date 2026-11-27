import type { TimeRecordViewData } from './timeRecordViewData'

export class PendingTimeRecordLoads {
  private readonly updatesByLoad = new Set<TimeRecordViewData[]>()

  start(): { updatedRecords: readonly TimeRecordViewData[], finish: () => void } {
    const updatedRecords: TimeRecordViewData[] = []
    this.updatesByLoad.add(updatedRecords)
    return {
      updatedRecords,
      finish: () => { this.updatesByLoad.delete(updatedRecords) },
    }
  }

  recordUpdate(record: TimeRecordViewData) {
    for (const updatedRecords of this.updatesByLoad) updatedRecords.push(record)
  }
}
