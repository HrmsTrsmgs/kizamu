// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { AuthenticationRequiredError } from '../../../../../src/frontends/react/src/presentation/authentication/authenticationRequiredError'
import type { ProjectGateway } from '../../../../../src/frontends/react/src/presentation/projects/projectGateway'
import { createProjectRegistrationOperation } from '../../../../../src/frontends/react/src/presentation/projects/projectRegistrationOperation'
import type { ProjectRegistrationResult } from '../../../../../src/frontends/react/src/presentation/projects/projectRegistrationReducer'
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

  beforeEach(() => {
    tested = createProjectRegistrationOperation()
    registerProject = vi.fn<ProjectGateway['registerProject']>()
    gateway = { ...createProjectGatewayStub(), registerProject }
    notify = vi.fn()
  })

  it('指定したプロジェクト名で登録を要求します', async () => {
    registerProject.mockResolvedValueOnce(new Project('登録済み'))

    await tested('プロジェクトA', gateway, notify)

    registerProject.should.have.been.calledOnceWith('プロジェクトA')
  })

  it('登録に成功するとサーバーから受け取ったプロジェクトを通知します', async () => {
    /** 入力とは異なり、サーバーで確定した名前と識別子を持つ登録結果。 */
    const 登録結果 = new Project('登録済み', 'project-id')
    registerProject.mockResolvedValueOnce(登録結果)

    await tested('プロジェクトA', gateway, notify)

    notify.should.have.been.calledOnceWith({ type: 'projectRegistered', project: 登録結果 })
  })

  it('登録の応答を待っている間は別の名前でも重ねて登録しません', async () => {
    /** 最初の登録を保留し、次の操作まで応答を制御する。 */
    const 応答 = Promise.withResolvers<Project>()
    registerProject.mockReturnValue(応答.promise)

    /** 先に要求した登録と、その応答を待っている間に実行する二度目の登録。 */
    const 最初の登録 = tested('プロジェクトA', gateway, notify)
    /** 最初の登録が返る前に試す重複登録。 */
    const 二度目の登録 = tested('プロジェクトB', gateway, notify)
    応答.resolve(new Project('登録済み'))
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
    it('失敗の種別を通知します', async () => {
      registerProject.mockRejectedValueOnce(error)

      await tested('プロジェクトA', gateway, notify)

      notify.should.have.been.calledOnceWith({ type: expected })
    })

    it('失敗の後に再び登録できます', async () => {
      /** 再試行の応答として返す登録結果。 */
      const 登録結果 = new Project('登録済み')
      registerProject.mockRejectedValueOnce(error).mockResolvedValueOnce(登録結果)
      await tested('プロジェクトA', gateway, notify)

      await tested('プロジェクトB', gateway, notify)

      registerProject.mock.calls.should.toStrictEqual([['プロジェクトA'], ['プロジェクトB']])
      notify.should.have.been.lastCalledWith({ type: 'projectRegistered', project: 登録結果 })
    })
  })

  it('登録に成功した後も次のプロジェクトを登録できます', async () => {
    /** 続く二つの登録で確定する別のプロジェクト。 */
    const 二件目 = new Project('登録済みB')
    registerProject.mockResolvedValueOnce(new Project('登録済みA')).mockResolvedValueOnce(二件目)
    await tested('プロジェクトA', gateway, notify)

    await tested('プロジェクトB', gateway, notify)

    registerProject.mock.calls.should.toStrictEqual([['プロジェクトA'], ['プロジェクトB']])
    notify.should.have.been.lastCalledWith({ type: 'projectRegistered', project: 二件目 })
  })
})
