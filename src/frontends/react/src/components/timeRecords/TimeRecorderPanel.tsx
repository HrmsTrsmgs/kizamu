import { useId } from 'react'
import type { TimeRecord } from 'kizamu-domain-typescript'
import TimeRecordTimesView from './TimeRecordTimesView'

type TimeRecorderPanelProps = {
  activeRecord: TimeRecord | null
  canOperate: boolean
  isStateUnconfirmed: boolean
  toggleRecording: () => void
}

export default function TimeRecorderPanel({
  activeRecord,
  canOperate,
  isStateUnconfirmed,
  toggleRecording,
}: TimeRecorderPanelProps) {
  const titleId = useId()
  const isRecording = activeRecord !== null

  return (
    <section className="recorder-panel" aria-labelledby={titleId}>
      <header className="panel-header">
        <h2 id={titleId}>プロジェクト未指定</h2>
        <span className={`status-badge ${isRecording ? 'is-active' : ''}`}>
          {isRecording ? '記録中' : '待機中'}
        </span>
      </header>

      <div className="recorder-action">
        <button
          className={isRecording ? 'record-button is-active' : 'record-button'}
          type="button"
          disabled={!canOperate}
          onClick={toggleRecording}
        >
          {isRecording ? '記録を終了' : '記録を開始'}
        </button>
        {isStateUnconfirmed && (
          <p role="alert">通信に失敗し、最新状態を確認できません。ページを再読み込みしてください。</p>
        )}
        {activeRecord && (
          <TimeRecordTimesView record={activeRecord} labelled />
        )}
      </div>
    </section>
  )
}
