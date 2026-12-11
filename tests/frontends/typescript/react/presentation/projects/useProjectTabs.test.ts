import { act, renderHook, waitFor } from '@testing-library/react'
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it, vi } from 'vitest'
import { useProjectTabs } from '../../../../../../src/frontends/typescript/react/src/presentation/projects/useProjectTabs'
import { AuthenticationRequiredError } from '../../../../../../src/frontends/typescript/react/src/presentation/authentication/authenticationRequiredError'
import type { ProjectGateway } from '../../../../../../src/frontends/typescript/react/src/presentation/projects/projectGateway'
import { createProjectGatewayStub, createProjectGatewayStubWith } from '../../test/createProjectGatewayStub'

describe('useProjectTabs', () => {
  /** サーバーの一覧に含めるプロジェクト。 */
  let 調査: Project
  /** サーバーの一覧に含めるもう一件のプロジェクト。 */
  let 開発: Project
  /** サーバーが登録の結果として返すプロジェクト。 */
  let 登録結果: Project
  /** 選択操作の対象となる通常のプロジェクト。 */
  let プロジェクトA: Project

  beforeEach(() => {
    調査 = new Project('調査')
    開発 = new Project('開発')
    登録結果 = new Project('登録済み')
    プロジェクトA = new Project('プロジェクトA')
  })

  it('サーバーから取得したプロジェクトが順序どおり一覧に反映されます', async () => {
    /** サーバーの並び順をそのまま照合できるよう、名前の異なる二件を用意します。 */
    const 一覧 = [調査, 開発]
    /** 初回取得の結果が反映されるまで状態を観測するフックの結果。 */
    const { result: tested } = arrangeTabsWithProjects(一覧)

    await waitFor(() => tested.current.tabs.should.toStrictEqual([null, ...一覧]))
  })

  it('プロジェクト一覧の応答待ちに再描画されても要求は一度だけ送ります', async () => {
    /** 応答待ちに再描画し、最初の一覧要求の回数を確認するための操作と観測先。 */
    const { 再描画する, 応答を返す, 一覧を取得する } = arrangePendingProjectList()

    再描画する()
    await 応答を返す()

    一覧を取得する.should.have.callCount(1)
  })

  describe('入力中の名前と異なる登録結果を返す登録ダイアログ', () => {
    let tested: ReturnType<typeof arrangeNamedRegistration>['result']
    let registerProject: ReturnType<typeof arrangeNamedRegistration>['registerProject']

    beforeEach(() => {
      ;({ result: tested, registerProject } = arrangeNamedRegistration('プロジェクトA', 登録結果))
    })

    it('入力したプロジェクト名をサーバーへ送ります', async () => {
      await act(() => tested.current.registration.register())

      registerProject.should.have.been.calledOnceWith('プロジェクトA')
    })

    it('サーバーが登録したプロジェクトを一覧に追加します', async () => {
      await act(() => tested.current.registration.register())

      tested.current.tabs.should.toStrictEqual([null, 登録結果])
    })
  })

  it('初回一覧の応答を待つ間に登録したプロジェクトは同じIDの一覧応答が届いてもタブに一件だけ表示されます', async () => {
    /** 登録応答と初回一覧応答で同じプロジェクトに割り当てられた保存済みID。 */
    const 登録済みID = 'development'
    const { tested, 応答を返す } = arrangePendingListWithRegistrationId(登録済みID)

    act(() => {
      tested.current.registration.open()
      tested.current.registration.changeName('開発')
    })
    await act(() => tested.current.registration.register())
    await 応答を返す([new Project('開発', 登録済みID)])

    tested.current.tabs.filter(
      /** @param project タブに対応するプロジェクト。未指定タブの場合はnull。 */
      project => project?.id === 登録済みID).should.have.length(1)
  })

  function arrangePendingListWithRegistrationId(id: string) {
    return arrangePendingProjectList(createProjectGatewayStubWith({
      registerProject: async (name: string) => new Project(name, id),
    }))
  }

  it('登録の応答を待っている間に名前変更で再描画されても重ねて登録しません', async () => {
    /** 最初の登録を保留し、名前変更後の二度目の要求を試せるフック。 */
    const { 応答, gateway, result: tested } = arrangePendingRegistration()
    act(() => tested.current.registration.changeName('プロジェクトA'))
    act(() => { void tested.current.registration.register() })
    act(() => tested.current.registration.changeName('プロジェクトB'))

    await act(async () => {
      /** 再描画後にフックが公開した登録操作。 */
      const 二度目の登録 = tested.current.registration.register()
      応答.resolve(登録結果)
      await 二度目の登録
    })

    gateway.registerProject.should.have.been.calledOnceWith('プロジェクトA')
  })

  // 接続01: 送信時のダイアログIDをフックが結果へ付ける接続は、Reducerの契約を実装した後に確認します。接続01として選んだときに解除します。
  it.skip('先の登録が成功しても開き直した追加ダイアログと下書きを保って一覧に追加します', async () => {
    /** 先の登録を保留し、ダイアログを開き直した後に成功させるフック。 */
    const { 応答, result: tested } = arrangePendingRegistration()
    act(() => {
      tested.current.registration.open()
      tested.current.registration.changeName('プロジェクトA')
    })
    act(() => { void tested.current.registration.register() })
    act(() => tested.current.registration.cancel())
    act(() => {
      tested.current.registration.open()
      tested.current.registration.changeName('プロジェクトB')
    })

    await act(async () => 応答.resolve(登録結果))

    tested.current.tabs.should.toStrictEqual([null, 登録結果])
    tested.current.registration.should.include({ isOpen: true, projectName: 'プロジェクトB' })
  })

  // 接続02: フックが送信のたびにその時点のダイアログIDを付けることを確認します。接続02として選んだときに解除します。
  it.skip('追加ダイアログを閉じて開き直した後に送った登録が成功するとダイアログを閉じます', async () => {
    /** 追加ダイアログを開いているフック。 */
    const { result: tested } = arrangeOpenRegistration()
    act(() => tested.current.registration.cancel())
    act(() => {
      tested.current.registration.open()
      tested.current.registration.changeName('プロジェクトA')
    })

    await act(() => tested.current.registration.register())

    tested.current.registration.should.include({ isOpen: false })
  })

  // 接続03: フックが失敗にも送信時点のダイアログIDを付けることを確認します。接続03として選んだときに解除します。
  it.skip('追加ダイアログを閉じて開き直した後に送った登録が失敗すると失敗を表示します', async () => {
    /** 登録要求が通常の失敗になるフック。 */
    const { result: tested } = arrangeTabsWithFailedRegistration(new Error('登録失敗'))
    act(() => tested.current.registration.open())
    act(() => tested.current.registration.cancel())
    act(() => tested.current.registration.open())

    await act(() => tested.current.registration.register())

    tested.current.registration.should.include({ isRegistrationFailed: true })
  })

  it.each([
    {
      /** 通常失敗を起こす通信上の例外。 */
      error: new Error('登録失敗'),
      /** 通常失敗を画面に伝えるフラグ。 */
      flags: { isRegistrationFailed: true, isAuthenticationRequired: false }
    },
    {
      /** 認証失効を起こす通信上の例外。 */
      error: new AuthenticationRequiredError(),
      /** 再認証が必要なことを画面に伝えるフラグ。 */
      flags: { isRegistrationFailed: false, isAuthenticationRequired: true }
    },
  ])('登録の失敗を画面が読むエラー状態に反映します ($flags)', async ({ error, flags }) => {
    /** 登録要求が指定した例外で失敗するフック。 */
    const { result: tested } = arrangeTabsWithFailedRegistration(error)

    await act(() => tested.current.registration.register())

    tested.current.registration.should.include(flags)
  })

  it('登録応答待ちのフックを取り外しても新しいフックで登録できます', async () => {
    /** 旧フックの登録を保留し、次の登録は指定した結果を返すようにします。 */
    const { 応答, gateway, ...前のタブ } = arrangePendingRegistration(new Project('今の登録'))
    act(() => { void 前のタブ.result.current.registration.register() })
    前のタブ.unmount()

    /** 前の応答を待たずに表示した別のフック。 */
    const { result: tested } = arrangeProjectTabs(gateway)
    await act(() => tested.current.registration.register())
    await act(async () => 応答.resolve(new Project('前の登録')))

    tested.current.tabs.should.toStrictEqual([null, new Project('今の登録')])
  })

  it('新しいフックは前のフックの未登録の下書きを引き継ぎません', () => {
    /** 未登録の名前を入力して取り外す、最初のフック。 */
    const 前のタブ = arrangeNamedProjectTabs('下書き')
    前のタブ.result.current.registration.projectName.should.equal('下書き')
    前のタブ.unmount()

    /** 直前のフックとは独立した、新しい下書きの初期値を観測します。 */
    const { result: tested } = arrangeProjectTabs()

    tested.current.registration.projectName.should.equal('')
  })

  it('新しいフックは前のフックの登録済み一覧と選択を引き継ぎません', async () => {
    /** 登録済みの一覧と選択を準備してから取り外す、最初のフック。 */
    const 前のタブ = arrangeNamedProjectTabs('プロジェクトA')
    await act(() => 前のタブ.result.current.registration.register())
    前のタブ.result.current.tabs.should.toStrictEqual([null, new Project('プロジェクトA')])
    const 選択したプロジェクト = 前のタブ.result.current.tabs[1]
    act(() => 前のタブ.result.current.selectProject(選択したプロジェクト))
    前のタブ.result.current.should.have.property('selectedProject', 選択したプロジェクト)
    前のタブ.unmount()

    /** 前のフックを取り外した後、一覧とタブ選択の初期状態を確認します。 */
    const { result: tested } = arrangeProjectTabs()

    tested.current.tabs.should.deep.equal([null])
    tested.current.should.have.property('selectedProject', null)
  })

  it('プロジェクト選択の操作をReducerへ渡し選択結果をフックに反映します', () => {
    /** 選択操作をReducerに渡した後のフックの公開状態。 */
    const { result: tested } = arrangeProjectTabs()
    act(() => tested.current.selectProject(プロジェクトA))

    tested.current.should.have.property('selectedProject', プロジェクトA)
  })

  it('登録後のタブ一覧から未指定タブの次の位置を求めます', async () => {
    const { result: tested } = arrangeNamedProjectTabs('プロジェクトA')
    await act(() => tested.current.registration.register())

    tested.current.getAdjacentTabIndex(0, 'next').should.equal(1)
  })

  it('キャンセルの操作を呼ぶと登録ダイアログを閉じます', () => {
    /** キャンセル操作の前後に、登録ダイアログの表示状態を確認するフック。 */
    const { result: tested } = arrangeOpenRegistration()
    tested.current.registration.isOpen.should.equal(true)

    act(() => tested.current.registration.cancel())

    tested.current.registration.isOpen.should.equal(false)
  })

  /**
   * 初回一覧を保留したフックを表示し、再描画・応答の完了・タブ状態と取得回数の観測を個別に行えるようにします。
   * @param gateway 一覧取得を差し替える前のプロジェクト通信。
   */
  function arrangePendingProjectList(gateway = createProjectGatewayStub()) {
    /** 初回一覧を返すタイミングを呼び出し側から決めるための保留中の応答。 */
    const 応答 = Promise.withResolvers<readonly Project[]>()
    /** 一覧応答を保留し、その間に要求された回数を記録する取得処理。 */
    const 一覧を取得する = vi.fn(() => 応答.promise)
    /** 一覧だけを保留できるよう差し替えたプロジェクト通信。 */
    const 一覧だけを保留する通信 = {
      ...gateway,
      /** 現在の利用者のプロジェクト一覧を返すテスト用の取得処理。 */
      getProjects: 一覧を取得する
    }
    /** 一覧取得の途中で状態の観測と再描画を行うフックの結果。 */
    const { result: tested, rerender: 再描画する } = arrangeProjectTabs(一覧だけを保留する通信)
    /**
     * 一覧を返し、Reactへの状態反映まで待ちます。
     * @param 一覧 保留中の要求に返すプロジェクト一覧。
     */
    const 応答を返す = (一覧: readonly Project[] = []) => act(async () => 応答.resolve(一覧))
    return {
      /** 一覧取得と登録操作の完了後にタブ状態を観測するフックの結果。 */
      tested,
      /** サービスの変化を反映するためにフックを再描画する。 */
      再描画する,
      /** 保留していた一覧取得の Promise を完了させる。 */
      応答を返す,
      /** 一覧取得の呼び出しを観測し、ケースで指定した結果を返す。 */
      一覧を取得する
    }
  }

  /** 指定された一覧を返す接続先でタブのフックを描画します。 */
  function arrangeTabsWithProjects(projects: readonly Project[]) {
    return arrangeProjectTabs(createProjectGatewayStubWith({ getProjects: async () => projects }))
  }

  /** ダイアログを開き、名前を入力済みにしたフックを準備します。 */
  function arrangeNamedProjectTabs(name: string) {
    /** 登録ダイアログを開いたフック。 */
    const hook = arrangeProjectTabs()
    act(() => {
      hook.result.current.registration.open()
      hook.result.current.registration.changeName(name)
    })
    return hook
  }

  /** 指定名を入力済みで、登録時にサーバーが確定するプロジェクトを指定できます。 */
  function arrangeNamedRegistration(name: string, project: Project) {
    /** 指定済みの登録結果を返し、要求された入力名を観測する通信の代役。 */
    const registerProject = vi.fn(async () => project)
    /** 登録要求だけを差し替えた接続先。 */
    const gateway = createProjectGatewayStubWith({ registerProject })
    /** 名前を入力済みにして登録操作を待つフック。 */
    const hook = arrangeOpenRegistration(gateway)
    act(() => hook.result.current.registration.changeName(name))
    return { ...hook, registerProject }
  }

  /**
   * 最初の登録の応答を保留したフックと応答を用意します。
   * @param nextProject 次の登録を成功させる場合、その登録結果。省略時はすべての要求を同じ応答で保留します。
   */
  function arrangePendingRegistration(nextProject?: Project) {
    /** 最初の登録で返す保留中の応答。 */
    const 応答 = Promise.withResolvers<Project>()
    /** 登録の回数を観測し、必要に応じて二件目の結果を区別します。 */
    const registerProject = vi.fn<ProjectGateway['registerProject']>()
    if (nextProject) registerProject.mockReturnValueOnce(応答.promise).mockResolvedValueOnce(nextProject)
    else registerProject.mockReturnValue(応答.promise)
    /** 登録要求の応答を差し替えた接続先。 */
    const gateway = createProjectGatewayStubWith({ registerProject })
    return { 応答, gateway, ...arrangeProjectTabs(gateway) }
  }

  /** 登録要求で指定した障害が起きるフックを表示します。 */
  function arrangeTabsWithFailedRegistration(error: Error) {
    return arrangeProjectTabs(createProjectGatewayStubWith({ registerProject: vi.fn().mockRejectedValue(error) }))
  }

  /** 空の登録ダイアログを開いたフックを準備します。 */
  function arrangeOpenRegistration(gateway?: ProjectGateway) {
    /** 登録ダイアログを開くフック。 */
    const hook = arrangeProjectTabs(gateway)
    act(() => hook.result.current.registration.open())
    return hook
  }

  /** 指定の接続先か既定の正常な接続先でプロジェクトタブのフックを描画します。 */
  function arrangeProjectTabs(gateway: ProjectGateway = createProjectGatewayStub()) {
    return renderHook(() => useProjectTabs(gateway))
  }
})
