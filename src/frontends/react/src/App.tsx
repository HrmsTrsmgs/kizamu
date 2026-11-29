import { useCallback, useState } from 'react'
import GoogleSignInButton, { type RenderGoogleButton } from './components/authentication/GoogleSignInButton'
import HealthStatusView from './components/health/HealthStatusView'
import AuthenticatedTimeRecordsView from './components/timeRecords/AuthenticatedTimeRecordsView'
import type { HealthGateway } from './presentation/health/healthGateway'
import type { TimeRecordGateway } from './presentation/timeRecords/timeRecordGateway'

type AppProps = {
  health: HealthGateway
  createTimeRecords: (token: string) => TimeRecordGateway
  renderGoogleButton: RenderGoogleButton
}

export default function App({ health, createTimeRecords, renderGoogleButton }: AppProps) {
  const [timeRecords, setTimeRecords] = useState<TimeRecordGateway>()
  const [authenticationRequiredFor, setAuthenticationRequiredFor] = useState<TimeRecordGateway>()
  const receiveGoogleCredential = useCallback((token: string) => {
    setTimeRecords(createTimeRecords(token))
    setAuthenticationRequiredFor(undefined)
  }, [createTimeRecords])
  const requireAuthentication = useCallback((expiredSession: TimeRecordGateway) => {
    setAuthenticationRequiredFor(expiredSession)
    setTimeRecords(currentSession => {
      if (currentSession !== expiredSession) return currentSession
      return undefined
    })
  }, [])

  return (
    <main>
      <header className="app-header">
        <h1>Kizamu</h1>
        <p className="app-description">作業時間を記録します。</p>
      </header>
      {timeRecords
        ? <AuthenticatedTimeRecordsView
            timeRecords={timeRecords}
            onSignOut={() => setTimeRecords(undefined)}
            onAuthenticationRequired={requireAuthentication}
          />
        : <GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={receiveGoogleCredential} />}
      {!timeRecords && authenticationRequiredFor && <p role="alert">認証を確認できませんでした。もう一度Googleでログインしてください。</p>}
      <footer className="app-footer">
        <HealthStatusView health={health} />
      </footer>
    </main>
  )
}
