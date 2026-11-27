import { Project } from 'kizamu-domain-typescript'

type ProjectTabsViewState = Readonly<{
  projects: readonly Project[]
  projectName: string
  showProjectDialog: boolean
}>

type ProjectTabsViewAction =
  | { type: 'signedOut' }
  | { type: 'dialogOpened' }
  | { type: 'dialogCancelled' }
  | { type: 'projectNameChanged', name: string }
  | { type: 'projectRegistered' }

export const initialProjectTabsViewState: ProjectTabsViewState = {
  projects: [],
  projectName: '',
  showProjectDialog: false,
}

export function projectTabsReducer(state: ProjectTabsViewState, action: ProjectTabsViewAction): ProjectTabsViewState {
  switch (action.type) {
    case 'signedOut':
      return initialProjectTabsViewState
    case 'dialogOpened':
      return { ...state, showProjectDialog: true }
    case 'dialogCancelled':
      return { ...state, showProjectDialog: false }
    case 'projectNameChanged':
      return { ...state, projectName: action.name }
    case 'projectRegistered':
      return {
        ...state,
        projects: [...state.projects, new Project(state.projectName)],
        projectName: '',
        showProjectDialog: false,
      }
  }
}
