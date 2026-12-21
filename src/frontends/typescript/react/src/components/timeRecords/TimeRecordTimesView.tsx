import type { TimeRecord, TimeRecordApportionmentResult } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'
import { formatApportionedPercentage, formatDurationHoursAndMinutes } from '../../presentation/timeRecords/formatTimeRecordTimes'
import { useTimeRecordTimes } from '../../presentation/timeRecords/useTimeRecordTimes'
import { formatHtmlDateTime } from './htmlDateTime'

/** 開始・終了・所要時間の表示対象と、時刻要素の読み上げ方。 */
type TimeRecordTimesViewProps = {
  /** 表示する作業記録。終了時刻がない間は記録中と表示します。 */
  record: TimeRecord
  /** 重複を按分した実質時間。未確定の場合は表示しません。 */
  apportionedDuration?: Temporal.Duration | null | undefined
  /** この記録の按分時間帯。未確定の場合は表示しません。 */
  apportionedPeriods?: TimeRecordApportionmentResult['periods'] | null | undefined
  /** 操作欄で開始・終了の時刻要素に個別のアクセシブル名を付ける指定。 */
  labelled?: boolean
}

/** 開始・終了時刻と所要時間を表示し、進行中は終了時刻の位置に記録中と表示します。 */
export default function TimeRecordTimesView({
  record,
  apportionedDuration,
  apportionedPeriods,
  labelled = false,
}: TimeRecordTimesViewProps) {
  /** この記録について画面に表示する日時と作業時間の文字列。 */
  const times = useTimeRecordTimes(record)

  /**
   * 機械可読な日時と表示文字列を同じ時刻要素に設定し、操作欄だけに個別の名前を付けます。
   * @param instant 画面に表示する時間記録の絶対時刻。
   * @param text 時刻の表示文字列。表示値がない場合は null。
   * @param accessibleName 時刻の用途を示すアクセシブルな名前。
   */
  function renderTime(instant: Temporal.Instant, text: string | null, accessibleName: string) {
    return (
      <time aria-label={labelled ? accessibleName : undefined} dateTime={formatHtmlDateTime(instant)}>
        {text}
      </time>
    )
  }

  /** 表示用に時間と分に揃えた按分時間。 */
  const displayDuration = apportionedDuration?.round({ largestUnit: 'hours', smallestUnit: 'nanoseconds' })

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
        <span>{displayDuration ? '実時間' : '作業時間'}</span>
        <span className="time-record-duration-value">
          {times.durationText}
        </span>
      </div>
      {displayDuration && (
        <div className="record-time">
          <span>実質時間</span>
          <span>{formatDurationHoursAndMinutes(displayDuration)}</span>
        </div>
      )}
      {apportionedPeriods?.map(
        /** @param period 表示順の按分時間帯。 */
        period => <span key={period.startedAt.toString()}>{formatApportionedPercentage(period.concurrentCount)}</span>
      )}
    </div>
  )
}
