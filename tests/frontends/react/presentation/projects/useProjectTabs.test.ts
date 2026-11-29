import { act, renderHook } from '@testing-library/react'
import { Project } from 'kizamu-domain-typescript'
import { describe, it } from 'vitest'
import { useProjectTabs } from '../../../../../src/frontends/react/src/presentation/projects/useProjectTabs'

describe('useProjectTabs', () => {
  it('新しいフックは前のフックの未登録の下書きを引き継ぎません', () => {
    const 前のタブ = renderHook(useProjectTabs)
    act(() => {
      前のタブ.result.current.registration.open()
      前のタブ.result.current.registration.changeName('下書き')
    })
    前のタブ.result.current.registration.projectName.should.equal('下書き')
    前のタブ.unmount()

    const { result: tested } = renderHook(useProjectTabs)

    tested.current.registration.projectName.should.equal('')
  })

  it('新しいフックは前のフックの登録済み一覧と選択を引き継ぎません', () => {
    const 前のタブ = renderHook(useProjectTabs)
    act(() => {
      前のタブ.result.current.registration.open()
      前のタブ.result.current.registration.changeName('プロジェクトA')
      前のタブ.result.current.registration.register()
    })
    前のタブ.result.current.projects.should.toStrictEqual([new Project('プロジェクトA')])
    const 選択したプロジェクト = 前のタブ.result.current.projects[0]
    act(() => 前のタブ.result.current.selectProject(選択したプロジェクト))
    前のタブ.result.current.should.have.property('selectedProject', 選択したプロジェクト)
    前のタブ.unmount()

    const { result: tested } = renderHook(useProjectTabs)

    tested.current.projects.should.deep.equal([])
    tested.current.should.have.property('selectedProject', undefined)
  })

  it('プロジェクト選択の操作で選択状態を更新し未指定を選ぶと選択を解除します', () => {
    const { result: tested } = renderHook(useProjectTabs)
    const 選ぶプロジェクト = new Project('プロジェクトA')

    act(() => tested.current.selectProject(選ぶプロジェクト))

    tested.current.should.have.property('selectedProject', 選ぶプロジェクト)

    act(() => tested.current.selectProject(undefined))

    tested.current.should.have.property('selectedProject', undefined)
  })

  it('キャンセルの操作を呼ぶと登録ダイアログを閉じます', () => {
    const { result: tested } = renderHook(useProjectTabs)
    act(() => tested.current.registration.open())
    tested.current.registration.isOpen.should.equal(true)

    act(() => tested.current.registration.cancel())

    tested.current.registration.isOpen.should.equal(false)
  })
})
