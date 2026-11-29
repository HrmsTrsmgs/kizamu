// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it } from 'vitest'
import {
  initialProjectRegistrationViewState,
  projectRegistrationReducer,
} from '../../../../../src/frontends/react/src/presentation/projects/projectRegistrationReducer'

describe('projectRegistrationReducer', () => {
  it('入力したプロジェクト名を保持します', () => {
    initialProjectRegistrationViewState.projectName.should.equal('')

    const tested = projectRegistrationReducer(initialProjectRegistrationViewState, { type: 'projectNameChanged', name: 'プロジェクトA' })

    tested.projectName.should.equal('プロジェクトA')
  })

  it('プロジェクトの追加を始めると、追加ダイアログが開きます', () => {
    initialProjectRegistrationViewState.isOpen.should.equal(false)

    const tested = projectRegistrationReducer(initialProjectRegistrationViewState, { type: 'dialogOpened' })

    tested.isOpen.should.equal(true)
  })

  describe('名前を入力した追加ダイアログが開いているとき', () => {
    let opened: typeof initialProjectRegistrationViewState

    beforeEach(() => {
      opened = { ...initialProjectRegistrationViewState, projectName: 'プロジェクトA', isOpen: true }
    })

    it('入力済みのプロジェクト名を変更すると、新しく入力した名前を保持します', () => {
      const tested = projectRegistrationReducer(opened, { type: 'projectNameChanged', name: 'プロジェクトB' })

      tested.projectName.should.equal('プロジェクトB')
    })

    it('プロジェクトの追加をキャンセルすると、追加ダイアログが閉じます', () => {
      const tested = projectRegistrationReducer(opened, { type: 'dialogCancelled' })

      tested.isOpen.should.equal(false)
    })

    it('プロジェクトの追加をキャンセルして開き直すと、名前の入力欄は空です', () => {
      const cancelled = projectRegistrationReducer(opened, { type: 'dialogCancelled' })

      const tested = projectRegistrationReducer(cancelled, { type: 'dialogOpened' })

      tested.projectName.should.equal('')
    })

    it('入力したプロジェクトを登録すると、追加ダイアログが閉じます', () => {
      const tested = projectRegistrationReducer(opened, { type: 'projectRegistered', project: new Project('プロジェクトA') })

      tested.isOpen.should.equal(false)
    })

    it('プロジェクトを登録して追加ダイアログを開き直すと、名前の入力欄は空です', () => {
      const registered = projectRegistrationReducer(opened, { type: 'projectRegistered', project: new Project('プロジェクトA') })

      const tested = projectRegistrationReducer(registered, { type: 'dialogOpened' })

      tested.projectName.should.equal('')
    })
  })
})
