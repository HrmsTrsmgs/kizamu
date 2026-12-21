import { useId } from 'react'
import type { TimeRecord } from 'kizamu-domain-typescript'
import TimeRecordTimesView from './TimeRecordTimesView'

/** 記録操作欄に表示する進行状態と操作。 */
type TimeRecorderPanelProps = {
  /** 操作欄が対象とするプロジェクト名。 */
  heading?: string
  /** 進行中の記録。null のときは開始を待つ状態です。 */
  activeRecord: TimeRecord | null
  /** 確定した状態に基づいて開始・終了ボタンを押せるかどうか。 */
  canOperate: boolean
  /** 最新の記録状態を確認できず、再読み込みを案内するかどうか。 */
  isStateUnconfirmed: boolean
  /** 有効な操作ボタンを押したときに記録の開始または終了を要求します。 */
  toggleRecording: () => void
}

/**
 * 進行中の記録の有無に応じて、対象の開始または終了の操作を表示します。
 * @param props 対象の見出し、現在の記録・通信状態と、開始・終了を要求する操作。
 * @returns 記録の状態、操作ボタン、進行中の時刻を表示する操作欄。状態未確認時は再読み込みを案内し、それ以外で操作できないときは待機を案内します。
 */
export default function TimeRecorderPanel({
  heading = 'プロジェクト未指定',
  activeRecord,
  canOperate,
  isStateUnconfirmed,
  toggleRecording,
}: TimeRecorderPanelProps) {
  /** 操作欄が名前として参照する見出しの ID。 */
  const titleId = useId()
  /** 終了ボタンと記録中の表示を選ぶ条件。 */
  const isRecording = activeRecord !== null

  return (
    <section className="recorder-panel" aria-labelledby={titleId}>
      <header className="panel-header">
        <h2 id={titleId}>{heading}</h2>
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
        {isStateUnconfirmed ? (
          <p role="alert">通信に失敗し、最新状態を確認できません。ページを再読み込みしてください。</p>
        ) : !canOperate && (
          <p>記録の状態を確認しています。しばらくお待ちください。</p>
        )}
        {activeRecord && (
          <TimeRecordTimesView record={activeRecord} labelled />
        )}
      </div>
    </section>
  )
}
