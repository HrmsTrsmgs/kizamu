import { useId, useLayoutEffect, useRef } from 'react'
import type { TimeRecord } from 'kizamu-domain-typescript'
import TimeRecordTimesView from './TimeRecordTimesView'

/** 削除の確認に表示する作業記録。 */
type TimeRecordDeletionDialogProps = {
  /** 確認の対象となる作業記録。開始・終了時刻を表示します。 */
  record: TimeRecord
}

/**
 * 削除対象の記録の開始・終了時刻を示す確認ダイアログを、ブラウザーの標準モーダルとして開きます。
 * @param props 確認の対象となる作業記録。
 * @returns 開始・終了時刻を表示し、マウント時にモーダルとして開く確認ダイアログ。
 */
export default function TimeRecordDeletionDialog({ record }: TimeRecordDeletionDialogProps) {
  /** 確認ダイアログとして開閉する要素。 */
  const dialogElement = useRef<HTMLDialogElement>(null)
  useLayoutEffect(() => {
    dialogElement.current?.showModal()
  }, [])

  /** ダイアログの名前として参照する見出しの ID。 */
  const titleId = useId()

  return (
    <dialog ref={dialogElement} className="project-dialog" aria-labelledby={titleId} onCancel={event => event.preventDefault()}>
      <h2 id={titleId}>記録を削除</h2>
      <TimeRecordTimesView record={record} />
    </dialog>
  )
}
