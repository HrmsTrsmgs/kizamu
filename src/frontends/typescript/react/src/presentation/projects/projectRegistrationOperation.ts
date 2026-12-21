import type { Project } from 'kizamu-domain-typescript'
import { AuthenticationRequiredError } from '../authentication/authenticationRequiredError'
import type { ProjectGateway } from './projectGateway'
import type { ProjectRegistrationResult, ProjectRegistrationState, ProjectRegistrationViewAction } from './projectRegistrationReducer'

/**
 * 応答を待っている間の重複登録を防ぎ、登録結果を通知する操作を作ります。
 * @returns 他の操作とは独立し、同時に一件の登録要求を受け付ける登録操作。
 */
export function createProjectRegistrationOperation() {
  /** この操作で登録要求が進行中かどうか。 */
  let isRegistering = false

  /**
   * 呼び出した時点の名前と通信先で登録し、その成功または失敗を通知します。
   * @param name 登録または入力するプロジェクト名。
   * @param gateway この利用者のプロジェクトの通信先。
   * @param notify 登録要求の結果を反映する通知先。
   * @returns 登録と結果の通知が完了する Promise。すでに登録要求中なら重複要求を送らずに完了します。
   */
  return async function registerProject(name: string, gateway: ProjectGateway, notify: (/** 登録要求によって確定した成功または失敗の通知。 */ result: ProjectRegistrationResult) => void) {
    if (isRegistering) return
    isRegistering = true
    /** 一覧に加える、登録応答で確定したプロジェクト。 */
    let project: Project
    try {
      project = await gateway.registerProject(name)
    } catch (
      /** プロジェクト登録の失敗理由。認証の失効を区別して通知する。 */
      error) {
      notify({
        /** 登録要求の失敗の種類。 */
        type: error instanceof AuthenticationRequiredError ? 'projectAuthenticationRequired' : 'projectRegistrationFailed'
      })
      return
    } finally {
      isRegistering = false
    }
    notify({ type: 'projectRegistered', project })
  }
}

/**
 * 送信時の下書きで登録し、成功と通常の失敗には送信元のダイアログの識別子を付けて通知します。
 * 認証切れはダイアログに関係なく通知します。
 * @param registration 送信時の登録ダイアログの状態。
 * @param gateway 利用者のプロジェクトの通信先。
 * @param registerProject 重複要求を防ぐために同じ画面で共有する登録操作。
 * @param dispatch 登録結果を画面に反映する通知先。
 * @returns 登録と通知が完了する Promise。登録中の重複要求は送信も通知もせずに完了します。
 */
export function registerProjectFromDialog(
  registration: ProjectRegistrationState,
  gateway: ProjectGateway,
  registerProject: ReturnType<typeof createProjectRegistrationOperation>,
  dispatch: (/** 登録結果を反映するイベント。 */ action: ProjectRegistrationViewAction) => void,
) {
  const { projectName, dialogId } = registration
  return registerProject(projectName, gateway, result =>
    dispatch(result.type === 'projectAuthenticationRequired' ? result : { ...result, dialogId }))
}
