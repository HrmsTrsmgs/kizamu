import { useEffect } from 'react'
import { useProjectTabs } from '../../presentation/projects/useProjectTabs'
import type { TimeRecordGateway } from '../../presentation/timeRecords/timeRecordGateway'
import ProjectRegistrationDialog from '../projects/ProjectRegistrationDialog'
import ProjectTabs from '../projects/ProjectTabs'
import { projectTabId, projectTabPanelId } from '../projects/projectTabPanelId'
import { useTimeRecorder } from '../../presentation/timeRecords/useTimeRecorder'
import { TimeRecorderView } from './TimeRecorderView'

type AuthenticatedTimeRecordsViewProps = {
  timeRecords: TimeRecordGateway
  onSignOut: () => void
  onAuthenticationRequired: (expiredSession: TimeRecordGateway) => void
}

export default function AuthenticatedTimeRecordsView({ timeRecords, onSignOut, onAuthenticationRequired }: AuthenticatedTimeRecordsViewProps) {
  const { tabs, selectedProject, selectProject, getAdjacentTabIndex, registration } = useProjectTabs()
  const recorder = useTimeRecorder(timeRecords)

  useEffect(() => {
    if (recorder.isAuthenticationRequired) onAuthenticationRequired(timeRecords)
  }, [onAuthenticationRequired, recorder.isAuthenticationRequired, timeRecords])

  if (recorder.isAuthenticationRequired) return null

  return (
    <>
      <button type="button" onClick={onSignOut}>ログアウト</button>
      <ProjectTabs
        tabs={tabs}
        selectedProject={selectedProject}
        getAdjacentTabIndex={getAdjacentTabIndex}
        onAddProject={registration.open}
        onSelectProject={selectProject}
      />
      <div id={projectTabPanelId} role="tabpanel" aria-labelledby={projectTabId}>
        {selectedProject
          ? <p>プロジェクトへの記録の関連付けは未実装です。</p>
          : <TimeRecorderView {...recorder} />}
      </div>
      {registration.isOpen && (
        <ProjectRegistrationDialog
          projectName={registration.projectName}
          onProjectNameChange={registration.changeName}
          onRegister={registration.register}
          onCancel={registration.cancel}
        />
      )}
    </>
  )
}
