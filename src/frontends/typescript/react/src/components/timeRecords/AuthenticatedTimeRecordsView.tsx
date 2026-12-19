import { useEffect, useState } from 'react'
import { useProjectTabs } from '../../presentation/projects/useProjectTabs'
import type { Project } from 'kizamu-domain-typescript'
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
  /** 同じ利用者のプロジェクトを取得・登録・名前変更する接続先。 */
  projectGateway: ProjectGateway
  /** ログアウトボタンが押されたときに呼びます。 */
  onSignOut: () => void
  /**
   * 記録操作またはプロジェクトの一覧取得・登録で再認証が必要になったとき、そのセッションの記録サービスを親へ渡します。
   * @param expiredSession 再認証が必要になったセッションの記録サービス。現在のセッションとの照合に使います。
   */
  onAuthenticationRequired: (expiredSession: TimeRecordGateway) => void
}

/**
 * ログイン中の利用者に、プロジェクト選択・登録・名前変更、記録操作欄と一覧を提供します。記録操作またはプロジェクトの一覧取得・登録で再認証が必要になると親へ通知します。
 * @param props ログイン中の各サービスと、ログアウト・再認証を親へ通知する操作。
 * @returns 現在のタブやダイアログの状態に応じた記録画面。記録操作またはプロジェクトの一覧取得・登録で再認証が必要なら null。
 */
export default function AuthenticatedTimeRecordsView({ timeRecords, projectGateway, onSignOut, onAuthenticationRequired }: AuthenticatedTimeRecordsViewProps) {
  /** タブの一覧と選択操作、および登録ダイアログが使う状態と操作。 */
  const { tabs, isListUnconfirmed, selectedProject, selectProject, getAdjacentTabIndex, registration } = useProjectTabs(projectGateway)
  /** プロジェクト管理の表示状態。 */
  const [isManagementOpen, setManagementOpen] = useState(false)
  /** 名前変更の対象プロジェクト。 */
  const [renamingProject, setRenamingProject] = useState<Project | null>(null)
  /** 各タブの操作欄と一覧に渡す記録状態と切り替え操作。 */
  const { recordsFor, activeRecordFor, ...recorder } = useTimeRecorder(timeRecords)
  /** 選択中のプロジェクトに属する進行中の記録。 */
  const selectedActiveRecord = selectedProject ? activeRecordFor(selectedProject) : null

  /** 記録操作またはプロジェクトの一覧取得・登録から、再ログインが必要と判明した状態。 */
  const isAuthenticationRequired = recorder.isAuthenticationRequired || registration.isAuthenticationRequired

  useEffect(() => {
    if (isAuthenticationRequired) onAuthenticationRequired(timeRecords)
  }, [onAuthenticationRequired, isAuthenticationRequired, timeRecords])

  if (isAuthenticationRequired) return null

  return (
    <>
      <button type="button" onClick={onSignOut}>ログアウト</button>
      {isListUnconfirmed && <p role="alert">プロジェクト一覧を確認できませんでした。</p>}
      <button type="button" onClick={() => setManagementOpen(true)}>プロジェクト管理</button>
      {isManagementOpen && (
        <section aria-label="プロジェクト管理">
          {tabs.map(project => project && (
            <button
              key={project.id}
              type="button"
              aria-label={`${project.name}の名前を変更`}
              onClick={() => setRenamingProject(project)}
            >
              {project.name} の名前を変更
            </button>
          ))}
        </section>
      )}
      {renamingProject && (
        <div role="dialog" aria-label="プロジェクトの名前を変更">
          <form onSubmit={event => {
            event.preventDefault()
            const name = String(new FormData(event.currentTarget).get('projectName'))
            void projectGateway.renameProject(renamingProject, name)
          }}>
            <label htmlFor="project-rename-name">プロジェクト名</label>
            <input id="project-rename-name" name="projectName" />
            <button type="submit">保存</button>
          </form>
        </div>
      )}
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
            <TimeRecordListView records={recordsFor(selectedProject)} />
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
