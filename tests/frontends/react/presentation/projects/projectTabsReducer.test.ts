// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { describe, it } from 'vitest'
import { getAdjacentProjectTabIndex, initialProjectTabsViewState, projectTabsReducer } from '../../../../../src/frontends/react/src/presentation/projects/projectTabsReducer'
import { initialProjectRegistrationViewState } from '../../../../../src/frontends/react/src/presentation/projects/projectRegistrationReducer'

describe('projectTabsReducer', () => {
  it('名前を入力したプロジェクトの追加をキャンセルすると一覧に追加しません', () => {
    const opened = {
      ...initialProjectTabsViewState,
      registration: { projectName: 'プロジェクトA', isOpen: true },
    }

    const tested = projectTabsReducer(opened, { type: 'dialogCancelled' })

    tested.tabs.should.toStrictEqual([undefined])
  })

  it('登録操作でプロジェクトを一覧に追加し登録ダイアログの更新結果を反映します', () => {
    const named = {
      ...initialProjectTabsViewState,
      registration: { projectName: 'プロジェクトA', isOpen: true },
    }

    const tested = projectTabsReducer(named, { type: 'projectRegistered' })

    tested.should.toStrictEqual({
      tabs: [undefined, new Project('プロジェクトA')],
      registration: initialProjectRegistrationViewState,
    })
  })

  it('既にプロジェクトが登録済みなら次のプロジェクトを一覧の末尾へ追加します', () => {
    const named = {
      tabs: [undefined, new Project('プロジェクトA')] as const,
      registration: { projectName: 'プロジェクトB', isOpen: true },
    }

    const tested = projectTabsReducer(named, { type: 'projectRegistered' })

    tested.tabs.should.toStrictEqual([undefined, new Project('プロジェクトA'), new Project('プロジェクトB')])
  })
})

describe('getAdjacentProjectTabIndex', () => {
  /** 未指定の後ろに、三件の登録済みプロジェクトが並びます。 */
  const tabs = [undefined, new Project('プロジェクトA'), new Project('プロジェクトB'), new Project('プロジェクトC')] as const

  it.each([[0, 1], [2, 3], [3, 0]])('右隣を求めるとタブの位置 %i から %i に移動します', (index, expectedIndex) => {
    getAdjacentProjectTabIndex(tabs, index, 'next').should.equal(expectedIndex)
  })

  it.each([[2, 1], [0, 3]])('左隣を求めるとタブの位置 %i から %i に移動します', (index, expectedIndex) => {
    getAdjacentProjectTabIndex(tabs, index, 'previous').should.equal(expectedIndex)
  })

  it.each(['previous', 'next'] as const)('未指定タブだけのとき方向 %s では同じタブに留まります', direction => {
    getAdjacentProjectTabIndex(initialProjectTabsViewState.tabs, 0, direction).should.equal(0)
  })
})
