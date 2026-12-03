import { act, renderHook, waitFor } from '@testing-library/react'
import { Project } from 'kizamu-domain-typescript'
import { describe, it, vi } from 'vitest'
import { useProjectTabs } from '../../../../../src/frontends/react/src/presentation/projects/useProjectTabs'
import { AuthenticationRequiredError } from '../../../../../src/frontends/react/src/presentation/authentication/authenticationRequiredError'
import { createProjectGatewayStub } from '../../test/createProjectGatewayStub'

describe('useProjectTabs', () => {
  it('サーバーから取得したプロジェクトが順序どおり一覧に反映されます', async () => {
    /** サーバーの並び順をそのまま照合できるよう、名前の異なる二件を用意します。 */
    const 一覧 = [new Project('調査'), new Project('開発')]
    /** 指定の順序で二件の一覧を返す通信の代役。 */
    const gateway = {
      ...createProjectGatewayStub(),
      /** 現在の利用者のプロジェクト一覧を返すテスト用の取得処理。 */
      getProjects: async () => 一覧
    }

    /** 初回取得の結果が反映されるまで状態を観測するフックの結果。 */
    const { result: tested } = renderHook(() => useProjectTabs(gateway))

    await waitFor(() => tested.current.tabs.should.toStrictEqual([null, ...一覧]))
  })

  /**
   * 初回一覧を保留したフックを表示し、再描画・応答の完了・タブ状態と取得回数の観測を個別に行えるようにします。
   * @param gateway 一覧取得を差し替える前のプロジェクト通信。
   */
  function 一覧の応答を保留した状態で表示する(gateway = createProjectGatewayStub()) {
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
    const { result: tested, rerender: 再描画する } = renderHook(() => useProjectTabs(一覧だけを保留する通信))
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

  it('プロジェクト一覧の応答待ちに再描画されても要求は一度だけ送ります', async () => {
    /** 応答待ちに再描画し、最初の一覧要求の回数を確認するための操作と観測先。 */
    const { 再描画する, 応答を返す, 一覧を取得する } = 一覧の応答を保留した状態で表示する()

    再描画する()
    await 応答を返す()

    一覧を取得する.should.have.callCount(1)
  })

  it('サーバーが登録したプロジェクトを一覧に追加します', async () => {
    /** 入力名とは区別して、サーバーが返した値を一覧に採用したか照合するプロジェクト。 */
    const 登録結果 = new Project('登録済み')
    /** 指定の登録結果を返し、通信へ渡した入力名も記録する代役。 */
    const gateway = {
      ...createProjectGatewayStub(),
      /** プロジェクト登録の成功・保留・失敗を再現する処理。 */
      registerProject: vi.fn(async () => 登録結果)
    }
    /** フォーム入力・登録・応答後の一覧を通して参照するタブ状態。 */
    const { result: tested } = renderHook(() => useProjectTabs(gateway))
    act(() => tested.current.registration.open())
    act(() => tested.current.registration.changeName('プロジェクトA'))

    await act(() => tested.current.registration.register())

    gateway.registerProject.should.have.been.calledOnceWith('プロジェクトA')
    tested.current.tabs.should.toStrictEqual([null, 登録結果])
  })

  it('初回一覧の応答を待つ間に登録したプロジェクトは同じIDの一覧応答が届いてもタブに一件だけ表示されます', async () => {
    /** 登録応答と初回一覧応答で同じプロジェクトに割り当てられた保存済みID。 */
    const 登録済みID = 'development'
    /** 登録したプロジェクトに保存済みIDを付けて返す通信の代役。 */
    const gateway = {
      ...createProjectGatewayStub(),
      /** 指定されたプロジェクト名を保存して返します。 */
      registerProject: async (name: string) => new Project(name, 登録済みID)
    }
    /** 初回一覧の到着とタブの状態を確認するための操作と観測先。 */
    const { tested, 応答を返す } = 一覧の応答を保留した状態で表示する(gateway)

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

  it('登録の応答を待っている間は重ねて登録しません', async () => {
    /** 最初の登録を保留し、完了前の二度目の登録を試すための応答。 */
    const 応答 = Promise.withResolvers<Project>()
    /** 登録の回数を記録し、その完了をテスト側で決定できるゲートウェイ。 */
    const gateway = {
      ...createProjectGatewayStub(),
      /** プロジェクト登録の成功・保留・失敗を再現する処理。 */
      registerProject: vi.fn(() => 応答.promise)
    }
    /** 同じ登録操作を応答待ちに繰り返すためのフックの結果。 */
    const { result: tested } = renderHook(() => useProjectTabs(gateway))

    await act(async () => {
      /** まだサーバーから返答のない最初の登録要求。 */
      const 最初の登録 = tested.current.registration.register()
      /** 最初の応答より前に行った追加の登録操作。両方の完了後に通信回数を確認します。 */
      const 二度目の登録 = tested.current.registration.register()
      応答.resolve(new Project('プロジェクトA'))
      await Promise.all([最初の登録, 二度目の登録])
    })

    gateway.registerProject.should.have.callCount(1)
  })

  it('登録の失敗後は再度登録できます', async () => {
    /** 初回だけ失敗し、次の要求で成功する登録先。 */
    const gateway = {
      ...createProjectGatewayStub(),
      /** プロジェクト登録の成功・保留・失敗を再現する処理。 */
      registerProject: vi.fn().mockRejectedValueOnce(new Error()).mockResolvedValueOnce(new Project('プロジェクトA'))
    }
    /** 登録に失敗した同じフックで再試行し、成功後の一覧を確かめます。 */
    const { result: tested } = renderHook(() => useProjectTabs(gateway))
    await act(() => tested.current.registration.register())

    await act(() => tested.current.registration.register())

    tested.current.tabs.should.toStrictEqual([null, new Project('プロジェクトA')])
  })

  describe('登録に失敗したとき', () => {
    /**
     * 指定した例外を返す登録先でフォームを開き、名前を入力した状態まで準備します。
     * @param error プロジェクト操作が失敗したときに受け取る例外。
     */
    function 登録に失敗する追加ダイアログを開く(error = new Error('登録失敗')) {
      /** 登録要求で与えられた例外を返し、その他の操作は既定どおりの通信。 */
      const gateway = {
        ...createProjectGatewayStub(),
        /** プロジェクト登録の成功・保留・失敗を再現する処理。 */
        registerProject: vi.fn().mockRejectedValue(error)
      }
      /** 入力した名前と登録失敗後の状態を同じフォームで観測するフックの結果。 */
      const { result: tested } = renderHook(() => useProjectTabs(gateway))
      act(() => {
        tested.current.registration.open()
        tested.current.registration.changeName('プロジェクトA')
      })
      return tested
    }

    it('認証を確認できないと再認証が必要になります', async () => {
      /** 資格情報が失効した登録要求の後、再認証を案内する状態を調べるフォーム。 */
      const tested = 登録に失敗する追加ダイアログを開く(new AuthenticationRequiredError())

      await act(() => tested.current.registration.register())

      tested.current.registration.isAuthenticationRequired.should.equal(true)
    })

    it('認証切れは通常の登録失敗として扱いません', async () => {
      /** 認証切れと通常の登録失敗が区別されるかを確認するフォーム。 */
      const tested = 登録に失敗する追加ダイアログを開く(new AuthenticationRequiredError())

      await act(() => tested.current.registration.register())

      tested.current.registration.isRegistrationFailed.should.equal(false)
    })

    it('入力した名前を保持します', async () => {
      /** 通信失敗後に再入力できるよう、名前が保持されるかを確認するフォーム。 */
      const tested = 登録に失敗する追加ダイアログを開く()

      await act(() => tested.current.registration.register())

      tested.current.registration.projectName.should.equal('プロジェクトA')
    })

    it('追加ダイアログが開いたままになります', async () => {
      /** 登録失敗後も利用者が操作を続けられるよう、表示状態を確認するフォーム。 */
      const tested = 登録に失敗する追加ダイアログを開く()

      await act(() => tested.current.registration.register())

      tested.current.registration.isOpen.should.equal(true)
    })

    it('失敗状態になります', async () => {
      /** 登録操作の失敗を利用者に示す状態を調べるフォーム。 */
      const tested = 登録に失敗する追加ダイアログを開く()

      await act(() => tested.current.registration.register())

      tested.current.registration.isRegistrationFailed.should.equal(true)
    })

    it('一覧にプロジェクトを追加しません', async () => {
      /** 保存できなかったプロジェクトがタブ一覧に加わらないかを調べるフォーム。 */
      const tested = 登録に失敗する追加ダイアログを開く()

      await act(() => tested.current.registration.register())

      tested.current.tabs.should.toStrictEqual([null])
    })
  })
  it('新しいフックは前のフックの未登録の下書きを引き継ぎません', () => {
    /** 未登録の名前を入力して取り外す、最初のフック。 */
    const 前のタブ = renderHook(() => useProjectTabs(createProjectGatewayStub()))
    act(() => {
      前のタブ.result.current.registration.open()
      前のタブ.result.current.registration.changeName('下書き')
    })
    前のタブ.result.current.registration.projectName.should.equal('下書き')
    前のタブ.unmount()

    /** 直前のフックとは独立した、新しい下書きの初期値を観測します。 */
    const { result: tested } = renderHook(() => useProjectTabs(createProjectGatewayStub()))

    tested.current.registration.projectName.should.equal('')
  })

  it('新しいフックは前のフックの登録済み一覧と選択を引き継ぎません', async () => {
    /** 登録済みの一覧と選択を準備してから取り外す、最初のフック。 */
    const 前のタブ = renderHook(() => useProjectTabs(createProjectGatewayStub()))
    act(() => {
      前のタブ.result.current.registration.open()
      前のタブ.result.current.registration.changeName('プロジェクトA')
    })
    await act(() => 前のタブ.result.current.registration.register())
    前のタブ.result.current.tabs.should.toStrictEqual([null, new Project('プロジェクトA')])
    const 選択したプロジェクト = 前のタブ.result.current.tabs[1]
    act(() => 前のタブ.result.current.selectProject(選択したプロジェクト))
    前のタブ.result.current.should.have.property('selectedProject', 選択したプロジェクト)
    前のタブ.unmount()

    /** 前のフックを取り外した後、一覧とタブ選択の初期状態を確認します。 */
    const { result: tested } = renderHook(() => useProjectTabs(createProjectGatewayStub()))

    tested.current.tabs.should.deep.equal([null])
    tested.current.should.have.property('selectedProject', null)
  })

  it('プロジェクト選択の操作をReducerへ渡し選択結果をフックに反映します', () => {
    /** 選択操作をReducerに渡した後のフックの公開状態。 */
    const { result: tested } = renderHook(() => useProjectTabs(createProjectGatewayStub()))
    /** 選択操作へ渡し、選択結果を参照で照合するプロジェクト。 */
    const 選ぶプロジェクト = new Project('プロジェクトA')

    act(() => tested.current.selectProject(選ぶプロジェクト))

    tested.current.should.have.property('selectedProject', 選ぶプロジェクト)
  })

  it('登録後のタブ一覧から未指定タブの次の位置を求めます', async () => {
    const { result: tested } = renderHook(() => useProjectTabs(createProjectGatewayStub()))
    act(() => {
      tested.current.registration.open()
      tested.current.registration.changeName('プロジェクトA')
    })
    await act(() => tested.current.registration.register())

    tested.current.getAdjacentTabIndex(0, 'next').should.equal(1)
  })

  it('キャンセルの操作を呼ぶと登録ダイアログを閉じます', () => {
    /** キャンセル操作の前後に、登録ダイアログの表示状態を確認するフック。 */
    const { result: tested } = renderHook(() => useProjectTabs(createProjectGatewayStub()))
    act(() => tested.current.registration.open())
    tested.current.registration.isOpen.should.equal(true)

    act(() => tested.current.registration.cancel())

    tested.current.registration.isOpen.should.equal(false)
  })
})
