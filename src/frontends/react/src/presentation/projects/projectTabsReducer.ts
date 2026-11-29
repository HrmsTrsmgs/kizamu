import { Project } from 'kizamu-domain-typescript'
import {
  initialProjectRegistrationViewState,
  projectRegistrationReducer,
  type ProjectRegistrationViewAction,
  type ProjectRegistrationViewState,
} from './projectRegistrationReducer'

type ProjectTabsViewState = Readonly<{
  projects: readonly Project[]
  selectedProject: Project | null
  registration: ProjectRegistrationViewState
}>

export const initialProjectTabsViewState: ProjectTabsViewState = {
  projects: [],
  selectedProject: null,
  registration: initialProjectRegistrationViewState,
}

type ProjectTabsViewAction = ProjectRegistrationViewAction | { type: 'projectSelected', project: Project | null }

/** プロジェクト一覧と選択状態を管理し、登録結果を反映します。 */
export function projectTabsReducer(state: ProjectTabsViewState, action: ProjectTabsViewAction): ProjectTabsViewState {
  if (action.type === 'projectSelected') return { ...state, selectedProject: action.project }

  return {
    ...state,
    projects: action.type === 'projectRegistered'
      ? [...state.projects, new Project(state.registration.projectName)]
      : state.projects,
    registration: projectRegistrationReducer(state.registration, action),
  }
}
