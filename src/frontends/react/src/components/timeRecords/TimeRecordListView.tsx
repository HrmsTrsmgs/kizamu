import { useId } from 'react'
import type { TimeRecord } from 'kizamu-domain-typescript'
import TimeRecordTimesView from './TimeRecordTimesView'

export default function TimeRecordListView({ records }: { records: readonly TimeRecord[] }) {
  const titleId = useId()

  return (
    <section className="records-panel" aria-labelledby={titleId}>
      <header className="panel-header records-header">
        <h2 id={titleId}>作業記録</h2>
        <span className="record-count">{records.length}件</span>
      </header>

      <ul className="records-list" aria-label="作業記録一覧">
        {records.map(record => (
          <li key={record.id}>
            <span className={`record-status ${record.isRecording ? 'is-active' : ''}`} aria-hidden="true" />
            <TimeRecordTimesView record={record} />
          </li>
        ))}
      </ul>
    </section>
  )
}
