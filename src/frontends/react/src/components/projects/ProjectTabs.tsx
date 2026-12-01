import { useId, type KeyboardEvent } from 'react'
import type { Project } from 'kizamu-domain-typescript'

type ProjectTabsProps = {
  projects: readonly Project[]
  selectedProject: Project | undefined
  onAddProject: () => void
  onSelectProject: (project: Project | undefined) => void
}

export default function ProjectTabs({ projects, selectedProject, onAddProject, onSelectProject }: ProjectTabsProps) {
  const titleId = useId()

  function selectNextTab(event: KeyboardEvent<HTMLButtonElement>) {
    if (event.key !== 'ArrowRight') return

    const nextTab = event.currentTarget.nextElementSibling ?? event.currentTarget.parentElement?.firstElementChild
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
        {[undefined, ...projects].map((project, index) => (
          <button
            className={project ? 'project-tab' : 'project-default project-tab'}
            role="tab"
            aria-selected={selectedProject === project}
            type="button"
            key={index}
            onClick={() => onSelectProject(project)}
            onKeyDown={selectNextTab}
          >{project ? project.name : '未指定'}</button>
        ))}
      </div>
    </section>
  )
}
