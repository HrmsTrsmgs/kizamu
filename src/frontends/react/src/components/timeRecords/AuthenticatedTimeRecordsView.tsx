import { useProjectTabs } from '../../presentation/projects/useProjectTabs'
import type { TimeRecordGateway } from '../../presentation/timeRecords/timeRecordGateway'
import ProjectRegistrationDialog from '../projects/ProjectRegistrationDialog'
import ProjectTabs from '../projects/ProjectTabs'
import { useTimeRecorder } from '../../presentation/timeRecords/useTimeRecorder'
import { TimeRecorderView } from './TimeRecorderView'

type AuthenticatedTimeRecordsViewProps = {
  timeRecords: TimeRecordGateway
  onSignOut: () => void
}

export default function AuthenticatedTimeRecordsView({ timeRecords, onSignOut }: AuthenticatedTimeRecordsViewProps) {
  const { projects, selectedProject, selectProject, registration } = useProjectTabs()
  const recorder = useTimeRecorder(timeRecords)

  return (
    <>
      <button type="button" onClick={onSignOut}>ログアウト</button>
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
          onProjectNameChange={registration.changeName}
          onRegister={registration.register}
          onCancel={registration.cancel}
        />
      )}
    </>
  )
}
