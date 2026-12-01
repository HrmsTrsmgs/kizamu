import type { Project } from 'kizamu-domain-typescript'

/** 登録ダイアログの開閉・入力内容・失敗の種別をまとめた表示状態。 */
export type ProjectRegistrationViewState = Readonly<{
  /** 入力欄に表示している登録前の名前。 */
  projectName: string
  /** ダイアログを表示しているかどうか。 */
  isOpen: boolean
  /** 登録に失敗し、入力内容を保持してエラーを表示する状態。 */
  isRegistrationFailed: boolean
  /** 操作を続けるためにログインし直す必要がある状態。 */
  isAuthenticationRequired: boolean
}>

/** 入力・開閉と登録要求の結果を区別するイベント。 */
export type ProjectRegistrationViewAction =
  | {
    /** 登録ダイアログの表示を要求する識別子。 */
    type: 'dialogOpened'
  }
  | {
    /** ダイアログを閉じて下書きを破棄する操作の識別子。 */
    type: 'dialogCancelled'
  }
  | {
    /** 名前の入力変更を示す識別子。 */
    type: 'projectNameChanged',
    /** 変更後の入力欄に表示する文字列。 */
    name: string
  }
  | {
    /** サーバーで登録が確定したことを示す識別子。 */
    type: 'projectRegistered',
    /** サーバーが登録結果として返したプロジェクト。 */
    project: Project
  }
  | {
    /** 認証以外の登録失敗を示す識別子。 */
    type: 'projectRegistrationFailed'
  }
  | {
    /** 認証が必要になったことを示す識別子。 */
    type: 'projectAuthenticationRequired'
  }

/** 登録ダイアログを閉じ、下書きとエラーを解除した状態。 */
export const initialProjectRegistrationViewState: ProjectRegistrationViewState = {
  projectName: '',
  isOpen: false,
  isRegistrationFailed: false,
  isAuthenticationRequired: false,
}

/**
 * プロジェクト追加ダイアログの下書きと開閉を管理します。
 * @param state 操作を反映する前の画面状態。
 * @param action 画面で起きた操作または通信結果を表すイベント。
 */
export function projectRegistrationReducer(
  state: ProjectRegistrationViewState,
  action: ProjectRegistrationViewAction,
): ProjectRegistrationViewState {
  switch (action.type) {
    case 'dialogOpened':
      return { ...state, isOpen: true }
    case 'projectNameChanged':
      return { ...state, projectName: action.name }
    case 'projectRegistrationFailed':
      return { ...state, isRegistrationFailed: true, isAuthenticationRequired: false }
    case 'projectAuthenticationRequired':
      return { ...state, isRegistrationFailed: false, isAuthenticationRequired: true }
    case 'dialogCancelled':
    case 'projectRegistered':
      return initialProjectRegistrationViewState
  }
}
