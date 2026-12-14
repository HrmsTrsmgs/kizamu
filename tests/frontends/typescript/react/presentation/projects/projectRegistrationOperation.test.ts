// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { AuthenticationRequiredError } from '../../../../../../src/frontends/typescript/react/src/presentation/authentication/authenticationRequiredError'
import type { ProjectGateway } from '../../../../../../src/frontends/typescript/react/src/presentation/projects/projectGateway'
import { createProjectRegistrationOperation, registerProjectFromDialog } from '../../../../../../src/frontends/typescript/react/src/presentation/projects/projectRegistrationOperation'
import {
  initialProjectRegistrationState,
  type ProjectRegistrationResult,
  type ProjectRegistrationViewAction,
} from '../../../../../../src/frontends/typescript/react/src/presentation/projects/projectRegistrationReducer'
import { createProjectGatewayStub } from '../../test/createProjectGatewayStub'

describe('createProjectRegistrationOperation', () => {
  /** 一つの登録操作が要求中かどうかを管理し、結果を通知する検証対象。 */
  let tested: ReturnType<typeof createProjectRegistrationOperation>
  /** 登録要求の入力と回数を観測し、各ケースの応答を返す処理。 */
  let registerProject: Mock<ProjectGateway['registerProject']>
  /** ケースごとに登録結果を差し替える通信の代役。 */
  let gateway: ProjectGateway
  /** 登録操作が通知した結果を観測する通知先。 */
  let notify: Mock<(/** 登録要求によって通知された結果。 */ result: ProjectRegistrationResult) => void>
  /** 通常の登録要求に対して返すプロジェクト。 */
  let 通常の登録結果: Project
  /** 二回の登録要求の最初の成功で返すプロジェクト。 */
  let 最初の登録結果: Project
  /** 最初の成功と区別する次の登録結果。 */
  let 次の登録結果: Project

  beforeEach(() => {
    通常の登録結果 = new Project('登録済み')
    最初の登録結果 = new Project('登録済みA')
    次の登録結果 = new Project('登録済みB')
    tested = createProjectRegistrationOperation()
    registerProject = vi.fn<ProjectGateway['registerProject']>().mockResolvedValue(通常の登録結果)
    gateway = { ...createProjectGatewayStub(), registerProject }
    notify = vi.fn()
  })

  it('指定したプロジェクト名で登録を要求します', async () => {
    await tested('プロジェクトA', gateway, notify)

    registerProject.should.have.been.calledOnceWith('プロジェクトA')
  })

  it('登録に成功するとサーバーから受け取ったプロジェクトを通知します', async () => {
    /** 入力とは異なり、サーバーで確定した名前と識別子を持つ登録結果。 */
    const 登録結果 = new Project('登録済み', 'project-id')
    arrangeRegistrationResult(登録結果)

    await tested('プロジェクトA', gateway, notify)

    notify.should.have.been.calledOnceWith({ type: 'projectRegistered', project: 登録結果 })
  })

  it('登録の応答を待っている間は別の名前でも重ねて登録しません', async () => {
    /** 最初の登録を保留し、次の操作まで応答を制御する。 */
    const 応答 = arrangePendingRegistration()

    /** 先に要求した登録と、その応答を待っている間に実行する二度目の登録。 */
    const 最初の登録 = tested('プロジェクトA', gateway, notify)
    /** 最初の登録が返る前に試す重複登録。 */
    const 二度目の登録 = tested('プロジェクトB', gateway, notify)
    応答.resolve(通常の登録結果)
    await Promise.all([最初の登録, 二度目の登録])

    registerProject.should.have.been.calledOnceWith('プロジェクトA')
    notify.should.have.callCount(1)
  })

  describe.each([
    {
      /** このケースの登録失敗の種別。 */
      name: '通常失敗',
      /** 通常の通信失敗を再現する例外。 */
      error: new Error('登録失敗'),
      /** 通常失敗として通知するイベント。 */
      expected: 'projectRegistrationFailed'
    },
    {
      /** このケースの登録失敗の種別。 */
      name: '認証失敗',
      /** 認証が切れた登録要求を再現する例外。 */
      error: new AuthenticationRequiredError(),
      /** 再認証を要求するイベント。 */
      expected: 'projectAuthenticationRequired'
    }
  ])('$name の場合', ({ error, expected }) => {
    beforeEach(() => {
      arrangeRegistrationFailure(error)
    })

    it('失敗の種別を通知します', async () => {
      await tested('プロジェクトA', gateway, notify)

      notify.should.have.been.calledOnceWith({ type: expected })
    })

    it('失敗の後に再び登録できます', async () => {
      await tested('プロジェクトA', gateway, notify)

      await tested('プロジェクトB', gateway, notify)

      registerProject.mock.calls.should.toStrictEqual([['プロジェクトA'], ['プロジェクトB']])
      notify.should.have.been.lastCalledWith({ type: 'projectRegistered', project: 通常の登録結果 })
    })
  })

  it('登録に成功した後も次のプロジェクトを登録できます', async () => {
    arrangeSuccessfulRegistrations(最初の登録結果, 次の登録結果)
    await tested('プロジェクトA', gateway, notify)

    await tested('プロジェクトB', gateway, notify)

    registerProject.mock.calls.should.toStrictEqual([['プロジェクトA'], ['プロジェクトB']])
    notify.should.have.been.lastCalledWith({ type: 'projectRegistered', project: 次の登録結果 })
  })

  describe('registerProjectFromDialog', () => {
    /** プロジェクト名を入力して送信した時点のダイアログ。 */
    let 送信時: typeof initialProjectRegistrationState
    /** 登録結果を反映するために画面へ送られたイベントを観測する通知先。 */
    let dispatch: Mock<(/** 画面に反映する登録イベント。 */ action: ProjectRegistrationViewAction) => void>

    beforeEach(() => {
      送信時 = { ...initialProjectRegistrationState, isOpen: true, projectName: 'プロジェクトA', dialogId: 7 }
      dispatch = vi.fn()
    })

    // プロジェクト登録 02 成功通知の内容は直接検証していないため、Issue #73 で成功通知を検証するときに解除する。
    it.skip('登録に成功すると確定したプロジェクトと送信時のダイアログIDを通知します', async () => {
      await registerProjectFromDialog(送信時, gateway, tested, dispatch)

      dispatch.mock.calls.should.toStrictEqual([[{ type: 'projectRegistered', project: 通常の登録結果, dialogId: 送信時.dialogId }]])
    })

    // プロジェクト登録 03 通常失敗の通知内容は直接検証していないため、Issue #73 で通常失敗の通知を検証するときに解除する。
    it.skip('登録が通常の失敗で終わると送信時のダイアログIDを付けて失敗を通知します', async () => {
      arrangeRegistrationFailure(new Error('登録失敗'))

      await registerProjectFromDialog(送信時, gateway, tested, dispatch)

      dispatch.mock.calls.should.toStrictEqual([[{ type: 'projectRegistrationFailed', dialogId: 送信時.dialogId }]])
    })

    // プロジェクト登録 04 認証切れの通知内容は直接検証していないため、Issue #73 で認証切れの通知を検証するときに解除する。
    it.skip('登録時に認証が切れるとダイアログIDを付けずに再認証が必要なことを通知します', async () => {
      arrangeRegistrationFailure(new AuthenticationRequiredError())

      await registerProjectFromDialog(送信時, gateway, tested, dispatch)

      dispatch.mock.calls.should.toStrictEqual([[{ type: 'projectAuthenticationRequired' }]])
    })
  })

  /**
   * 次の登録要求が指定した例外で失敗するようにします。
   * @param error 登録要求が失敗した原因を表す例外。
   */
  function arrangeRegistrationFailure(error: Error) {
    registerProject.mockRejectedValueOnce(error)
  }

  /**
   * 次の登録要求が指定したプロジェクトで成功するようにします。
   * @param project 次の登録要求に対して確定した結果として返すプロジェクト。
   */
  function arrangeRegistrationResult(project: Project) {
    registerProject.mockResolvedValueOnce(project)
  }

  /**
   * 登録要求に引数の順で異なる登録結果を返します。
   * @param projects 登録要求ごとに指定順で返す確定プロジェクト。
   */
  function arrangeSuccessfulRegistrations(...projects: Project[]) {
    for (const project of projects) arrangeRegistrationResult(project)
  }

  /**
   * 登録要求の応答を保留し、テストから完了させられるようにします。
   * @returns 保留した登録応答の成功・失敗をテストから決める操作。
   */
  function arrangePendingRegistration() {
    /** 保留中の登録応答。 */
    const response = Promise.withResolvers<Project>()
    registerProject.mockReturnValue(response.promise)
    return response
  }
})
