import type { Project } from 'kizamu-domain-typescript'

export type ProjectRegistrationViewState = Readonly<{
  projectName: string
  isOpen: boolean
}>

export type ProjectRegistrationViewAction =
  | { type: 'dialogOpened' }
  | { type: 'dialogCancelled' }
  | { type: 'projectNameChanged', name: string }
  | { type: 'projectRegistered', project: Project }

export const initialProjectRegistrationViewState: ProjectRegistrationViewState = {
  projectName: '',
  isOpen: false,
}

/** プロジェクト追加ダイアログの下書きと開閉を管理します。 */
export function projectRegistrationReducer(
  state: ProjectRegistrationViewState,
  action: ProjectRegistrationViewAction,
): ProjectRegistrationViewState {
  switch (action.type) {
    case 'dialogOpened':
      return { ...state, isOpen: true }
    case 'projectNameChanged':
      return { ...state, projectName: action.name }
    case 'dialogCancelled':
    case 'projectRegistered':
      return initialProjectRegistrationViewState
  }
}
