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
  /**
   * 指定方向の移動先をタブの位置で返します。
   * @param index 現在フォーカスしているタブの表示順の位置。
   * @param direction タブを移動する方向。
   * @returns 次にフォーカス・選択するタブの表示順の位置。
   */
  getAdjacentTabIndex: (index: number, direction: ProjectTabDirection) => number
  /** 追加ボタンが押されたときに呼び出します。 */
  onAddProject: () => void
  /**
   * クリックや矢印キーで選んだプロジェクトを通知します。
   * @param project 選択したプロジェクト。未指定タブを選んだ場合は null。
   */
  onSelectProject: (project: Project | null) => void
  /**
   * プロジェクトに進行中の記録があるかを調べます。
   * @param project 記録中の表示を判定するプロジェクト。
   * @returns 対象プロジェクトに進行中の作業記録があれば true。
   */
  hasActiveRecord: (project: Project) => boolean
}

/**
 * プロジェクトのタブと追加ボタンを表示し、選択やフォーカス移動を扱います。
 * @param props タブの表示順、選択状態、記録中の判定と、利用者の操作を受ける通知先。
 * @returns プロジェクトの追加と、タブの選択・移動を行うツールバー。
 */
export default function ProjectTabs({ tabs, selectedProject, getAdjacentTabIndex, onAddProject, onSelectProject, hasActiveRecord }: ProjectTabsProps) {
  /** ツールバーのセクションが名前として参照する見出しの ID。 */
  const titleId = useId()
  /** 表示中の各タブのフォーカス先。 */
  const tabReferences = useRef<(HTMLButtonElement | null)[]>([])

  /**
   * 左右の矢印キーで隣接するタブをフォーカス・選択し、移動先がある場合はキーの既定動作を抑止します。
   * @param index キー入力を受けたタブの表示順の位置。
   * @param event キーボードイベント。左右の矢印以外や移動先の要素がない場合は処理しません。
   */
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
