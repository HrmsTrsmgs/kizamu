import { useCallback, useState } from 'react'
import GoogleSignInButton, { type RenderGoogleButton } from './components/authentication/GoogleSignInButton'
import HealthStatusView from './components/health/HealthStatusView'
import AuthenticatedTimeRecordsView from './components/timeRecords/AuthenticatedTimeRecordsView'
import type { HealthGateway } from './presentation/health/healthGateway'
import type { ProjectGateway } from './presentation/projects/projectGateway'
import type { TimeRecordGateway } from './presentation/timeRecords/timeRecordGateway'

/** ログイン画面と記録画面を組み立てる際に外部から渡す接続先と描画処理。 */
type AppProps = {
  /** ログイン前からフッターで接続状態を確認するためのサービス。 */
  health: HealthGateway
  /** Google から資格情報を受け取ったとき、そのトークンで記録を操作できるサービスを作ります。 */
  createTimeRecords: (/** 認証結果として Google から受け取る ID トークン。 */ token: string) => TimeRecordGateway
  /** ログインに使ったトークンでプロジェクトを取得・登録するサービスを作ります。 */
  createProjects: (/** 認証結果として Google から受け取る ID トークン。 */ token: string) => ProjectGateway
  /** ログイン欄に Google ボタンを描画し、受け取った資格情報を通知します。 */
  renderGoogleButton: RenderGoogleButton
}

/** 同じログインで作られ、ログアウト時に一緒に破棄される二つのサービス。 */
type RecordingSession = {
  /** このログインで作業記録を読み書きする接続先。再認証通知の発生元の識別にも使います。 */
  timeRecords: TimeRecordGateway,
  /** このログインでプロジェクトを取得・登録する接続先。 */
  projectGateway: ProjectGateway
}

/** ログイン状態に応じて認証欄と記録画面を切り替え、フッターには接続状態を表示します。 */
export default function App({ health, createTimeRecords, createProjects, renderGoogleButton }: AppProps) {
  /** 現在のログインで使用するサービス。ログアウト時には両方を手放します。 */
  const [session, setSession] = useState<RecordingSession>()
  /** 再認証を要求した記録サービス。ログイン画面で案内を出すかの判定に使います。 */
  const [authenticationRequiredFor, setAuthenticationRequiredFor] = useState<TimeRecordGateway>()
  /** 受け取ったトークンで両方の接続先を作り直し、再認証の案内を解除します。 */
  const receiveGoogleCredential = useCallback((
    /** 認証結果として Google から受け取る ID トークン。 */
    token: string
  ) => {
    setSession({ timeRecords: createTimeRecords(token), projectGateway: createProjects(token) })
    setAuthenticationRequiredFor(undefined)
  }, [createTimeRecords, createProjects])
  /** 再認証を求めたサービスが現在のセッションに属するときだけログインを解除します。 */
  const requireAuthentication = useCallback((
    /** 再認証が必要になった記録サービス。現在のセッションとの照合に使う。 */
    expiredSession: TimeRecordGateway
  ) => {
    setAuthenticationRequiredFor(expiredSession)
    setSession(/** @param currentSession 状態更新が適用される時点のログインセッション。 */ currentSession => {
      if (currentSession?.timeRecords !== expiredSession) return currentSession
      return undefined
    })
  }, [])

  return (
    <main>
      <header className="app-header">
        <h1>Kizamu</h1>
        <p className="app-description">作業時間を記録します。</p>
      </header>
      {session
        ? <AuthenticatedTimeRecordsView
            timeRecords={session.timeRecords}
            projectGateway={session.projectGateway}
            onSignOut={() => setSession(undefined)}
            onAuthenticationRequired={requireAuthentication}
          />
        : <GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={receiveGoogleCredential} />}
      {!session && authenticationRequiredFor && <p role="alert">認証を確認できませんでした。もう一度Googleでログインしてください。</p>}
      <footer className="app-footer">
        <HealthStatusView health={health} />
      </footer>
    </main>
  )
}
