import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import App from './App'
import 'kizamu-web-ui/app.css'
import { healthApiClient } from './infrastructure/health/healthApiClient'
import { createProjectApiClient } from './infrastructure/projects/projectApiClient'
import { createTimeRecordApiClient } from './infrastructure/timeRecords/timeRecordApiClient'
import { renderGoogleButton } from './infrastructure/authentication/googleSignInButtonRenderer'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App health={healthApiClient} createTimeRecords={createTimeRecordApiClient} createProjects={createProjectApiClient} renderGoogleButton={renderGoogleButton} />
  </StrictMode>,
)
