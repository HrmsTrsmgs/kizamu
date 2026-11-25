import { useCallback, useState } from 'react'
import GoogleSignInButton, { type RenderGoogleButton } from './components/authentication/GoogleSignInButton'
import HealthStatus from './components/health/HealthStatus'
import AuthenticatedTimeRecords from './components/timeRecords/AuthenticatedTimeRecords'
import type { HealthService } from './presentation/health/healthService'
import type { TimeRecordService } from './presentation/timeRecords/timeRecordService'

type AppProps = {
  health: HealthService
  authenticatedTimeRecords?: TimeRecordService
  createTimeRecords: (token: string) => TimeRecordService
  renderGoogleButton: RenderGoogleButton
}

export default function App({ health, authenticatedTimeRecords, createTimeRecords, renderGoogleButton }: AppProps) {
  const [session, setSession] = useState<TimeRecordService | 'signedOut'>()
  const timeRecords = session === 'signedOut' ? undefined : session ?? authenticatedTimeRecords
  const receiveGoogleCredential = useCallback((token: string) => {
    setSession(createTimeRecords(token))
  }, [createTimeRecords])

  return (
    <main>
      <header className="app-header">
        <h1>Kizamu</h1>
        <p className="app-description">作業時間を記録します。</p>
      </header>
      {!timeRecords && (
        <GoogleSignInButton renderGoogleButton={renderGoogleButton} onCredential={receiveGoogleCredential} />
      )}
      <AuthenticatedTimeRecords timeRecords={timeRecords} onSignOut={() => setSession('signedOut')} />
      <footer className="app-footer">
        <HealthStatus health={health} />
      </footer>
    </main>
  )
}
