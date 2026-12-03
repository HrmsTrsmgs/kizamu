import type { Project } from 'kizamu-domain-typescript'
import { AuthenticationRequiredError } from '../authentication/authenticationRequiredError'
import type { ProjectGateway } from './projectGateway'
import type { ProjectRegistrationResult } from './projectRegistrationReducer'

/** 応答を待っている間の重複登録を防ぎ、登録結果を通知する操作を作ります。 */
export function createProjectRegistrationOperation() {
  /** この操作で登録要求が進行中かどうか。 */
  let isRegistering = false

  /**
   * 呼び出した時点の名前と通信先で登録し、その成功または失敗を通知します。
   * @param name 登録または入力するプロジェクト名。
   * @param gateway この利用者のプロジェクトの通信先。
   * @param notify 登録要求の結果を反映する通知先。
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
