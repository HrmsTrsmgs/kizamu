import { useEffect, useEffectEvent, useReducer, useRef } from 'react'
import type { Project } from 'kizamu-domain-typescript'
import { AuthenticationRequiredError } from '../authentication/authenticationRequiredError'
import type { ProjectGateway } from './projectGateway'
import { getAdjacentProjectTabIndex, initialProjectTabsViewState, projectTabsReducer, type ProjectTabDirection } from './projectTabsReducer'

/**
 * 初回の一覧取得、タブの選択、ダイアログでの入力・登録・キャンセルを画面に提供します。
 * @param gateway 利用者のプロジェクトの取得と登録を受け持つゲートウェイ。
 */
export function useProjectTabs(gateway: ProjectGateway) {
  /** 一覧と登録ダイアログの状態、およびそれらを更新する操作の送り先。 */
  const [state, dispatch] = useReducer(projectTabsReducer, initialProjectTabsViewState)
  /** 応答待ちの間、再描画を待たずに重複登録を防ぐフラグ。 */
  const isRegistering = useRef(false)

  /** 最初の表示で一覧を取得し、通常の失敗と再認証を区別して伝えます。 */
  const loadProjects = useEffectEvent(() => {
    void gateway.getProjects().then(
      /** @param projects 対象の利用者に属するプロジェクトの一覧。 */
      projects => dispatch({ type: 'projectsLoaded', projects }),
      /** @param error プロジェクト操作が失敗したときに受け取る例外。 */
      error => dispatch({
        /** プロジェクト画面で起きた操作や通信結果を区別する種類。 */
        type: error instanceof AuthenticationRequiredError ? 'projectAuthenticationRequired' : 'projectsLoadFailed',
      }),
    )
  })

  useEffect(() => {
    loadProjects()
  }, [])

  return {
    /** 認証中の利用者のプロジェクト一覧。 */
    tabs: state.tabs,
    /** 一覧の取得に失敗し、表示内容を確定できないときに真。 */
    isListUnconfirmed: state.isListUnconfirmed,
    /** 選択中のプロジェクト。「未指定」のタブでは null。 */
    selectedProject: state.selectedProject,
    /** タブの選択時に呼び、対応するプロジェクトまたは null を選択状態にする。 */
    selectProject:
      /** @param project タブに対応するプロジェクト。「未指定」の場合は null。 */
      (project: Project | null) => dispatch({ type: 'projectSelected', project }),
    /** 現在のタブ一覧から、指定方向の移動先の位置を取得します。 */
    getAdjacentTabIndex: (index: number, direction: ProjectTabDirection) => getAdjacentProjectTabIndex(state.tabs, index, direction),
    /** プロジェクト追加ダイアログの状態と操作。 */
    registration: {
      ...state.registration,
      /** 追加ダイアログを開く。 */
      open: () => dispatch({ type: 'dialogOpened' }),
      /** 入力欄で変更されたプロジェクト名を下書きに反映する。 */
      changeName:
        /** @param name 登録または入力するプロジェクト名。 */
        (name: string) => dispatch({ type: 'projectNameChanged', name }),
      /** 登録を取り消してダイアログを閉じる。 */
      cancel: () => dispatch({ type: 'dialogCancelled' }),
      /** 入力した名前で登録を要求し、その結果を画面に反映する。 */
      register: async () => {
        if (isRegistering.current) return
        isRegistering.current = true
        /** 一覧に加える、登録応答で確定したプロジェクト。 */
        let project: Project
        try {
          project = await gateway.registerProject(state.registration.projectName)
        } catch (
          /** プロジェクト登録の失敗理由。認証の失効を区別して画面に反映する。 */
          error) {
          dispatch({
            /** プロジェクト画面で起きた操作や通信結果を区別する種類。 */
            type: error instanceof AuthenticationRequiredError ? 'projectAuthenticationRequired' : 'projectRegistrationFailed'
          })
          return
        } finally {
          isRegistering.current = false
        }
        dispatch({ type: 'projectRegistered', project })
      },
    },
  }
}
