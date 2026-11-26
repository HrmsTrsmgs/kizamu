import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import App from './App'
import 'kizamu-web-ui/app.css'
import { healthService } from './infrastructure/health/healthService'
import { createTimeRecordService } from './infrastructure/timeRecords/timeRecordService'
import { renderGoogleButton } from './infrastructure/authentication/googleSignIn'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App health={healthService} createTimeRecords={createTimeRecordService} renderGoogleButton={renderGoogleButton} />
  </StrictMode>,
)
