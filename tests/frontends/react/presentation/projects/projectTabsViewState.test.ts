// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it } from 'vitest'
import { initialProjectTabsViewState, projectTabsReducer } from '../../../../../src/frontends/react/src/presentation/projects/projectTabsViewState'

describe('projectTabsReducer', () => {
  it('入力したプロジェクト名を保持します', () => {
    initialProjectTabsViewState.projectName.should.equal('')

    const tested = projectTabsReducer(initialProjectTabsViewState, { type: 'projectNameChanged', name: 'プロジェクトA' })

    tested.projectName.should.equal('プロジェクトA')
  })

  it('プロジェクトの追加を始めると、追加ダイアログが開きます', () => {
    initialProjectTabsViewState.showProjectDialog.should.equal(false)

    const tested = projectTabsReducer(initialProjectTabsViewState, { type: 'dialogOpened' })

    tested.showProjectDialog.should.equal(true)
  })

  describe('追加ダイアログを開いたとき', () => {
    let opened: typeof initialProjectTabsViewState

    beforeEach(() => {
      opened = projectTabsReducer(initialProjectTabsViewState, { type: 'dialogOpened' })
    })

    it('追加をキャンセルするとダイアログを閉じます', () => {
      const tested = projectTabsReducer(opened, { type: 'dialogCancelled' })

      tested.showProjectDialog.should.equal(false)
    })

    it('プロジェクトの追加をキャンセルすると、登録済みの一覧は空のままです', () => {
      const tested = projectTabsReducer(opened, { type: 'dialogCancelled' })

      tested.projects.should.toStrictEqual([])
    })

    it('プロジェクトの追加をキャンセルして開き直すと、入力中の名前が残ります', () => {
      const named = projectTabsReducer(opened, { type: 'projectNameChanged', name: 'プロジェクトA' })
      const cancelled = projectTabsReducer(named, { type: 'dialogCancelled' })

      const reopened = projectTabsReducer(cancelled, { type: 'dialogOpened' })

      reopened.projectName.should.equal('プロジェクトA')
    })

    it('プロジェクトを登録して追加ダイアログを開き直すと、名前の入力欄は空です', () => {
      const named = projectTabsReducer(opened, { type: 'projectNameChanged', name: 'プロジェクトA' })

      const registered = projectTabsReducer(named, { type: 'projectRegistered' })
      const reopened = projectTabsReducer(registered, { type: 'dialogOpened' })

      reopened.projectName.should.equal('')
    })
  })

  it('入力したプロジェクトを登録すると追加ダイアログが閉じます', () => {
    const opened = { ...initialProjectTabsViewState, showProjectDialog: true, projectName: 'プロジェクトA' }

    const tested = projectTabsReducer(opened, { type: 'projectRegistered' })

    tested.showProjectDialog.should.equal(false)
  })

  describe('プロジェクトAを登録したとき', () => {
    let registered: typeof initialProjectTabsViewState

    beforeEach(() => {
      const named = { ...initialProjectTabsViewState, projectName: 'プロジェクトA' }
      registered = projectTabsReducer(named, { type: 'projectRegistered' })
    })

    it('二つのプロジェクトを順に登録すると、一覧に両方が登録順に並びます', () => {
      const next = projectTabsReducer(registered, { type: 'projectNameChanged', name: 'プロジェクトB' })

      const tested = projectTabsReducer(next, { type: 'projectRegistered' })

      tested.projects.should.toStrictEqual([new Project('プロジェクトA'), new Project('プロジェクトB')])
    })
  })
})
