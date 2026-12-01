import { useCallback, useState } from 'react'
import GoogleSignInButton, { type RenderGoogleButton } from './components/authentication/GoogleSignInButton'
import HealthStatusView from './components/health/HealthStatusView'
import AuthenticatedTimeRecordsView from './components/timeRecords/AuthenticatedTimeRecordsView'
import type { HealthGateway } from './presentation/health/healthGateway'
import type { ProjectGateway } from './presentation/projects/projectGateway'
import type { TimeRecordGateway } from './presentation/timeRecords/timeRecordGateway'

type AppProps = {
  health: HealthGateway
  createTimeRecords: (token: string) => TimeRecordGateway
  createProjects: (token: string) => ProjectGateway
  renderGoogleButton: RenderGoogleButton
}

type RecordingSession = { timeRecords: TimeRecordGateway, projectGateway: ProjectGateway }

export default function App({ health, createTimeRecords, createProjects, renderGoogleButton }: AppProps) {
  const [session, setSession] = useState<RecordingSession>()
  const [authenticationRequiredFor, setAuthenticationRequiredFor] = useState<TimeRecordGateway>()
  const receiveGoogleCredential = useCallback((token: string) => {
    setSession({ timeRecords: createTimeRecords(token), projectGateway: createProjects(token) })
    setAuthenticationRequiredFor(undefined)
  }, [createTimeRecords, createProjects])
  const requireAuthentication = useCallback((expiredSession: TimeRecordGateway) => {
    setAuthenticationRequiredFor(expiredSession)
    setSession(currentSession => {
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
