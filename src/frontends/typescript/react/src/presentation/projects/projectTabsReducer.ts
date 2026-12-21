import type { Project } from 'kizamu-domain-typescript'
import {
  getProjectRegistrationView,
  initialProjectRegistrationState,
  projectRegistrationReducer,
  type ProjectRegistrationViewAction,
  type ProjectRegistrationState,
} from './projectRegistrationReducer'

/** 一覧取得・選択・登録の結果をタブとダイアログへ渡す表示状態。 */
type ProjectTabsViewState = Readonly<{
  /** 先頭の未指定タブに続く、取得または登録したプロジェクトの一覧。 */
  tabs: readonly [null, ...Project[]]
  /** 選択したプロジェクトの参照。null は未指定タブを表します。 */
  selectedProject: Project | null
  /** 一覧取得が失敗し、最新のプロジェクト一覧を確認できていない状態。 */
  isListUnconfirmed: boolean
  /** 一覧取得時のセッション認証切れ。登録の結果とは独立して保持します。 */
  isProjectListAuthenticationRequired: boolean
  /** 登録ダイアログの入力・表示・エラー状態。 */
  registration: ProjectRegistrationState
}>

/** 表示順で一つ前または一つ後のタブへ移動する方向を表します。 */
export type ProjectTabDirection = 'previous' | 'next'

/** タブにプロジェクトがなく、未指定タブが選ばれている初期状態。 */
export const initialProjectTabsViewState: ProjectTabsViewState = {
  tabs: [null],
  selectedProject: null,
  isListUnconfirmed: false,
  isProjectListAuthenticationRequired: false,
  registration: initialProjectRegistrationState,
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
    /** サーバーの応答順のプロジェクト一覧。 */
    projects: readonly Project[]
  }
  | {
    /** 一覧取得が失敗したことを示す識別子。 */
    type: 'projectsLoadFailed'
  }
  | {
    /** 一覧取得時の認証切れを示す識別子。 */
    type: 'projectListAuthenticationRequired'
  }

/**
 * プロジェクト一覧の取得結果と登録操作をタブの状態へ反映します。
 * @param state 操作を反映する前の画面状態。
 * @param action 画面で起きた操作または通信結果を表すイベント。
 * @returns 通知を反映したタブ・選択・登録ダイアログの状態。一覧取得時は応答順を保ち、同じ保存済み ID のプロジェクトは既存の参照を維持し、応答にない登録済みタブは末尾に残します。登録時は同じ保存済み ID のタブを重複追加しません。
 */
export function projectTabsReducer(state: ProjectTabsViewState, action: ProjectTabsViewAction): ProjectTabsViewState {
  switch (action.type) {
    case 'projectSelected':
      return { ...state, selectedProject: action.project }
    case 'projectsLoaded': {
      /** 一覧取得の応答より先に登録された可能性のある、現在のプロジェクトタブ。 */
      const [, ...registered] = state.tabs
      /** 取得した一覧順に、選択状態との対応を保てる既存の参照があれば再利用します。 */
      const projects = action.projects.map(project =>
        registered.find(registeredProject => hasSameSavedProjectId(registeredProject, project)) ?? project)
      /** 今回の応答には含まれず、一覧の後ろに引き続き表示する登録済みプロジェクト。 */
      const notLoaded = registered.filter(registeredProject =>
        !action.projects.some(project => hasSameSavedProjectId(registeredProject, project)))
      return { ...state, tabs: [null, ...projects, ...notLoaded], isListUnconfirmed: false }
    }
    case 'projectsLoadFailed':
      return { ...state, isListUnconfirmed: true }
    case 'projectListAuthenticationRequired':
      return { ...state, isProjectListAuthenticationRequired: true }
    default:
      return {
        ...state,
        tabs: action.type === 'projectRegistered'
          && !state.tabs.some(registeredProject => hasSameSavedProjectId(registeredProject, action.project))
          ? [...state.tabs, action.project]
          : state.tabs,
        registration: projectRegistrationReducer(state.registration, action),
      }
  }
}

/**
 * 一覧と登録ダイアログを表示するための状態を返します。
 * @param state タブと登録ダイアログの現在の状態。
 * @returns 選択中のタブ、一覧の取得状態、登録ダイアログの表示状態と再認証の要否。
 */
export function getProjectTabsView(state: ProjectTabsViewState) {
  /** 登録操作の結果に応じた表示状態。 */
  const registration = getProjectRegistrationView(state.registration)
  return {
    /** 認証中の利用者のプロジェクト一覧。 */
    tabs: state.tabs,
    /** 一覧の取得に失敗し、表示内容を確定できないときに真。 */
    isListUnconfirmed: state.isListUnconfirmed,
    /** 選択中のプロジェクト。「未指定」のタブでは null。 */
    selectedProject: state.selectedProject,
    /** 登録ダイアログの表示状態と再認証の要否。 */
    registration: {
      ...registration,
      /** 登録または一覧取得で認証が失効し、再認証が必要な状態。 */
      isAuthenticationRequired: registration.isAuthenticationRequired || state.isProjectListAuthenticationRequired,
    },
  }
}

/**
 * タブの項目と応答のプロジェクトが、同じ保存済みIDを持つか判定します。
 * @param tabProject タブのプロジェクト。「未指定」の場合は null。
 * @param responseProject 一覧取得または登録の応答で得たプロジェクト。
 * @returns タブの項目が保存済みの識別子を持ち、その識別子が応答と同じ場合は true。
 */
function hasSameSavedProjectId(tabProject: Project | null, responseProject: Project): boolean {
  /** タブの項目が保存済みの場合にのみ取得できる識別子。 */
  const tabProjectId = tabProject?.id
  return tabProjectId !== undefined && tabProjectId === responseProject.id
}

/**
 * 現在のタブに隣接する、指定方向のタブの位置を取得します。
 * @param tabs 先頭に未指定タブを含む、表示順の一覧。
 * @param index フォーカスされているタブの一覧内での位置。
 * @param direction 表示順に対する移動方向。
 * @returns 指定した方向に隣接するタブの位置。表示順の端では反対側の端を返します。
 */
export function getAdjacentProjectTabIndex(tabs: ProjectTabsViewState['tabs'], index: number, direction: ProjectTabDirection): number {
  /** 表示順で一つ隣への相対位置です。 */
  const offset = direction === 'previous' ? -1 : 1
  return (index + offset + tabs.length) % tabs.length
}
