import type { Temporal } from 'temporal-polyfill'
import { useId } from 'react'
import type { TimeRecord, TimeRecordApportionmentResult } from 'kizamu-domain-typescript'
import TimeRecordTimesView from './TimeRecordTimesView'

/** 記録件数と、各記録の状態・時刻を渡された順に一覧表示します。 */
export default function TimeRecordListView({ records, apportionedDurationFor, apportionedPeriodsFor }: {
  /** 表示順に並んだ作業記録。 */
  records: readonly TimeRecord[]
  /** 各記録の実質時間を取得します。 */
  apportionedDurationFor?: (record: TimeRecord) => Temporal.Duration | null
  /** 各記録の按分時間帯を時系列で取得します。記録中の記録には null を返します。 */
  apportionedPeriodsFor?: (record: TimeRecord) => TimeRecordApportionmentResult['periods'] | null
}) {
  /** 一覧のセクションが名前として参照する見出しの ID。 */
  const titleId = useId()

  return (
    <section className="records-panel" aria-labelledby={titleId}>
      <header className="panel-header records-header">
        <h2 id={titleId}>作業記録</h2>
        <span className="record-count">{records.length}件</span>
      </header>

      <ul className="records-list" aria-label="作業記録一覧">
        {records.map(/** @param record 処理の対象となる一件の時間記録。 */ record => (
          <li key={record.id}>
            <span className={`record-status ${record.isRecording ? 'is-active' : ''}`} aria-hidden="true" />
            <TimeRecordTimesView record={record} apportionedDuration={apportionedDurationFor?.(record)} apportionedPeriods={apportionedPeriodsFor?.(record)} />
          </li>
        ))}
      </ul>
    </section>
  )
}
