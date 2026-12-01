import type { Project } from 'kizamu-domain-typescript'
import {
  initialProjectRegistrationViewState,
  projectRegistrationReducer,
  type ProjectRegistrationViewAction,
  type ProjectRegistrationViewState,
} from './projectRegistrationReducer'

type ProjectTabsViewState = Readonly<{
  projects: readonly Project[]
  selectedProject: Project | null
  isListUnconfirmed: boolean
  registration: ProjectRegistrationViewState
}>

export const initialProjectTabsViewState: ProjectTabsViewState = {
  projects: [],
  selectedProject: null,
  isListUnconfirmed: false,
  registration: initialProjectRegistrationViewState,
}

type ProjectTabsViewAction =
  | ProjectRegistrationViewAction
  | { type: 'projectSelected'; project: Project | null }
  | { type: 'projectsLoaded'; projects: readonly Project[] }
  | { type: 'projectsLoadFailed' }

/** プロジェクト一覧の取得結果と登録操作をタブの状態へ反映します。 */
export function projectTabsReducer(state: ProjectTabsViewState, action: ProjectTabsViewAction): ProjectTabsViewState {
  switch (action.type) {
    case 'projectSelected':
      return { ...state, selectedProject: action.project }
    case 'projectsLoaded':
      return { ...state, projects: [...action.projects, ...state.projects], isListUnconfirmed: false }
    case 'projectsLoadFailed':
      return { ...state, isListUnconfirmed: true }
    default:
      return {
        ...state,
        projects: action.type === 'projectRegistered'
          ? [...state.projects, action.project]
          : state.projects,
        registration: projectRegistrationReducer(state.registration, action),
      }
  }
}
