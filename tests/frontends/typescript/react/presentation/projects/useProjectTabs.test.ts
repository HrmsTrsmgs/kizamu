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

  describe('StrictModeで初回プロジェクト一覧を取得するとき', () => {
    /** 初回一覧の応答を制御し、要求回数と取得結果を観測するフック。 */
    let 初回一覧: ReturnType<typeof arrangePendingProjectList>

    beforeEach(() => {
      初回一覧 = arrangePendingProjectList(undefined, true)
    })

    // StrictModeプロジェクト一覧 01 StrictModeの初回一覧要求回数は未検証のため、Issue #72 でこの通信回数を検証するときに解除する。
    it.skip('初回プロジェクト一覧は一度だけ要求します', async () => {
      await 初回一覧.応答を返す()

      初回一覧.一覧を取得する.should.have.callCount(1)
    })

    // StrictModeプロジェクト一覧 02 StrictModeでの一覧反映は未検証のため、Issue #72 でこの取得結果を検証するときに解除する。
    it.skip('取得した保存済みプロジェクト一件をタブへ一度だけ反映します', async () => {
      /** 初回一覧に含まれる保存済みプロジェクト。 */
      const 保存済み = new Project('開発', 'development')
      await 初回一覧.応答を返す([保存済み])

      初回一覧.tested.current.tabs.should.toStrictEqual([null, 保存済み])
    })
  })

  describe('入力中の名前と異なる登録結果を返す登録ダイアログ', () => {
    /** 登録する名前と確定したプロジェクトが異なる条件で、タブの公開状態を観測するフックの結果。 */
    let tested: ReturnType<typeof arrangeNamedRegistration>['result']
    /** 登録操作で通信先に渡した名前を記録し、既定の登録結果を返す代役。 */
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

  /**
   * 初回一覧の到着を制御でき、登録結果に指定の保存済み識別子が設定される前提を用意します。
   * @param id 登録結果と後から返す一覧項目の対応を照合する識別子。
   * @returns タブの公開状態と一覧要求を観測し、保留応答を完了できる操作。
   */
  function arrangePendingListWithRegistrationId(id: string) {
    return arrangePendingProjectList(createProjectGatewayStubWith({
      /**
       * 登録した名前に共通の保存済み識別子を付けたプロジェクトを返します。
       * @param name 登録操作の入力として渡された名前。
       * @returns 確定した登録結果を返すPromise。
       */
      registerProject: async (name: string) => new Project(name, id),
    }))
  }

  describe('初回一覧の取得とプロジェクト登録が同じ描画周期に完了するとき', () => {
    /** 両方の応答を反映した後の再認証の要否を観測するフックの結果。 */
    let tested: ReturnType<typeof arrangeProjectTabs>['result']
    /** 保留中の一覧取得を認証切れで失敗させます。 */
    let 一覧の認証を拒否する: () => void
    /** 一覧の認証切れに対する登録の完了順と結果を指定する応答。 */
    let 登録応答: PromiseWithResolvers<Project>
    /** 登録結果の通知が完了するまで待つための登録操作。 */
    let 登録の完了: Promise<void>

    beforeEach(() => {
      /** 一覧と独立して登録の送信を観測し、応答を保留する接続先。 */
      const { 応答, gateway } = arrangePendingRegistrationGateway()
      登録応答 = 応答
      ;({ tested, 一覧の認証を拒否する } = arrangePendingProjectList(gateway))
      act(() => {
        tested.current.registration.open()
        tested.current.registration.changeName('プロジェクトA')
      })
      act(() => { 登録の完了 = tested.current.registration.register() })
      gateway.registerProject.should.have.been.calledOnceWith('プロジェクトA')
    })

    it('登録に成功した後に一覧取得で認証が切れると再認証が必要です', async () => {
      await act(async () => {
        登録応答.resolve(登録結果)
        一覧の認証を拒否する()
        await 登録の完了
      })

      tested.current.registration.isAuthenticationRequired.should.equal(true)
    })

    it('一覧取得で認証が切れた後に登録が成功しても再認証が必要です', async () => {
      await act(async () => {
        一覧の認証を拒否する()
        登録応答.resolve(登録結果)
        await 登録の完了
      })

      tested.current.registration.isAuthenticationRequired.should.equal(true)
    })

    it('登録が通常の失敗で終わった後に一覧取得で認証が切れると再認証が必要です', async () => {
      await act(async () => {
        登録応答.reject(new Error('登録失敗'))
        一覧の認証を拒否する()
        await 登録の完了
      })

      tested.current.registration.isAuthenticationRequired.should.equal(true)
    })

    it('一覧取得で認証が切れた後に登録が通常の失敗で終わっても再認証が必要です', async () => {
      await act(async () => {
        一覧の認証を拒否する()
        登録応答.reject(new Error('登録失敗'))
        await 登録の完了
      })

      tested.current.registration.isAuthenticationRequired.should.equal(true)
    })
  })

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

  it('先の登録が成功しても開き直した追加ダイアログと下書きを保って一覧に追加します', async () => {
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

  it('追加ダイアログを閉じて開き直した後に送った登録が成功するとダイアログを閉じます', async () => {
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

  it('追加ダイアログを閉じて開き直した後に送った登録が失敗すると失敗を表示します', async () => {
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
   * 初回一覧の到着時点を制御し、再描画前後のタブ状態と取得回数を観測できるフックを用意します。
   * @param gateway 一覧取得以外の操作に使用するプロジェクト通信。
   * @param reactStrictMode 再取り付けを含むStrictModeで描画する場合はtrue。
   * @returns タブの公開状態、再描画、初回一覧の完了操作と取得を観測するモック。
   */
  function arrangePendingProjectList(gateway = createProjectGatewayStub(), reactStrictMode = false) {
    /** 初回一覧を返すタイミングを呼び出し側から決めるための保留中の応答。 */
    const 応答 = Promise.withResolvers<readonly Project[]>()
    /** 一覧応答を保留し、その間に要求された回数を記録する取得処理。 */
    const 一覧を取得する = vi.fn(() => 応答.promise)
    /** 一覧応答の到着時点を制御できるプロジェクト通信。 */
    const 一覧だけを保留する通信 = {
      ...gateway,
      /** 現在の利用者のプロジェクト一覧を返すテスト用の取得処理。 */
      getProjects: 一覧を取得する
    }
    /** 一覧取得の途中で状態の観測と再描画を行うフックの結果。 */
    const { result: tested, rerender: 再描画する } = arrangeProjectTabs(一覧だけを保留する通信, reactStrictMode)
    /**
     * 一覧を返し、Reactへの状態反映まで待ちます。
     * @param 一覧 保留中の要求に返すプロジェクト一覧。
     * @returns 保留応答に伴うReactの更新が完了するまでの待機処理。
     */
    const 応答を返す = (一覧: readonly Project[] = []) => act(async () => 応答.resolve(一覧))
    return {
      /** 一覧取得と登録操作の完了後にタブ状態を観測するフックの結果。 */
      tested,
      /** サービスの変化を反映するためにフックを再描画する。 */
      再描画する,
      /** 保留していた一覧取得の Promise を完了させる。 */
      応答を返す,
      /** 保留中の一覧取得を認証切れで拒否します。Reactへの反映は呼び出し側のactで待ちます。 */
      一覧の認証を拒否する: () => 応答.reject(new AuthenticationRequiredError()),
      /** 一覧取得の呼び出しを観測し、ケースで指定した結果を返す。 */
      一覧を取得する
    }
  }

  /**
   * 指定の一覧が初回取得結果となるタブのフックを用意します。
   * @param projects 初回一覧取得で返すプロジェクトの順序付き一覧。
   * @returns 指定した一覧を取得するプロジェクトタブのフックの描画結果。
   */
  function arrangeTabsWithProjects(projects: readonly Project[]) {
    return arrangeProjectTabs(createProjectGatewayStubWith({ getProjects: async () => projects }))
  }

  /**
   * 登録ダイアログが開いており、指定された名前を入力済みのフックを用意します。
   * @param name ダイアログに入力済みの名前。
   * @returns 指定の名前を保持して登録を待つフックの描画結果。
   */
  function arrangeNamedProjectTabs(name: string) {
    /** 登録ダイアログを開いたフック。 */
    const hook = arrangeProjectTabs()
    act(() => {
      hook.result.current.registration.open()
      hook.result.current.registration.changeName(name)
    })
    return hook
  }

  /**
   * 指定名を入力済みで、登録時にサーバーが確定するプロジェクトを指定できます。
   * @param name 登録要求に使う入力名。
   * @param project サーバーが登録時に確定した結果として返すプロジェクト。
   * @returns 登録を待つフックの描画結果と、登録要求を観測する代役。
   */
  function arrangeNamedRegistration(name: string, project: Project) {
    /** 指定済みの登録結果を返し、要求された入力名を観測する通信の代役。 */
    const registerProject = vi.fn(async () => project)
    /** 指定のプロジェクトを登録結果として返す接続先。 */
    const gateway = createProjectGatewayStubWith({ registerProject })
    /** 名前を入力済みにして登録操作を待つフック。 */
    const hook = arrangeOpenRegistration(gateway)
    act(() => hook.result.current.registration.changeName(name))
    return { ...hook, registerProject }
  }

  /**
   * 最初の登録の応答を保留したフックと応答を用意します。
   * @param nextProject 次の登録を成功させる場合、その登録結果。省略時はすべての要求を同じ応答で保留します。
   * @returns 保留応答、登録の接続先と、登録前のフックの描画結果。
   */
  function arrangePendingRegistration(nextProject?: Project) {
    /** 最初の登録を保留する応答と接続先。 */
    const { 応答, gateway } = arrangePendingRegistrationGateway(nextProject)
    return { 応答, gateway, ...arrangeProjectTabs(gateway) }
  }

  /**
   * 登録要求を観測し、最初の登録の応答を保留する接続先を用意します。
   * @param nextProject 次の登録を成功させる場合、その登録結果。省略時はすべての要求を同じ応答で保留します。
   * @returns 保留応答と登録の接続先。
   */
  function arrangePendingRegistrationGateway(nextProject?: Project) {
    /** 最初の登録で返す保留中の応答。 */
    const 応答 = Promise.withResolvers<Project>()
    /** 登録の回数を観測し、必要に応じて二件目の結果を区別します。 */
    const registerProject = vi.fn<ProjectGateway['registerProject']>()
    if (nextProject) registerProject.mockReturnValueOnce(応答.promise).mockResolvedValueOnce(nextProject)
    else registerProject.mockReturnValue(応答.promise)
    /** 登録の応答時点と、必要に応じて後続の登録結果を制御できる接続先。 */
    const gateway = createProjectGatewayStubWith({ registerProject })
    return { 応答, gateway }
  }

  /**
   * 登録要求が指定の例外で失敗する条件のフックを用意します。
   * @param error 登録要求のたびに通知する例外。
   * @returns 登録の失敗を公開状態から観測するフックの描画結果。
   */
  function arrangeTabsWithFailedRegistration(error: Error) {
    return arrangeProjectTabs(createProjectGatewayStubWith({ registerProject: vi.fn().mockRejectedValue(error) }))
  }

  /**
   * 名前が未入力で登録ダイアログが開いている状態のフックを用意します。
   * @param gateway 登録操作に使用するプロジェクト通信。省略時は既定の正常な代役。
   * @returns 登録ダイアログを開いたフックの描画結果。
   */
  function arrangeOpenRegistration(gateway?: ProjectGateway) {
    /** 登録ダイアログを開くフック。 */
    const hook = arrangeProjectTabs(gateway)
    act(() => hook.result.current.registration.open())
    return hook
  }

  /**
   * 指定の接続先、または既定の正常応答を持つ接続先を利用するプロジェクトタブのフックを用意します。
   * @param gateway タブ一覧の取得と登録に使用する接続先。
   * @param reactStrictMode 再取り付けを含むStrictModeで描画する場合はtrue。
   * @returns プロジェクトタブの公開状態と操作を観測するフックの描画結果。
   */
  function arrangeProjectTabs(gateway: ProjectGateway = createProjectGatewayStub(), reactStrictMode = false) {
    return renderHook(() => useProjectTabs(gateway), { reactStrictMode })
  }
})
