import { useCallback, useReducer } from 'react'
import type { ProjectGateway } from '../projects/projectGateway'
import type { TimeRecordGateway } from '../timeRecords/timeRecordGateway'
import { initialRecordingSessionState, isAuthenticationRequired, recordingSessionReducer } from './recordingSessionReducer'

/**
 * ログイン中の利用者のセッションと再認証の状態、および認証状態を変更する操作を提供します。
 * @param createTimeRecords ログインに対応する記録サービスの生成元。
 * @param createProjects ログインに対応するプロジェクトサービスの生成元。
 * @returns 現在のセッション、再認証の案内状態、およびログイン・ログアウト・再認証の通知操作。
 */
export function useRecordingSession(
  createTimeRecords: (/** 現在のログインで取得したIDトークン。 */ token: string) => TimeRecordGateway,
  createProjects: (/** 現在のログインで取得したIDトークン。 */ token: string) => ProjectGateway,
) {
  /** セッション状態とログイン操作の通知先。 */
  const [state, dispatch] = useReducer(recordingSessionReducer, initialRecordingSessionState)

  /**
   * 受け取った資格情報で新しいログインを開始します。画面への反映完了は待ちません。
   * @param token 今回のログインで取得した ID トークン。
   */
  const signIn = useCallback((
    token: string
  ) => {
    dispatch({ type: 'signedIn', session: { timeRecords: createTimeRecords(token), projectGateway: createProjects(token) } })
  }, [createTimeRecords, createProjects])

  /**
   * 指定したセッションの再認証を要求します。現在のセッションが対象ならログインを終了しますが、以前のセッションの通知では現在のログインを終了しません。
   * @param expiredSession 認証失効を通知した現在または以前のセッションの記録サービス。現在のログインとの照合に使います。
   */
  const requireAuthentication = useCallback((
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
    /** 現在のログインを終了する操作。 */
    signOut: () => dispatch({ type: 'signedOut' }),
    requireAuthentication,
  }
}
