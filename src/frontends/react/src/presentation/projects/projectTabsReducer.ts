import { Project } from 'kizamu-domain-typescript'
import {
  initialProjectRegistrationViewState,
  projectRegistrationReducer,
  type ProjectRegistrationViewAction,
  type ProjectRegistrationViewState,
} from './projectRegistrationReducer'

/** プロジェクトタブの表示順と登録ダイアログの状態を表します。 */
type ProjectTabsViewState = Readonly<{
  /** 先頭の未指定タブに続けて登録済みのプロジェクトが並びます。 */
  tabs: readonly [undefined, ...Project[]]
  registration: ProjectRegistrationViewState
}>

/** 表示順で一つ前または一つ後のタブへ移動する方向を表します。 */
export type ProjectTabDirection = 'previous' | 'next'

/** 未指定タブだけを表示し、登録ダイアログを閉じた状態です。 */
export const initialProjectTabsViewState: ProjectTabsViewState = {
  tabs: [undefined],
  registration: initialProjectRegistrationViewState,
}

/** プロジェクトの登録結果をタブの一覧へ反映します。 */
export function projectTabsReducer(state: ProjectTabsViewState, action: ProjectRegistrationViewAction): ProjectTabsViewState {
  return {
    tabs: action.type === 'projectRegistered'
      ? [...state.tabs, new Project(state.registration.projectName)]
      : state.tabs,
    registration: projectRegistrationReducer(state.registration, action),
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
