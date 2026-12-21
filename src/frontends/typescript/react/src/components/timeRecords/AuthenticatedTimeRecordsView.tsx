import { useEffect } from 'react'
import { useProjectTabs } from '../../presentation/projects/useProjectTabs'
import type { ProjectGateway } from '../../presentation/projects/projectGateway'
import type { TimeRecordGateway } from '../../presentation/timeRecords/timeRecordGateway'
import ProjectRegistrationDialog from '../projects/ProjectRegistrationDialog'
import ProjectTabs from '../projects/ProjectTabs'
import { projectTabId, projectTabPanelId } from '../projects/projectTabPanelId'
import { useTimeRecorder } from '../../presentation/timeRecords/useTimeRecorder'
import { TimeRecorderView } from './TimeRecorderView'
import TimeRecorderPanel from './TimeRecorderPanel'
import TimeRecordListView from './TimeRecordListView'

/** 認証済み画面のデータ取得先と、認証状態が変わったときの通知先。 */
type AuthenticatedTimeRecordsViewProps = {
  /** ログイン中の利用者の作業記録を読み書きする接続先。 */
  timeRecords: TimeRecordGateway
  /** 同じ利用者のプロジェクトを取得・登録する接続先。 */
  projectGateway: ProjectGateway
  /** ログアウトボタンが押されたときに呼びます。 */
  onSignOut: () => void
  /** 操作に再認証が必要になったとき、そのセッションの記録サービスを親へ渡します。 */
  onAuthenticationRequired: (/** 再認証が必要になった記録サービス。現在のセッションとの照合に使う。 */ expiredSession: TimeRecordGateway) => void
}

/** ログイン後のタブと登録ダイアログを管理し、選択状態に応じた記録操作欄と一覧を表示します。 */
export default function AuthenticatedTimeRecordsView({ timeRecords, projectGateway, onSignOut, onAuthenticationRequired }: AuthenticatedTimeRecordsViewProps) {
  /** タブの一覧と選択操作、および登録ダイアログが使う状態と操作。 */
  const { tabs, isListUnconfirmed, selectedProject, selectProject, getAdjacentTabIndex, registration } = useProjectTabs(projectGateway)
  /** 各タブの操作欄と一覧に渡す記録状態と切り替え操作。 */
  const { recordsFor, activeRecordFor, apportionedDurationFor, apportionedPeriodsFor, ...recorder } = useTimeRecorder(timeRecords)
  /** 選択中のプロジェクトに属する進行中の記録。 */
  const selectedActiveRecord = selectedProject ? activeRecordFor(selectedProject) : null

  /** 記録またはプロジェクトの通信から、再ログインが必要と判明した状態。 */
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
        tabs={tabs}
        selectedProject={selectedProject}
        getAdjacentTabIndex={getAdjacentTabIndex}
        onAddProject={registration.open}
        onSelectProject={selectProject}
        hasActiveRecord={project => activeRecordFor(project) !== null}
      />
      <div id={projectTabPanelId} role="tabpanel" aria-labelledby={projectTabId}>
        {selectedProject
          ? <>
            <p>プロジェクトへの記録の関連付けは未実装です。</p>
            <TimeRecorderPanel
              heading={selectedProject.name}
              activeRecord={selectedActiveRecord}
              canOperate={false}
              isStateUnconfirmed={recorder.isStateUnconfirmed}
              toggleRecording={recorder.toggleRecording}
            />
            <TimeRecordListView records={recordsFor(selectedProject)} apportionedDurationFor={apportionedDurationFor} apportionedPeriodsFor={apportionedPeriodsFor} />
          </>
          : <TimeRecorderView {...recorder} />}
      </div>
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
