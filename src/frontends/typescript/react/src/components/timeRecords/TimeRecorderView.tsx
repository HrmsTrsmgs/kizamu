import type { ComponentProps } from 'react'
import type { TimeRecord } from 'kizamu-domain-typescript'
import TimeRecorderPanel from './TimeRecorderPanel'
import TimeRecordListView from './TimeRecordListView'

/** 操作欄の状態と、その下に並べる作業記録。 */
type TimeRecorderViewProps = ComponentProps<typeof TimeRecorderPanel> & {
  /** 一覧表示に渡す作業記録。順序は呼び出し元が決めます。 */
  records: readonly TimeRecord[]
}

/** 開始・終了の操作欄と作業記録一覧を同じ画面に配置します。 */
export function TimeRecorderView({ records, ...panel }: TimeRecorderViewProps) {
  return (
    <div className="time-recorder">
      <TimeRecorderPanel {...panel} />
      <TimeRecordListView records={records} />
    </div>
  )
}
