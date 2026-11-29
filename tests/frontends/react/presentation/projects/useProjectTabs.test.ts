import { act, renderHook } from '@testing-library/react'
import { Project } from 'kizamu-domain-typescript'
import { describe, it, vi } from 'vitest'
import { useProjectTabs } from '../../../../../src/frontends/react/src/presentation/projects/useProjectTabs'
import { createProjectGatewayStub } from '../../test/createProjectGatewayStub'

describe('useProjectTabs', () => {
  it('サーバーが登録したプロジェクトを一覧に追加します', async () => {
    const 登録結果 = new Project('登録済み')
    const gateway = { registerProject: vi.fn(async () => 登録結果) }
    const { result: tested } = renderHook(() => useProjectTabs(gateway))
    act(() => tested.current.registration.open())
    act(() => tested.current.registration.changeName('プロジェクトA'))

    await act(() => tested.current.registration.register())

    gateway.registerProject.should.have.been.calledOnceWith('プロジェクトA')
    tested.current.projects.should.toStrictEqual([登録結果])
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
