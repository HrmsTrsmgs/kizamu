import { useId, useRef, type KeyboardEvent } from 'react'
import type { Project } from 'kizamu-domain-typescript'
import type { ProjectTabDirection } from '../../presentation/projects/projectTabsReducer'
import { projectTabId, projectTabPanelId } from './projectTabPanelId'

/** プロジェクトタブの表示と操作に必要な状態です。 */
type ProjectTabsProps = {
  /** 未指定を含むタブを表示順で受け取ります。 */
  tabs: readonly (Project | null)[]
  /** 現在選択しているプロジェクトです。未指定の場合はnullです。 */
  selectedProject: Project | null
  /** 指定方向の移動先をタブの位置で返します。 */
  getAdjacentTabIndex: (index: number, direction: ProjectTabDirection) => number
  /** 追加ボタンが押されたときに呼び出します。 */
  onAddProject: () => void
  /** クリックや矢印キーで選んだプロジェクトを通知します。 */
  onSelectProject: (project: Project | null) => void
  /** プロジェクトに進行中の記録があるかを返します。 */
  hasActiveRecord: (project: Project) => boolean
}

/** プロジェクトのタブと追加ボタンを表示し、選択やフォーカス移動を扱います。 */
export default function ProjectTabs({ tabs, selectedProject, getAdjacentTabIndex, onAddProject, onSelectProject, hasActiveRecord }: ProjectTabsProps) {
  const titleId = useId()
  /** 表示順のタブの位置をフォーカス可能なボタンへ対応付けます。 */
  const tabReferences = useRef<(HTMLButtonElement | null)[]>([])

  /** 左右の矢印キーを移動方向に対応付け、移動先をフォーカスして選択します。 */
  function selectTabWithArrow(index: number, event: KeyboardEvent<HTMLButtonElement>) {
    /** 押されたキーに対応する、表示順に対する移動方向です。 */
    let direction: ProjectTabDirection
    switch (event.key) {
      case 'ArrowRight':
        direction = 'next'
        break
      case 'ArrowLeft':
        direction = 'previous'
        break
      default:
        return
    }

    const nextIndex = getAdjacentTabIndex(index, direction)
    const nextTab = tabReferences.current[nextIndex]
    if (!nextTab) return

    event.preventDefault()
    nextTab.focus()
    onSelectProject(tabs[nextIndex])
  }

  return (
    <section className="project-toolbar" aria-labelledby={titleId}>
      <div className="project-toolbar-heading">
        <h2 id={titleId}>プロジェクト</h2>
        <button className="project-add-button" type="button" onClick={onAddProject}>追加</button>
      </div>
      <div className="project-tabs" role="tablist" aria-label="プロジェクト">
        {tabs.map((project, index) => {
          const isSelected = selectedProject === project
          return (
            <button
              className={project ? 'project-tab' : 'project-default project-tab'}
              role="tab"
              id={isSelected ? projectTabId : undefined}
              aria-selected={isSelected}
              aria-controls={isSelected ? projectTabPanelId : undefined}
              tabIndex={isSelected ? 0 : -1}
              type="button"
              key={index}
              ref={tab => { tabReferences.current[index] = tab }}
              onClick={() => onSelectProject(project)}
              onKeyDown={event => selectTabWithArrow(index, event)}
            >{project ? <>{project.name}{hasActiveRecord(project) && <span>記録中</span>}</> : '未指定'}</button>
          )
        })}
      </div>
    </section>
  )
}
