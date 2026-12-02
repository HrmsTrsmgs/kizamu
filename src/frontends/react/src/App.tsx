import GoogleSignInButton, { type RenderGoogleButton } from './components/authentication/GoogleSignInButton'
import HealthStatusView from './components/health/HealthStatusView'
import AuthenticatedTimeRecordsView from './components/timeRecords/AuthenticatedTimeRecordsView'
import { useRecordingSession } from './presentation/authentication/useRecordingSession'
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

/** ログイン状態に応じて認証欄と記録画面を切り替え、フッターには接続状態を表示します。 */
export default function App({ health, createTimeRecords, createProjects, renderGoogleButton }: AppProps) {
  /** 現在のセッションと、ログイン・ログアウト・再認証の通知先。 */
  const { session, isAuthenticationRequired, signIn, signOut, requireAuthentication } = useRecordingSession(createTimeRecords, createProjects)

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
            onSignOut={signOut}
            onAuthenticationRequired={requireAuthentication}
          />
        : <GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={signIn} />}
      {isAuthenticationRequired && <p role="alert">認証を確認できませんでした。もう一度Googleでログインしてください。</p>}
      <footer className="app-footer">
        <HealthStatusView health={health} />
      </footer>
    </main>
  )
}
