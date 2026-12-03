import { useCallback, useReducer } from 'react'
import type { ProjectGateway } from '../projects/projectGateway'
import type { TimeRecordGateway } from '../timeRecords/timeRecordGateway'
import { initialRecordingSessionState, isAuthenticationRequired, recordingSessionReducer } from './recordingSessionReducer'

/**
 * ログインの通知からセッションを生成し、ログアウトと再認証の通知をReducerへ接続します。
 * @param createTimeRecords ログインに対応する記録サービスの生成元。
 * @param createProjects ログインに対応するプロジェクトサービスの生成元。
 */
export function useRecordingSession(
  createTimeRecords: (/** 現在のログインで取得したIDトークン。 */ token: string) => TimeRecordGateway,
  createProjects: (/** 現在のログインで取得したIDトークン。 */ token: string) => ProjectGateway,
) {
  /** セッション状態とログイン操作の通知先。 */
  const [state, dispatch] = useReducer(recordingSessionReducer, initialRecordingSessionState)

  /** 受け取ったトークンに対応する接続先を作り、ログインを通知します。 */
  const signIn = useCallback((
    /** ログイン通知で受け取ったIDトークン。 */
    token: string
  ) => {
    dispatch({ type: 'signedIn', session: { timeRecords: createTimeRecords(token), projectGateway: createProjects(token) } })
  }, [createTimeRecords, createProjects])

  /** 再ログインが必要になった記録サービスを通知します。 */
  const requireAuthentication = useCallback((
    /** 認証失効を通知した記録サービス。現在または以前のセッションのもの。 */
    expiredSession: TimeRecordGateway
  ) => {
    dispatch({ type: 'authenticationRequired', expiredSession })
  }, [])

  return {
    /** ログイン中の利用者の接続先。 */
    session: state.session,
    /** 再ログインの案内を表示するかどうか。 */
    isAuthenticationRequired: isAuthenticationRequired(state),
    signIn,
    /** ログイン中の接続先を手放す操作。 */
    signOut: () => dispatch({ type: 'signedOut' }),
    requireAuthentication,
  }
}
