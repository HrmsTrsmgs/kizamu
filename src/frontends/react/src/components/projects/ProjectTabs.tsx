import { useId, type KeyboardEvent } from 'react'
import type { Project } from 'kizamu-domain-typescript'
import { projectTabId, projectTabPanelId } from './projectTabPanelId'

type ProjectTabsProps = {
  projects: readonly Project[]
  selectedProject: Project | undefined
  onAddProject: () => void
  onSelectProject: (project: Project | undefined) => void
}

export default function ProjectTabs({ projects, selectedProject, onAddProject, onSelectProject }: ProjectTabsProps) {
  const titleId = useId()

  function selectTabWithArrow(event: KeyboardEvent<HTMLButtonElement>) {
    const tab = event.currentTarget
    let nextTab: Element | null | undefined
    switch (event.key) {
      case 'ArrowRight':
        nextTab = tab.nextElementSibling ?? tab.parentElement?.firstElementChild
        break
      case 'ArrowLeft':
        nextTab = tab.previousElementSibling ?? tab.parentElement?.lastElementChild
        break
      default:
        return
    }

    if (!(nextTab instanceof HTMLButtonElement)) return

    event.preventDefault()
    nextTab.focus()
    nextTab.click()
  }

  return (
    <section className="project-toolbar" aria-labelledby={titleId}>
      <div className="project-toolbar-heading">
        <h2 id={titleId}>プロジェクト</h2>
        <button className="project-add-button" type="button" onClick={onAddProject}>追加</button>
      </div>
      <div className="project-tabs" role="tablist" aria-label="プロジェクト">
        {[undefined, ...projects].map((project, index) => {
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
              onClick={() => onSelectProject(project)}
              onKeyDown={selectTabWithArrow}
            >{project ? project.name : '未指定'}</button>
          )
        })}
      </div>
    </section>
  )
}
