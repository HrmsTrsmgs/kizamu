// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it } from 'vitest'
import { initialProjectTabsViewState, projectTabsReducer } from '../../../../../src/frontends/react/src/presentation/projects/projectTabsReducer'
import { initialProjectRegistrationViewState } from '../../../../../src/frontends/react/src/presentation/projects/projectRegistrationReducer'

describe('projectTabsReducer', () => {
  it('プロジェクトの追加をキャンセルすると、登録済みの一覧は空のままです', () => {
    const opened = projectTabsReducer(initialProjectTabsViewState, { type: 'dialogOpened' })

    const tested = projectTabsReducer(opened, { type: 'dialogCancelled' })

    tested.projects.should.toStrictEqual([])
  })

  it('入力した名前でプロジェクトを登録すると、一覧に追加し追加ダイアログの下書きを破棄します', () => {
    const named = プロジェクトの名前を入力する(initialProjectTabsViewState, 'プロジェクトA')

    const tested = projectTabsReducer(named, { type: 'projectRegistered' })

    tested.should.toStrictEqual({
      projects: [new Project('プロジェクトA')],
      registration: initialProjectRegistrationViewState,
    })
  })

  describe('プロジェクトAを登録したとき', () => {
    let registered: typeof initialProjectTabsViewState

    beforeEach(() => {
      registered = projectTabsReducer(プロジェクトの名前を入力する(initialProjectTabsViewState, 'プロジェクトA'), { type: 'projectRegistered' })
    })

    it('二つのプロジェクトを順に登録すると、一覧に両方が登録順に並びます', () => {
      const next = プロジェクトの名前を入力する(registered, 'プロジェクトB')

      const tested = projectTabsReducer(next, { type: 'projectRegistered' })

      tested.projects.should.toStrictEqual([new Project('プロジェクトA'), new Project('プロジェクトB')])
    })

    it('次のプロジェクトの名前を入力中にログアウトすると、登録済みの一覧と下書きを破棄します', () => {
      const next = プロジェクトの名前を入力する(registered, 'プロジェクトB')

      const tested = projectTabsReducer(next, { type: 'signedOut' })

      tested.should.toStrictEqual(initialProjectTabsViewState)
    })
  })
})

function プロジェクトの名前を入力する(state: typeof initialProjectTabsViewState, name: string) {
  return projectTabsReducer(projectTabsReducer(state, { type: 'dialogOpened' }), { type: 'projectNameChanged', name })
}
