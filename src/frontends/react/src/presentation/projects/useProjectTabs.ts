import { useReducer, useState } from 'react'
import type { Project } from 'kizamu-domain-typescript'
import { getAdjacentProjectTabIndex, initialProjectTabsViewState, projectTabsReducer, type ProjectTabDirection } from './projectTabsReducer'

/** 表示するタブと選択、移動、プロジェクト登録の操作を提供します。 */
export function useProjectTabs() {
  const [state, dispatch] = useReducer(projectTabsReducer, initialProjectTabsViewState)
  const [selectedProject, selectProject] = useState<Project>()

  return {
    tabs: state.tabs,
    selectedProject,
    selectProject,
    /** 現在のタブ一覧から、指定方向の移動先の位置を取得します。 */
    getAdjacentTabIndex: (index: number, direction: ProjectTabDirection) => getAdjacentProjectTabIndex(state.tabs, index, direction),
    registration: {
      ...state.registration,
      open: () => dispatch({ type: 'dialogOpened' }),
      changeName: (name: string) => dispatch({ type: 'projectNameChanged', name }),
      cancel: () => dispatch({ type: 'dialogCancelled' }),
      register: () => dispatch({ type: 'projectRegistered' }),
    },
  }
}
