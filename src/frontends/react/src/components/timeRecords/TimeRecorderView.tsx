import type { ComponentProps } from 'react'
import type { TimeRecord } from 'kizamu-domain-typescript'
import TimeRecorderPanel from './TimeRecorderPanel'
import TimeRecordListView from './TimeRecordListView'

type TimeRecorderViewProps = ComponentProps<typeof TimeRecorderPanel> & {
  records: readonly TimeRecord[]
}

export function TimeRecorderView({ records, ...panel }: TimeRecorderViewProps) {
  return (
    <div className="time-recorder">
      <TimeRecorderPanel {...panel} />
      <TimeRecordListView records={records} />
    </div>
  )
}
