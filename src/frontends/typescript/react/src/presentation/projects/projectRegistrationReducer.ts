import type { Project } from 'kizamu-domain-typescript'

/** 登録ダイアログの開閉・入力内容・失敗の種別をまとめた状態。 */
export type ProjectRegistrationState = Readonly<{
  /** 入力欄に表示している登録前の名前。 */
  projectName: string
  /** ダイアログを表示しているかどうか。 */
  isOpen: boolean
  /** 登録の通常失敗と認証切れを同時には持たないエラー状態。 */
  error: 'none' | 'registrationFailed' | 'authenticationRequired'
  /** ダイアログを閉じるたびに増える識別子。送信時の値と照合して、閉じる前の登録の成功と通常の失敗を区別する。 */
  dialogId: number
}>

/** 登録の成功・通常失敗と、プロジェクト通信に共通する認証切れの通知。 */
export type ProjectRegistrationResult =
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
  // 登録の成功と通常失敗は、送信したダイアログと照合してから反映します。
  | (Exclude<ProjectRegistrationResult, { type: 'projectAuthenticationRequired' }> & {
    /** 登録を送信した時点のダイアログの識別子。 */
    dialogId: number
  })
  // 認証切れは、送信したダイアログを閉じた後も反映します。
  | Extract<ProjectRegistrationResult, { type: 'projectAuthenticationRequired' }>

/** 登録ダイアログを閉じ、下書きとエラーを解除した状態。 */
export const initialProjectRegistrationState: ProjectRegistrationState = {
  projectName: '',
  isOpen: false,
  error: 'none',
  dialogId: 1,
}

/**
 * 操作後のプロジェクト登録ダイアログの状態を返します。
 * @param state 操作を反映する前の画面状態。
 * @param action 画面で起きた操作または通信結果を表すイベント。
 * @returns イベントを適用した登録状態。現在のダイアログでの登録成功や取消では下書きとエラーを解除して閉じます。
 * 閉じる前に送った登録の成功と通常の失敗は無視し、認証切れは常に反映します。
 */
export function projectRegistrationReducer(
  state: ProjectRegistrationState,
  action: ProjectRegistrationViewAction,
): ProjectRegistrationState {
  switch (action.type) {
    case 'dialogOpened':
      return { ...state, isOpen: true }
    case 'projectNameChanged':
      return { ...state, projectName: action.name }
    case 'projectRegistrationFailed':
      return action.dialogId === state.dialogId ? { ...state, error: 'registrationFailed' } : state
    case 'projectAuthenticationRequired':
      return { ...state, error: 'authenticationRequired' }
    case 'dialogCancelled':
      return closeRegistration(state)
    case 'projectRegistered':
      return action.dialogId === state.dialogId ? closeRegistration(state) : state
  }
}

/**
 * 登録ダイアログを閉じ、下書きとエラーを解除して次のダイアログの識別子を割り当てます。
 * @param state 閉じる前の登録ダイアログの状態。
 * @returns 次の識別子を持つ、閉じた登録ダイアログの状態。
 */
function closeRegistration(state: ProjectRegistrationState): ProjectRegistrationState {
  return { ...initialProjectRegistrationState, dialogId: state.dialogId + 1 }
}

/**
 * 登録ダイアログと再ログイン案内の表示に必要な状態を返します。
 * @param state 登録ダイアログの現在の状態。
 * @returns 下書きと開閉状態、通常失敗・認証切れそれぞれの表示条件。
 */
export function getProjectRegistrationView(state: ProjectRegistrationState) {
  return {
    /** 入力欄に表示している登録前の名前。 */
    projectName: state.projectName,
    /** ダイアログを表示しているかどうか。 */
    isOpen: state.isOpen,
    /** 登録に失敗し、入力内容を保持してエラーを表示する状態。 */
    isRegistrationFailed: state.error === 'registrationFailed',
    /** 操作を続けるためにログインし直す必要がある状態。 */
    isAuthenticationRequired: state.error === 'authenticationRequired',
  }
}
