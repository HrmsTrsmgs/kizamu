import type { TimeRecordViewData } from './timeRecordViewData'

/** 取得中の一覧ごとに、応答の有効性と引き継ぐ記録操作の結果を管理します。 */
export class TimeRecordLoadTracker {
  private readonly updatesByLoad = new Set<TimeRecordViewData[]>()

  start(): { updatedRecords: readonly TimeRecordViewData[], isCurrent: () => boolean, finish: () => void } {
    const updatedRecords: TimeRecordViewData[] = []
    this.updatesByLoad.add(updatedRecords)
    return {
      updatedRecords,
      isCurrent: () => this.updatesByLoad.has(updatedRecords),
      finish: () => { this.updatesByLoad.delete(updatedRecords) },
    }
  }

  recordUpdate(record: TimeRecordViewData) {
    for (const updatedRecords of this.updatesByLoad) updatedRecords.push(record)
  }

  /** 失敗後の状態を再取得する前に、それ以前の一覧応答を反映対象から外します。 */
  invalidate() {
    this.updatesByLoad.clear()
  }
}
