import { useProjectTabs } from '../../presentation/projects/useProjectTabs'
import type { TimeRecordGateway } from '../../presentation/timeRecords/timeRecordGateway'
import ProjectRegistrationDialog from '../projects/ProjectRegistrationDialog'
import ProjectTabs from '../projects/ProjectTabs'
import { useTimeRecorder } from '../../presentation/timeRecords/useTimeRecorder'
import { TimeRecorderView } from './TimeRecorderView'

type AuthenticatedTimeRecordsViewProps = {
  timeRecords: TimeRecordGateway | undefined
  onSignOut: () => void
}

export default function AuthenticatedTimeRecordsView({ timeRecords, onSignOut }: AuthenticatedTimeRecordsViewProps) {
  const { projects, registration, reset: resetProjectTabs } = useProjectTabs()
  const { selectProject, ...recorder } = useTimeRecorder(timeRecords)

  // Preserve the project tabs while the recording service is temporarily unavailable.
  if (!timeRecords) return null

  function signOut() {
    onSignOut()
    resetProjectTabs()
    selectProject(undefined)
  }

  return (
    <>
      <button type="button" onClick={signOut}>ログアウト</button>
      <ProjectTabs
        projects={projects}
        selectedProject={recorder.state.selectedProject}
        onAddProject={registration.open}
        onSelectProject={selectProject}
      />
      <TimeRecorderView
        projectName={recorder.state.selectedProject?.name}
        displayedRecord={recorder.state.displayedRecord?.record}
        records={recorder.state.records.map(({ record }) => record)}
        controls={recorder.controls}
        isRecording={recorder.isRecording}
        toggleRecording={recorder.toggleRecording}
        reloadTimeRecords={recorder.reloadTimeRecords}
      />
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
