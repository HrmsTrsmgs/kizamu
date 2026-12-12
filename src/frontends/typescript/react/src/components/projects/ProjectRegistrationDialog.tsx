import { useId, useLayoutEffect, useRef } from 'react'

/** 登録ダイアログに表示する下書きと、親が処理する操作。 */
type ProjectRegistrationDialogProps = {
  /** 入力欄に表示する現在の下書き。 */
  projectName: string
  /** 登録結果を確認できず、ダイアログに通知を表示する状態。 */
  isRegistrationFailed: boolean
  /**
   * 入力欄が変更されたとき、新しい文字列を親に渡します。
   * @param name 利用者が編集したプロジェクト名の下書き。
   */
  onProjectNameChange: (name: string) => void
  /** 登録ボタンが押されたときに呼ぶ処理。 */
  onRegister: () => void
  /** キャンセルボタンまたはダイアログの cancel イベントを受けたときに呼ぶ処理。 */
  onCancel: () => void
}

/**
 * プロジェクト名の入力欄、登録・キャンセルの操作と登録失敗の通知を表示します。
 * @param props 登録ダイアログの現在の下書き・失敗状態と、親に通知する各操作。
 * @returns プロジェクト名の入力と登録操作を受け付けるダイアログ。
 */
export default function ProjectRegistrationDialog({
  projectName,
  isRegistrationFailed,
  onProjectNameChange,
  onRegister,
  onCancel,
}: ProjectRegistrationDialogProps) {
  /** 登録ダイアログとして開閉する要素。 */
  const dialogElement = useRef<HTMLDialogElement>(null)
  useLayoutEffect(() => {
    const dialog = dialogElement.current
    dialog?.showModal()
    return () => {
      if (dialog?.open) {
        dialog.close()
      }
    }
  }, [])

  function cancelDialog() {
    dialogElement.current?.close()
    onCancel()
  }

  /** 同時表示したダイアログ間で見出しや入力欄の参照を区別する基点。 */
  const dialogId = useId()
  /** ダイアログの名前として参照する見出しの ID。 */
  const titleId = `${dialogId}-title`
  /** ラベルのクリック先となる、このダイアログの入力欄の ID。 */
  const nameInputId = `${dialogId}-name`

  return (
    <dialog ref={dialogElement} className="project-dialog" aria-labelledby={titleId} onCancel={event => {
      event.preventDefault()
      cancelDialog()
    }}>
      <h2 id={titleId}>プロジェクトを追加</h2>
      <label htmlFor={nameInputId}>プロジェクト名</label>
      <input id={nameInputId} value={projectName} onChange={
        /** @param event 変更後のプロジェクト名を含む入力イベント。 */
        event => onProjectNameChange(event.target.value)} />
      {isRegistrationFailed && <p role="alert">プロジェクトの登録結果を確認できませんでした。</p>}
      <div className="project-dialog-actions">
        <button className="project-cancel-button" type="button" onClick={cancelDialog}>キャンセル</button>
        <button className="project-register-button" type="button" onClick={onRegister}>登録</button>
      </div>
    </dialog>
  )
}
