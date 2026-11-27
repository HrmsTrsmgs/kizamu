import type { TimeRecordViewData } from './timeRecordViewData'

/** 一覧応答を待つ間に確定した記録操作を、取得ごとに追跡します。 */
export class TimeRecordLoadTracker {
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
