import type { Project } from 'kizamu-domain-typescript'
import {
  initialProjectRegistrationViewState,
  projectRegistrationReducer,
  type ProjectRegistrationViewAction,
  type ProjectRegistrationViewState,
} from './projectRegistrationReducer'

/** 一覧取得・選択・登録の結果をタブとダイアログへ渡す表示状態。 */
type ProjectTabsViewState = Readonly<{
  /** 取得または登録したプロジェクトをタブに並べる順序付きの一覧。 */
  projects: readonly Project[]
  /** 選択したプロジェクトの参照。null は未指定タブを表します。 */
  selectedProject: Project | null
  /** 一覧取得が失敗し、最新のプロジェクト一覧を確認できていない状態。 */
  isListUnconfirmed: boolean
  /** 登録ダイアログの入力・表示・エラー状態。 */
  registration: ProjectRegistrationViewState
}>

/** タブにプロジェクトがなく、未指定タブが選ばれている初期状態。 */
export const initialProjectTabsViewState: ProjectTabsViewState = {
  projects: [],
  selectedProject: null,
  isListUnconfirmed: false,
  registration: initialProjectRegistrationViewState,
}

/** プロジェクトの選択、一覧の取得結果、登録操作を表すイベント。 */
type ProjectTabsViewAction =
  | ProjectRegistrationViewAction
  | {
    /** 選択操作の識別子。 */
    type: 'projectSelected';
    /** 選んだタブのプロジェクト。未指定タブでは null。 */
    project: Project | null
  }
  | {
    /** 一覧取得の成功を示す識別子。 */
    type: 'projectsLoaded';
    /** 取得した順序を保って既存の一覧の先頭に加えるプロジェクト。 */
    projects: readonly Project[]
  }
  | {
    /** 一覧取得が失敗したことを示す識別子。 */
    type: 'projectsLoadFailed'
  }

/**
 * プロジェクト一覧の取得結果と登録操作をタブの状態へ反映します。
 * @param state 操作を反映する前の画面状態。
 * @param action 画面で起きた操作または通信結果を表すイベント。
 */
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
