// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { describe, it } from 'vitest'
import { initialProjectTabsViewState, projectTabsReducer } from '../../../../../src/frontends/react/src/presentation/projects/projectTabsReducer'
import { initialProjectRegistrationViewState } from '../../../../../src/frontends/react/src/presentation/projects/projectRegistrationReducer'

describe('projectTabsReducer', () => {
  it('同名のプロジェクトがあっても選んだプロジェクトを保持します', () => {
    const 前のプロジェクト = new Project('プロジェクトA')
    const 選ぶプロジェクト = new Project('プロジェクトA')
    const state = { ...initialProjectTabsViewState, projects: [前のプロジェクト, 選ぶプロジェクト] }

    const tested = projectTabsReducer(state, { type: 'projectSelected', project: 選ぶプロジェクト })

    tested.should.have.property('selectedProject', 選ぶプロジェクト)
  })

  it('未指定を選ぶとプロジェクトの選択を解除します', () => {
    const state = { ...initialProjectTabsViewState, selectedProject: new Project('プロジェクトA') }

    const tested = projectTabsReducer(state, { type: 'projectSelected', project: null })

    tested.should.have.property('selectedProject', null)
  })

  it('別のプロジェクトを登録しても現在の選択を維持します', () => {
    const 選択中のプロジェクト = new Project('プロジェクトA')
    const state = {
      ...initialProjectTabsViewState,
      projects: [選択中のプロジェクト],
      selectedProject: 選択中のプロジェクト,
      registration: { ...initialProjectRegistrationViewState, projectName: 'プロジェクトB', isOpen: true },
    }

    const tested = projectTabsReducer(state, { type: 'projectRegistered', project: new Project('プロジェクトB') })

    tested.should.have.property('selectedProject', 選択中のプロジェクト)
  })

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
      selectedProject: null,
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
