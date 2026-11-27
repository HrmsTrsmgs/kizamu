import { useCallback, useState } from 'react'
import GoogleSignInButton, { type RenderGoogleButton } from './components/authentication/GoogleSignInButton'
import HealthStatusView from './components/health/HealthStatusView'
import AuthenticatedTimeRecordsView from './components/timeRecords/AuthenticatedTimeRecordsView'
import type { HealthGateway } from './presentation/health/healthGateway'
import type { TimeRecordGateway } from './presentation/timeRecords/timeRecordGateway'

type AppProps = {
  health: HealthGateway
  authenticatedTimeRecords?: TimeRecordGateway
  createTimeRecords: (token: string) => TimeRecordGateway
  renderGoogleButton: RenderGoogleButton
}

export default function App({ health, authenticatedTimeRecords, createTimeRecords, renderGoogleButton }: AppProps) {
  const [session, setSession] = useState<TimeRecordGateway | 'signedOut'>()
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
      <AuthenticatedTimeRecordsView timeRecords={timeRecords} onSignOut={() => setSession('signedOut')} />
      <footer className="app-footer">
        <HealthStatusView health={health} />
      </footer>
    </main>
  )
}
