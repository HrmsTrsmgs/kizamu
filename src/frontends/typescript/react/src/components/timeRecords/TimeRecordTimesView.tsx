import type { TimeRecord } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'
import { useTimeRecordTimes } from '../../presentation/timeRecords/useTimeRecordTimes'
import { formatHtmlDateTime } from './htmlDateTime'

/** 開始・終了・所要時間の表示対象と、時刻要素の読み上げ方。 */
type TimeRecordTimesViewProps = {
  /** 表示する作業記録。終了時刻がない間は記録中と表示します。 */
  record: TimeRecord
  /** 操作欄で開始・終了の時刻要素に個別のアクセシブル名を付ける指定。 */
  labelled?: boolean
}

/**
 * 開始・終了時刻と所要時間を表示し、進行中は終了時刻の位置に記録中と表示します。
 * @param props 表示する記録と、時刻要素に個別のアクセシブルな名前を付けるかどうかの指定。
 * @returns 開始時刻、終了状態、作業時間を表示する要素。
 */
export default function TimeRecordTimesView({
  record,
  labelled = false,
}: TimeRecordTimesViewProps) {
  /** この記録について画面に表示する日時と作業時間の文字列。 */
  const times = useTimeRecordTimes(record)

  /**
   * 表示用・機械可読の日時を提供する時刻要素を返します。
   * @param instant 画面に表示する時間記録の絶対時刻。
   * @param text 時刻の表示文字列。表示値がない場合は null。
   * @param accessibleName 時刻の用途を示すアクセシブルな名前。
   * @returns 機械可読な日時と表示文字列を持つ時刻要素。個別のアクセシブル名を表示する指定がある場合は、その名前も持ちます。
   */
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
