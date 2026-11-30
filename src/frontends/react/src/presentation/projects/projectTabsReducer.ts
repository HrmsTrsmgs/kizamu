import type { Project } from 'kizamu-domain-typescript'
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

export const initialProjectTabsViewState: ProjectTabsViewState = {
  projects: [],
  registration: initialProjectRegistrationViewState,
}

/** プロジェクトの登録結果をタブの一覧へ反映します。 */
export function projectTabsReducer(state: ProjectTabsViewState, action: ProjectRegistrationViewAction): ProjectTabsViewState {
  return {
    projects: action.type === 'projectRegistered'
      ? [...state.projects, action.project]
      : state.projects,
    registration: projectRegistrationReducer(state.registration, action),
  }
}
