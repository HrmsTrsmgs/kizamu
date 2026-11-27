import type { TimeRecordViewData } from './timeRecordViewData'

export type TimeRecordsLoadedViewAction = {
  type: 'recordsLoaded'
  records: readonly TimeRecordViewData[]
  updatedRecords?: readonly TimeRecordViewData[]
}

export type TimeRecordChangedViewAction =
  | { type: 'recordStarted', record: TimeRecordViewData }
  | { type: 'recordEnded', record: TimeRecordViewData }

export type TimeRecordListViewAction = TimeRecordsLoadedViewAction | TimeRecordChangedViewAction

/** 一覧の順序を保ちながら、取得や開始・終了で確定した記録を反映します。 */
export function timeRecordListReducer(
  records: readonly TimeRecordViewData[],
  action: TimeRecordListViewAction,
): readonly TimeRecordViewData[] {
  switch (action.type) {
    case 'recordsLoaded':
      return mergeLoadedRecords(action.records, action.updatedRecords ?? [])
    case 'recordStarted':
      return [...records, action.record]
    case 'recordEnded':
      return records.map(record => record.record.id === action.record.record.id ? action.record : record)
  }
}

function mergeLoadedRecords(
  loadedRecords: readonly TimeRecordViewData[],
  updates: readonly TimeRecordViewData[],
): TimeRecordViewData[] {
  const latestUpdates = new Map<string, TimeRecordViewData>()
  for (const update of updates) {
    // Records absent from the snapshot follow the order of their first update.
    latestUpdates.set(update.record.id, update)
  }

  const records = loadedRecords.map(loaded => latestUpdates.get(loaded.record.id) ?? loaded)
  for (const { record } of loadedRecords) latestUpdates.delete(record.id)
  return [...records, ...latestUpdates.values()]
}
