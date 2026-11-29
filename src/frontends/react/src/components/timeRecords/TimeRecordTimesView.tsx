import type { TimeRecord } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'
import { useTimeRecordTimes } from '../../presentation/timeRecords/useTimeRecordTimes'
import { formatHtmlDateTime } from './htmlDateTime'

type TimeRecordTimesViewProps = {
  record: TimeRecord
  labelled?: boolean
}

export default function TimeRecordTimesView({
  record,
  labelled = false,
}: TimeRecordTimesViewProps) {
  const times = useTimeRecordTimes(record)

  // Only the recorder panel gives each time element a separate accessible name.
  function renderTime(instant: Temporal.Instant, text: string | null, accessibleName: string) {
    return (
      <time aria-label={labelled ? accessibleName : undefined} dateTime={formatHtmlDateTime(instant)}>
        {text}
      </time>
    )
  }

  return (
    <div className="time-record-times">
      <div className="record-time">
        <span>開始</span>
        {renderTime(record.startedAt, times.startedAtText, '開始時刻')}
      </div>
      <div className="record-time">
        <span>終了</span>
        {record.endedAt
          ? renderTime(record.endedAt, times.endedAtText, '終了時刻')
          : <span className="recording-label">記録中</span>}
      </div>
      <div className="record-time">
        <span>作業時間</span>
        <span className="time-record-duration-value">
          {times.durationText}
        </span>
      </div>
    </div>
  )
}
