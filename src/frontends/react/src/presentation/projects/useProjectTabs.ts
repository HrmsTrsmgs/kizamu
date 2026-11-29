import { useReducer, useState } from 'react'
import type { Project } from 'kizamu-domain-typescript'
import { initialProjectTabsViewState, projectTabsReducer } from './projectTabsReducer'

export function useProjectTabs() {
  const [state, dispatch] = useReducer(projectTabsReducer, initialProjectTabsViewState)
  const [selectedProject, selectProject] = useState<Project>()

  return {
    projects: state.projects,
    selectedProject,
    selectProject,
    registration: {
      ...state.registration,
      open: () => dispatch({ type: 'dialogOpened' }),
      changeName: (name: string) => dispatch({ type: 'projectNameChanged', name }),
      cancel: () => dispatch({ type: 'dialogCancelled' }),
      register: () => dispatch({ type: 'projectRegistered' }),
    },
  }
}
