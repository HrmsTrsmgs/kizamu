import type { Project } from 'kizamu-domain-typescript'
import {
  initialProjectRegistrationViewState,
  projectRegistrationReducer,
  type ProjectRegistrationViewAction,
  type ProjectRegistrationViewState,
} from './projectRegistrationReducer'

/** 一覧取得・選択・登録の結果をタブとダイアログへ渡す表示状態。 */
type ProjectTabsViewState = Readonly<{
  /** 先頭の未指定タブに続く、取得または登録したプロジェクトの一覧。 */
  tabs: readonly [null, ...Project[]]
  /** 選択したプロジェクトの参照。null は未指定タブを表します。 */
  selectedProject: Project | null
  /** 一覧取得が失敗し、最新のプロジェクト一覧を確認できていない状態。 */
  isListUnconfirmed: boolean
  /** 登録ダイアログの入力・表示・エラー状態。 */
  registration: ProjectRegistrationViewState
}>

/** 表示順で一つ前または一つ後のタブへ移動する方向を表します。 */
export type ProjectTabDirection = 'previous' | 'next'

/** タブにプロジェクトがなく、未指定タブが選ばれている初期状態。 */
export const initialProjectTabsViewState: ProjectTabsViewState = {
  tabs: [null],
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
    case 'projectsLoaded': {
      const [, ...registered] = state.tabs
      const projects = action.projects.map(project =>
        registered.find(registeredProject => registeredProject.id !== undefined && registeredProject.id === project.id) ?? project)
      const notLoaded = registered.filter(registeredProject =>
        !action.projects.some(project => registeredProject.id !== undefined && project.id === registeredProject.id))
      return { ...state, tabs: [null, ...projects, ...notLoaded], isListUnconfirmed: false }
    }
    case 'projectsLoadFailed':
      return { ...state, isListUnconfirmed: true }
    default:
      return {
        ...state,
        tabs: action.type === 'projectRegistered'
          && !state.tabs.some(registeredProject => registeredProject?.id !== undefined && registeredProject.id === action.project.id)
          ? [...state.tabs, action.project]
          : state.tabs,
        registration: projectRegistrationReducer(state.registration, action),
      }
  }
}

/**
 * フォーカス位置から表示順で隣のタブへ移動し、端では反対側へ折り返す位置を返します。
 * @param tabs 先頭に未指定タブを含む、表示順の一覧。
 * @param index フォーカスされているタブの一覧内での位置。
 * @param direction 表示順に対する移動方向。
 */
export function getAdjacentProjectTabIndex(tabs: ProjectTabsViewState['tabs'], index: number, direction: ProjectTabDirection): number {
  /** 表示順で一つ隣への相対位置です。 */
  const offset = direction === 'previous' ? -1 : 1
  return (index + offset + tabs.length) % tabs.length
}
