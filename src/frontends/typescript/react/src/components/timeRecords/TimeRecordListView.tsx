import { useId, useState } from 'react'
import type { TimeRecord } from 'kizamu-domain-typescript'
import TimeRecordDeletionDialog from './TimeRecordDeletionDialog'
import TimeRecordTimesView from './TimeRecordTimesView'

/**
 * 記録件数と、各記録の状態・時刻を渡された順に一覧表示します。各行の削除ボタンは、その記録の時刻を示す確認ダイアログを開きます。
 * @param props 表示順に並べた作業記録を含む表示設定。
 * @returns 記録件数と開始・終了・作業時間を表示する一覧。
 */
export default function TimeRecordListView({ records }: {
  /** 表示順に並んだ作業記録。 */
  records: readonly TimeRecord[]
}) {
  /** 一覧のセクションが名前として参照する見出しの ID。 */
  const titleId = useId()
  /** 削除の確認を開いている記録。確認を開いていなければ null。 */
  const [deletingRecord, setDeletingRecord] = useState<TimeRecord | null>(null)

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
            <TimeRecordTimesView record={record} />
            <button className="record-delete-button" type="button" onClick={() => setDeletingRecord(record)}>削除</button>
          </li>
        ))}
      </ul>
      {deletingRecord && <TimeRecordDeletionDialog record={deletingRecord} />}
    </section>
  )
}
