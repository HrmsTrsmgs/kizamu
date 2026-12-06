import { useId } from 'react'
import type { Project } from 'kizamu-domain-typescript'

/** タブに表示する一覧、選択状態、親へ伝える操作。 */
type ProjectTabsProps = {
  /** 未指定タブの後に、渡された順番で表示するプロジェクト。 */
  projects: readonly Project[]
  /** 選択しているプロジェクトの参照。null は未指定タブを表します。 */
  selectedProject: Project | null
  /** 追加ボタンが押されたときに呼びます。 */
  onAddProject: () => void
  /** タブが押されたときに対象を渡します。未指定タブの場合は null です。 */
  onSelectProject: (/** タブに対応するプロジェクト。「未指定」の場合は null。 */ project: Project | null) => void
  /** プロジェクトに進行中の記録があるかを返します。 */
  hasActiveRecord: (/** 記録状態を表示するプロジェクト。 */ project: Project) => boolean
}

/** 未指定と各プロジェクトのタブを並べ、選択と追加を親に通知します。 */
export default function ProjectTabs({ projects, selectedProject, onAddProject, onSelectProject, hasActiveRecord }: ProjectTabsProps) {
  /** ツールバーの名前として参照する見出しの ID。 */
  const titleId = useId()

  return (
    <section className="project-toolbar" aria-labelledby={titleId}>
      <div className="project-toolbar-heading">
        <h2 id={titleId}>プロジェクト</h2>
        <button className="project-add-button" type="button" onClick={onAddProject}>追加</button>
      </div>
      <div className="project-tabs" role="tablist" aria-label="プロジェクト">
        {[null, ...projects].map((
          /** タブに対応するプロジェクト。「未指定」の場合は null。 */
          project,
          /** 「未指定」を先頭とするタブの位置。 */
          index
        ) => (
          <button
            className={project ? 'project-tab' : 'project-default project-tab'}
            role="tab"
            aria-selected={selectedProject === project}
            type="button"
            key={index}
            onClick={() => onSelectProject(project)}
          >{project ? <>{project.name}{hasActiveRecord(project) && <span>記録中</span>}</> : '未指定'}</button>
        ))}
      </div>
    </section>
  )
}
