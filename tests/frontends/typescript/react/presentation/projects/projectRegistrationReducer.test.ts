// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it } from 'vitest'
import {
  getProjectRegistrationView,
  initialProjectRegistrationState,
  projectRegistrationReducer,
} from '../../../../../../src/frontends/typescript/react/src/presentation/projects/projectRegistrationReducer'

describe('projectRegistrationReducer', () => {
  it('入力したプロジェクト名を保持します', () => {
    initialProjectRegistrationState.projectName.should.equal('')

    /** 初期状態に最初の入力を適用した後の、登録フォームの下書き。 */
    const tested = projectRegistrationReducer(initialProjectRegistrationState, { type: 'projectNameChanged', name: 'プロジェクトA' })

    tested.projectName.should.equal('プロジェクトA')
  })

  it('プロジェクトの追加を始めると、追加ダイアログが開きます', () => {
    initialProjectRegistrationState.isOpen.should.equal(false)

    /** 追加操作を受け取り、ダイアログを表示する状態に遷移した結果。 */
    const tested = projectRegistrationReducer(initialProjectRegistrationState, { type: 'dialogOpened' })

    tested.isOpen.should.equal(true)
  })

  describe('名前を入力した追加ダイアログが開いているとき', () => {
    /** 追加ダイアログを開き、プロジェクト名がすでに入力されている状態。 */
    let opened: typeof initialProjectRegistrationState
    /** 入力を完了したプロジェクトの通常の登録結果。 */
    let プロジェクトA: Project

    beforeEach(() => {
      プロジェクトA = new Project('プロジェクトA')
      opened = arrangeOpenedRegistration()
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
      const tested = projectRegistrationReducer(opened, { type: 'projectRegistered', project: プロジェクトA })

      tested.isOpen.should.equal(false)
    })

    it('プロジェクトを登録して追加ダイアログを開き直すと、名前の入力欄は空です', () => {
      /** プロジェクトの登録が確定した直後の状態。 */
      const registered = projectRegistrationReducer(opened, { type: 'projectRegistered', project: プロジェクトA })

      /** 登録後に新規入力として開き直したフォーム。 */
      const tested = projectRegistrationReducer(registered, { type: 'dialogOpened' })

      tested.projectName.should.equal('')
    })

    it('通常の登録失敗から認証切れへ切り替わると通常の失敗表示を解除します', () => {
      /** 通常の登録失敗を表示中のダイアログ。 */
      const failed = projectRegistrationReducer(opened, { type: 'projectRegistrationFailed' })

      getProjectRegistrationView(projectRegistrationReducer(failed, { type: 'projectAuthenticationRequired' })).should.include({
        isRegistrationFailed: false, isAuthenticationRequired: true
      })
    })

    it('認証切れの通知後に通常の登録失敗が届くと再認証の表示を解除します', () => {
      /** 認証切れが通知されたダイアログ。 */
      const failed = projectRegistrationReducer(opened, { type: 'projectAuthenticationRequired' })

      getProjectRegistrationView(projectRegistrationReducer(failed, { type: 'projectRegistrationFailed' })).should.include({
        isRegistrationFailed: true, isAuthenticationRequired: false
      })
    })
  })

  describe.each([
    {
      /** このケースの失敗種別。 */
      name: '通常の登録失敗',
      /** 通常の登録失敗を反映するイベント。 */
      action: { type: 'projectRegistrationFailed' },
      /** 通常の登録失敗後に表示するエラーの組。 */
      flags: { isRegistrationFailed: true, isAuthenticationRequired: false }
    },
    {
      /** このケースの失敗種別。 */
      name: '認証切れ',
      /** 認証失効を反映するイベント。 */
      action: { type: 'projectAuthenticationRequired' },
      /** 認証失効後に表示するエラーの組。 */
      flags: { isRegistrationFailed: false, isAuthenticationRequired: true }
    }
  ] as const)('$name のとき', ({ action, flags }) => {
    describe('名前を入力済みの開いているダイアログに失敗が届くとき', () => {
      /** 登録要求に失敗する前の、名前を入力済みで開いたダイアログの状態。 */
      let opened: typeof initialProjectRegistrationState

      beforeEach(() => {
        opened = arrangeOpenedRegistration()
      })

      it('失敗の種別に応じて表示するエラーを切り替えます', () => {
        getProjectRegistrationView(projectRegistrationReducer(opened, action)).should.include(flags)
      })

      it('入力済みの名前を保持します', () => {
        projectRegistrationReducer(opened, action).projectName.should.equal('プロジェクトA')
      })

      it('追加ダイアログは開いたままです', () => {
        projectRegistrationReducer(opened, action).isOpen.should.equal(true)
      })

      describe('登録に失敗済みのダイアログ', () => {
        /** 失敗を反映してエラーが表示されている入力済みのダイアログ。 */
        let failed: typeof initialProjectRegistrationState
        /** 失敗後に登録が確定したプロジェクト。 */
        let 登録済み: Project

        beforeEach(() => {
          failed = projectRegistrationReducer(opened, action)
          登録済み = new Project('登録済み')
        })

        it('名前を変更してもエラーの種別を保持します', () => {
          getProjectRegistrationView(projectRegistrationReducer(failed, { type: 'projectNameChanged', name: 'プロジェクトB' })).should.include(flags)
        })

        it('キャンセルするとエラー表示を解除します', () => {
          getProjectRegistrationView(projectRegistrationReducer(failed, { type: 'dialogCancelled' })).should.include({
            isRegistrationFailed: false, isAuthenticationRequired: false
          })
        })

        it('登録に成功するとエラー表示を解除します', () => {
          getProjectRegistrationView(projectRegistrationReducer(failed, { type: 'projectRegistered', project: 登録済み })).should.include({
            isRegistrationFailed: false, isAuthenticationRequired: false
          })
        })
      })
    })

    describe('閉じたダイアログに失敗が届くとき', () => {
      it('失敗が届いても追加ダイアログは閉じたままです', () => {
        projectRegistrationReducer(initialProjectRegistrationState, action).isOpen.should.equal(false)
      })

      describe('失敗が届いた閉じたダイアログ', () => {
        /** ダイアログを閉じたまま登録の失敗種別を反映した状態。 */
        let failed: typeof initialProjectRegistrationState

        beforeEach(() => {
          failed = projectRegistrationReducer(initialProjectRegistrationState, action)
        })

        it('ダイアログを開くと失敗種別を保持します', () => {
          const tested = projectRegistrationReducer(failed, { type: 'dialogOpened' })

          getProjectRegistrationView(tested).should.include({ ...flags, isOpen: true })
        })
      })
    })
  })

  /**
   * 名前が入力済みで、追加ダイアログが開いている状態を用意します。
   * @returns プロジェクト名の下書きを持ち、開いているダイアログの状態。
   */
  function arrangeOpenedRegistration() {
    return { ...initialProjectRegistrationState, projectName: 'プロジェクトA', isOpen: true }
  }
})
