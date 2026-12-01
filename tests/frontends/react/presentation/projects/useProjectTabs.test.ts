import { act, renderHook, waitFor } from '@testing-library/react'
import { Project } from 'kizamu-domain-typescript'
import { describe, it, vi } from 'vitest'
import { useProjectTabs } from '../../../../../src/frontends/react/src/presentation/projects/useProjectTabs'
import { AuthenticationRequiredError } from '../../../../../src/frontends/react/src/presentation/authentication/authenticationRequiredError'
import { createProjectGatewayStub } from '../../test/createProjectGatewayStub'
import { deferred } from '../../test/deferred'

describe('useProjectTabs', () => {
  it('サーバーから取得したプロジェクトが順序どおり一覧に反映されます', async () => {
    const 一覧 = [new Project('調査'), new Project('開発')]
    const gateway = { ...createProjectGatewayStub(), getProjects: async () => 一覧 }

    const { result: tested } = renderHook(() => useProjectTabs(gateway))

    await waitFor(() => tested.current.projects.should.toStrictEqual(一覧))
  })

  function 一覧の応答を保留した状態で表示する() {
    const 応答 = deferred<readonly Project[]>()
    const 一覧を取得する = vi.fn(() => 応答.promise)
    const gateway = { ...createProjectGatewayStub(), getProjects: 一覧を取得する }
    const { rerender: 再描画する } = renderHook(() => useProjectTabs(gateway))
    const 応答を返す = () => act(async () => 応答.resolve([]))
    return { 再描画する, 応答を返す, 一覧を取得する }
  }

  it('プロジェクト一覧の応答待ちに再描画されても要求は一度だけ送ります', async () => {
    const { 再描画する, 応答を返す, 一覧を取得する } = 一覧の応答を保留した状態で表示する()

    再描画する()
    await 応答を返す()

    一覧を取得する.should.have.callCount(1)
  })

  it('サーバーが登録したプロジェクトを一覧に追加します', async () => {
    const 登録結果 = new Project('登録済み')
    const gateway = { ...createProjectGatewayStub(), registerProject: vi.fn(async () => 登録結果) }
    const { result: tested } = renderHook(() => useProjectTabs(gateway))
    act(() => tested.current.registration.open())
    act(() => tested.current.registration.changeName('プロジェクトA'))

    await act(() => tested.current.registration.register())

    gateway.registerProject.should.have.been.calledOnceWith('プロジェクトA')
    tested.current.projects.should.toStrictEqual([登録結果])
  })

  it('登録の応答を待っている間は重ねて登録しません', async () => {
    const 応答 = deferred<Project>()
    const gateway = { ...createProjectGatewayStub(), registerProject: vi.fn(() => 応答.promise) }
    const { result: tested } = renderHook(() => useProjectTabs(gateway))

    await act(async () => {
      const 最初の登録 = tested.current.registration.register()
      const 二度目の登録 = tested.current.registration.register()
      応答.resolve(new Project('プロジェクトA'))
      await Promise.all([最初の登録, 二度目の登録])
    })

    gateway.registerProject.should.have.callCount(1)
  })

  it('登録の失敗後は再度登録できます', async () => {
    const gateway = { ...createProjectGatewayStub(), registerProject: vi.fn().mockRejectedValueOnce(new Error()).mockResolvedValueOnce(new Project('プロジェクトA')) }
    const { result: tested } = renderHook(() => useProjectTabs(gateway))
    await act(() => tested.current.registration.register())

    await act(() => tested.current.registration.register())

    tested.current.projects.should.toStrictEqual([new Project('プロジェクトA')])
  })

  describe('登録に失敗したとき', () => {
    function 登録に失敗する追加ダイアログを開く(error = new Error('登録失敗')) {
      const gateway = { ...createProjectGatewayStub(), registerProject: vi.fn().mockRejectedValue(error) }
      const { result: tested } = renderHook(() => useProjectTabs(gateway))
      act(() => {
        tested.current.registration.open()
        tested.current.registration.changeName('プロジェクトA')
      })
      return tested
    }

    it('認証を確認できないと再認証が必要になります', async () => {
      const tested = 登録に失敗する追加ダイアログを開く(new AuthenticationRequiredError())

      await act(() => tested.current.registration.register())

      tested.current.registration.isAuthenticationRequired.should.equal(true)
    })

    it('認証切れは通常の登録失敗として扱いません', async () => {
      const tested = 登録に失敗する追加ダイアログを開く(new AuthenticationRequiredError())

      await act(() => tested.current.registration.register())

      tested.current.registration.isRegistrationFailed.should.equal(false)
    })

    it('入力した名前を保持します', async () => {
      const tested = 登録に失敗する追加ダイアログを開く()

      await act(() => tested.current.registration.register())

      tested.current.registration.projectName.should.equal('プロジェクトA')
    })

    it('追加ダイアログが開いたままになります', async () => {
      const tested = 登録に失敗する追加ダイアログを開く()

      await act(() => tested.current.registration.register())

      tested.current.registration.isOpen.should.equal(true)
    })

    it('失敗状態になります', async () => {
      const tested = 登録に失敗する追加ダイアログを開く()

      await act(() => tested.current.registration.register())

      tested.current.registration.isRegistrationFailed.should.equal(true)
    })

    it('一覧にプロジェクトを追加しません', async () => {
      const tested = 登録に失敗する追加ダイアログを開く()

      await act(() => tested.current.registration.register())

      tested.current.projects.should.toStrictEqual([])
    })
  })
  it('新しいフックは前のフックの未登録の下書きを引き継ぎません', () => {
    const 前のタブ = renderHook(() => useProjectTabs(createProjectGatewayStub()))
    act(() => {
      前のタブ.result.current.registration.open()
      前のタブ.result.current.registration.changeName('下書き')
    })
    前のタブ.result.current.registration.projectName.should.equal('下書き')
    前のタブ.unmount()

    const { result: tested } = renderHook(() => useProjectTabs(createProjectGatewayStub()))

    tested.current.registration.projectName.should.equal('')
  })

  it('新しいフックは前のフックの登録済み一覧と選択を引き継ぎません', async () => {
    const 前のタブ = renderHook(() => useProjectTabs(createProjectGatewayStub()))
    act(() => {
      前のタブ.result.current.registration.open()
      前のタブ.result.current.registration.changeName('プロジェクトA')
    })
    await act(() => 前のタブ.result.current.registration.register())
    前のタブ.result.current.projects.should.toStrictEqual([new Project('プロジェクトA')])
    const 選択したプロジェクト = 前のタブ.result.current.projects[0]
    act(() => 前のタブ.result.current.selectProject(選択したプロジェクト))
    前のタブ.result.current.should.have.property('selectedProject', 選択したプロジェクト)
    前のタブ.unmount()

    const { result: tested } = renderHook(() => useProjectTabs(createProjectGatewayStub()))

    tested.current.projects.should.deep.equal([])
    tested.current.should.have.property('selectedProject', undefined)
  })

  it('プロジェクト選択の操作で選択状態を更新し未指定を選ぶと選択を解除します', () => {
    const { result: tested } = renderHook(() => useProjectTabs(createProjectGatewayStub()))
    const 選ぶプロジェクト = new Project('プロジェクトA')

    act(() => tested.current.selectProject(選ぶプロジェクト))

    tested.current.should.have.property('selectedProject', 選ぶプロジェクト)

    act(() => tested.current.selectProject(undefined))

    tested.current.should.have.property('selectedProject', undefined)
  })

  it('キャンセルの操作を呼ぶと登録ダイアログを閉じます', () => {
    const { result: tested } = renderHook(() => useProjectTabs(createProjectGatewayStub()))
    act(() => tested.current.registration.open())
    tested.current.registration.isOpen.should.equal(true)

    act(() => tested.current.registration.cancel())

    tested.current.registration.isOpen.should.equal(false)
  })
})
