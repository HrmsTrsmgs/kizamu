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

    /** 初期状態に最初の入力を適用した後の、登録フォームの下書き。 */
    const tested = projectRegistrationReducer(initialProjectRegistrationViewState, { type: 'projectNameChanged', name: 'プロジェクトA' })

    tested.projectName.should.equal('プロジェクトA')
  })

  it('プロジェクトの追加を始めると、追加ダイアログが開きます', () => {
    initialProjectRegistrationViewState.isOpen.should.equal(false)

    /** 追加操作を受け取り、ダイアログを表示する状態に遷移した結果。 */
    const tested = projectRegistrationReducer(initialProjectRegistrationViewState, { type: 'dialogOpened' })

    tested.isOpen.should.equal(true)
  })

  describe('名前を入力した追加ダイアログが開いているとき', () => {
    /** 追加ダイアログを開き、プロジェクト名がすでに入力されている状態。 */
    let opened: typeof initialProjectRegistrationViewState

    beforeEach(() => {
      opened = { ...initialProjectRegistrationViewState, projectName: 'プロジェクトA', isOpen: true }
    })

    it('入力済みのプロジェクト名を変更すると、新しく入力した名前を保持します', () => {
      /** 入力済みの名前を別の値へ変更した後の状態。 */
      const tested = projectRegistrationReducer(opened, { type: 'projectNameChanged', name: 'プロジェクトB' })

      tested.projectName.should.equal('プロジェクトB')
    })

    it('プロジェクトの追加をキャンセルすると、追加ダイアログが閉じます', () => {
      /** 入力済みのダイアログをキャンセルした直後の表示状態。 */
      const tested = projectRegistrationReducer(opened, { type: 'dialogCancelled' })

      tested.isOpen.should.equal(false)
    })

    it('プロジェクトの追加をキャンセルして開き直すと、名前の入力欄は空です', () => {
      /** 下書きのあるダイアログをキャンセルして閉じた時点の状態。 */
      const cancelled = projectRegistrationReducer(opened, { type: 'dialogCancelled' })

      /** キャンセル後に開き直したフォーム。前の名前が残るかを確かめます。 */
      const tested = projectRegistrationReducer(cancelled, { type: 'dialogOpened' })

      tested.projectName.should.equal('')
    })

    it('入力したプロジェクトを登録すると、追加ダイアログが閉じます', () => {
      /** 登録成功を受け取り、開いていたダイアログを閉じた状態。 */
      const tested = projectRegistrationReducer(opened, { type: 'projectRegistered', project: new Project('プロジェクトA') })

      tested.isOpen.should.equal(false)
    })

    it('プロジェクトを登録して追加ダイアログを開き直すと、名前の入力欄は空です', () => {
      /** プロジェクトの登録が確定した直後の状態。 */
      const registered = projectRegistrationReducer(opened, { type: 'projectRegistered', project: new Project('プロジェクトA') })

      /** 登録後に新規入力として開き直したフォーム。 */
      const tested = projectRegistrationReducer(registered, { type: 'dialogOpened' })

      tested.projectName.should.equal('')
    })
  })
})
