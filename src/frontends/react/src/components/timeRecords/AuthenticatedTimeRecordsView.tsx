import { useEffect } from 'react'
import { useProjectTabs } from '../../presentation/projects/useProjectTabs'
import type { ProjectGateway } from '../../presentation/projects/projectGateway'
import type { TimeRecordGateway } from '../../presentation/timeRecords/timeRecordGateway'
import ProjectRegistrationDialog from '../projects/ProjectRegistrationDialog'
import ProjectTabs from '../projects/ProjectTabs'
import { useTimeRecorder } from '../../presentation/timeRecords/useTimeRecorder'
import { TimeRecorderView } from './TimeRecorderView'

type AuthenticatedTimeRecordsViewProps = {
  timeRecords: TimeRecordGateway
  projectGateway: ProjectGateway
  onSignOut: () => void
  onAuthenticationRequired: (expiredSession: TimeRecordGateway) => void
}

export default function AuthenticatedTimeRecordsView({ timeRecords, projectGateway, onSignOut, onAuthenticationRequired }: AuthenticatedTimeRecordsViewProps) {
  const { projects, isListUnconfirmed, selectedProject, selectProject, registration } = useProjectTabs(projectGateway)
  const recorder = useTimeRecorder(timeRecords)

  const isAuthenticationRequired = recorder.isAuthenticationRequired || registration.isAuthenticationRequired

  useEffect(() => {
    if (isAuthenticationRequired) onAuthenticationRequired(timeRecords)
  }, [onAuthenticationRequired, isAuthenticationRequired, timeRecords])

  if (isAuthenticationRequired) return null

  return (
    <>
      <button type="button" onClick={onSignOut}>ログアウト</button>
      {isListUnconfirmed && <p role="alert">プロジェクト一覧を確認できませんでした。</p>}
      <ProjectTabs
        projects={projects}
        selectedProject={selectedProject}
        onAddProject={registration.open}
        onSelectProject={selectProject}
      />
      {selectedProject
        ? <p>プロジェクトへの記録の関連付けは未実装です。</p>
        : <TimeRecorderView {...recorder} />}
      {registration.isOpen && (
        <ProjectRegistrationDialog
          projectName={registration.projectName}
          isRegistrationFailed={registration.isRegistrationFailed}
          onProjectNameChange={registration.changeName}
          onRegister={registration.register}
          onCancel={registration.cancel}
        />
      )}
    </>
  )
}
