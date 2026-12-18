import { useEffect, useEffectEvent, useReducer, useState } from 'react'
import type { Project } from 'kizamu-domain-typescript'
import { AuthenticationRequiredError } from '../authentication/authenticationRequiredError'
import type { ProjectGateway } from './projectGateway'
import { createProjectRegistrationOperation, registerProjectFromDialog } from './projectRegistrationOperation'
import { getProjectRegistrationView } from './projectRegistrationReducer'
import { getAdjacentProjectTabIndex, initialProjectTabsViewState, projectTabsReducer, type ProjectTabDirection } from './projectTabsReducer'

/**
 * 初回の一覧取得、タブの選択、ダイアログでの入力・登録・キャンセルを画面に提供します。
 * @param gateway 利用者のプロジェクトの取得と登録を受け持つゲートウェイ。
 * @returns プロジェクトの一覧・選択状態、フォーカスの移動先、登録ダイアログの状態と操作。
 */
export function useProjectTabs(gateway: ProjectGateway) {
  /** 一覧と登録ダイアログの状態、およびそれらを更新する操作の送り先。 */
  const [state, dispatch] = useReducer(projectTabsReducer, initialProjectTabsViewState)
  /** 一覧取得時にセッション認証が失効した状態。登録結果とは独立して保持します。 */
  const [isProjectListAuthenticationRequired, setIsProjectListAuthenticationRequired] = useState(false)
  /** 再描画しても同じ登録要求の進行状態を保持する、このマウントの登録操作。 */
  const [registerProject] = useState(() => createProjectRegistrationOperation())

  /** プロジェクト一覧の取得結果を画面状態に反映します。通常の失敗と再認証を区別し、取得完了を待たずに呼び出し元へ戻ります。 */
  const loadProjects = useEffectEvent(() => {
    void gateway.getProjects().then(
      /** @param projects 対象の利用者に属するプロジェクトの一覧。 */
      projects => dispatch({ type: 'projectsLoaded', projects }),
      /** @param error プロジェクト操作が失敗したときに受け取る例外。 */
      error => {
        if (error instanceof AuthenticationRequiredError) {
          setIsProjectListAuthenticationRequired(true)
          return
        }
        dispatch({ type: 'projectsLoadFailed' })
      },
    )
  })

  useEffect(() => {
    loadProjects()
  }, [])

  /** 登録操作により変わるダイアログの状態。 */
  const registration = getProjectRegistrationView(state.registration)

  return {
    /** 認証中の利用者のプロジェクト一覧。 */
    tabs: state.tabs,
    /** 一覧の取得に失敗し、表示内容を確定できないときに真。 */
    isListUnconfirmed: state.isListUnconfirmed,
    /** 選択中のプロジェクト。「未指定」のタブでは null。 */
    selectedProject: state.selectedProject,
    /**
     * タブの選択時に呼び、対応するプロジェクトまたは null を選択状態にします。
     * @param project 選択するプロジェクト。未指定タブの場合は null。
     */
    selectProject:
      (project: Project | null) => dispatch({ type: 'projectSelected', project }),
    /**
     * 現在のタブ一覧から、指定方向の移動先の位置を取得します。
     * @param index 現在フォーカスしているタブの表示順の位置。
     * @param direction タブを移動する方向。
     * @returns 指定方向に隣接するタブの表示順の位置。端では反対側へ折り返します。
     */
    getAdjacentTabIndex: (index: number, direction: ProjectTabDirection) => getAdjacentProjectTabIndex(state.tabs, index, direction),
    /** プロジェクト追加ダイアログの状態と操作。 */
    registration: {
      ...registration,
      /** 登録または一覧取得でセッション認証が失効し、再認証が必要な状態。 */
      isAuthenticationRequired: registration.isAuthenticationRequired || isProjectListAuthenticationRequired,
      /** 追加ダイアログを開く。 */
      open: () => dispatch({ type: 'dialogOpened' }),
      /**
       * 入力欄で変更されたプロジェクト名を下書きに反映します。
       * @param name 利用者が変更した登録前のプロジェクト名。
       */
      changeName:
        (name: string) => dispatch({ type: 'projectNameChanged', name }),
      /** ダイアログを閉じ、名前の下書きとエラーを解除します。開始済みの登録通信は中断しません。 */
      cancel: () => dispatch({ type: 'dialogCancelled' }),
      /**
       * 入力した名前で登録を要求し、その結果を画面に反映します。
       * @returns 登録と結果の通知が完了する Promise。登録要求中の場合は新しい要求を送らずに完了します。
       */
      register: () => registerProjectFromDialog(state.registration, gateway, registerProject, dispatch),
    },
  }
}
