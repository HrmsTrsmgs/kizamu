import { Project } from 'kizamu-domain-typescript'
import {
  initialProjectRegistrationViewState,
  projectRegistrationReducer,
  type ProjectRegistrationViewAction,
  type ProjectRegistrationViewState,
} from './projectRegistrationReducer'

type ProjectTabsViewState = Readonly<{
  projects: readonly Project[]
  registration: ProjectRegistrationViewState
}>

type ProjectTabsViewAction = ProjectRegistrationViewAction | { type: 'signedOut' }

export const initialProjectTabsViewState: ProjectTabsViewState = {
  projects: [],
  registration: initialProjectRegistrationViewState,
}

/** プロジェクトの登録結果をタブの一覧へ反映し、ログアウト時に一覧と下書きを破棄します。 */
export function projectTabsReducer(state: ProjectTabsViewState, action: ProjectTabsViewAction): ProjectTabsViewState {
  if (action.type === 'signedOut') return initialProjectTabsViewState

  return {
    projects: action.type === 'projectRegistered'
      ? [...state.projects, new Project(state.registration.projectName)]
      : state.projects,
    registration: projectRegistrationReducer(state.registration, action),
  }
}
