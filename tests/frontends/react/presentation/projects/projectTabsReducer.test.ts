// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { describe, it } from 'vitest'
import { initialProjectTabsViewState, projectTabsReducer } from '../../../../../src/frontends/react/src/presentation/projects/projectTabsReducer'
import { initialProjectRegistrationViewState } from '../../../../../src/frontends/react/src/presentation/projects/projectRegistrationReducer'

describe('projectTabsReducer', () => {
  it('名前を入力したプロジェクトの追加をキャンセルすると一覧に追加しません', () => {
    const opened = {
      ...initialProjectTabsViewState,
      registration: { ...initialProjectRegistrationViewState, projectName: 'プロジェクトA', isOpen: true },
    }

    const tested = projectTabsReducer(opened, { type: 'dialogCancelled' })

    tested.projects.should.toStrictEqual([])
  })

  it('登録操作でプロジェクトを一覧に追加し登録ダイアログの更新結果を反映します', () => {
    const named = {
      ...initialProjectTabsViewState,
      registration: { ...initialProjectRegistrationViewState, projectName: 'プロジェクトA', isOpen: true },
    }

    const tested = projectTabsReducer(named, { type: 'projectRegistered', project: new Project('プロジェクトA') })

    tested.should.toStrictEqual({
      projects: [new Project('プロジェクトA')],
      isListUnconfirmed: false,
      registration: initialProjectRegistrationViewState,
    })
  })

  it('既にプロジェクトが登録済みなら次のプロジェクトを一覧の末尾へ追加します', () => {
    const named = {
      ...initialProjectTabsViewState,
      projects: [new Project('プロジェクトA')],
      registration: { ...initialProjectRegistrationViewState, projectName: 'プロジェクトB', isOpen: true },
    }

    const tested = projectTabsReducer(named, { type: 'projectRegistered', project: new Project('プロジェクトB') })

    tested.projects.should.toStrictEqual([new Project('プロジェクトA'), new Project('プロジェクトB')])
  })
})
