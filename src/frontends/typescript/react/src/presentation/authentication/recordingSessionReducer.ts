import type { ProjectGateway } from '../projects/projectGateway'
import type { TimeRecordGateway } from '../timeRecords/timeRecordGateway'

/** 同じログインで作られ、ログアウト時に一緒に破棄される二つのサービス。 */
export type RecordingSession = {
  /** このログインで作業記録を読み書きする接続先。再認証通知の発生元の識別にも使います。 */
  timeRecords: TimeRecordGateway
  /** このログインでプロジェクトを取得・登録する接続先。 */
  projectGateway: ProjectGateway
}

/** ログインのセッションと再認証を要求した記録サービス。 */
type RecordingSessionState = Readonly<{
  /** 現在のログインで使用するサービス。 */
  session: RecordingSession | undefined
  /** 再認証を要求したサービス。現在のセッションがなければ再ログインを案内します。 */
  authenticationRequiredFor: TimeRecordGateway | undefined
}>

/** セッションの開始・終了・認証切れを区別するイベント。 */
type RecordingSessionAction =
  | {
    /** 認証結果を受け取って接続先を用意したことを示すイベント。 */
    type: 'signedIn'
    /** 新しいログインの接続先。 */
    session: RecordingSession
  }
  | {
    /** ログアウトの通知。 */
    type: 'signedOut'
  }
  | {
    /** 再ログインを要求する通知。 */
    type: 'authenticationRequired'
    /** 再ログインが必要になった記録サービス。 */
    expiredSession: TimeRecordGateway
  }

/** セッションがなく再認証の案内も出さない最初の状態。 */
export const initialRecordingSessionState: RecordingSessionState = {
  session: undefined,
  authenticationRequiredFor: undefined,
}

/**
 * ログインの開始と終了、再認証の通知をセッション状態へ反映します。
 * @param state 通知を受け取る時点の状態。
 * @param action 利用者の操作または再認証の通知。
 */
export function recordingSessionReducer(state: RecordingSessionState, action: RecordingSessionAction): RecordingSessionState {
  switch (action.type) {
    case 'signedIn':
      return { session: action.session, authenticationRequiredFor: undefined }
    case 'signedOut':
      return { ...state, session: undefined }
    case 'authenticationRequired':
      return {
        session: state.session?.timeRecords === action.expiredSession ? undefined : state.session,
        authenticationRequiredFor: action.expiredSession,
      }
  }
}

/**
 * 現在のログインがなく再認証の通知を受け取っている場合、再ログインを案内します。
 * @param state 現在のログインと再認証通知の状態。
 */
export function isAuthenticationRequired(state: RecordingSessionState): boolean {
  return state.session === undefined && state.authenticationRequiredFor !== undefined
}
