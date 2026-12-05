// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it } from 'vitest'
import { initialProjectTabsViewState, projectTabsReducer } from '../../../../../../src/frontends/typescript/react/src/presentation/projects/projectTabsReducer'
import { initialProjectRegistrationState } from '../../../../../../src/frontends/typescript/react/src/presentation/projects/projectRegistrationReducer'

describe('projectTabsReducer', () => {
  /** 一覧や選択の前提となるプロジェクト。 */
  let プロジェクトA: Project
  /** 既存のプロジェクトとは別に登録するプロジェクト。 */
  let プロジェクトB: Project
  /** 一覧応答に含めるプロジェクト。 */
  let 開発: Project
  /** 一覧応答に含めるもう一件のプロジェクト。 */
  let 調査: Project
  /** 一覧の応答を待っている間に登録されたプロジェクト。 */
  let 登録済み: Project

  beforeEach(() => {
    プロジェクトA = new Project('プロジェクトA')
    プロジェクトB = new Project('プロジェクトB')
    開発 = new Project('開発')
    調査 = new Project('調査')
    登録済み = new Project('登録済み')
  })

  it('同名のプロジェクトがあっても選んだプロジェクトを保持します', () => {
    /** 後から選択された別インスタンス。名前が同じでもこの参照を保持するか確かめます。 */
    const 選ぶプロジェクト = new Project(プロジェクトA.name)
    /** 同名の二件が並んだ、選択操作前のタブ状態。 */
    const state = arrangeTabState({ projects: [プロジェクトA, 選ぶプロジェクト] })

    /** 二件目を選択した後の状態。選択結果を元のプロジェクト参照と照合します。 */
    const tested = projectTabsReducer(state, { type: 'projectSelected', project: 選ぶプロジェクト })

    tested.should.have.property('selectedProject', 選ぶプロジェクト)
  })

  it('未指定を選ぶとプロジェクトの選択を解除します', () => {
    /** 未指定に戻す直前にプロジェクトを選択している状態。 */
    const state = arrangeTabState({ selectedProject: プロジェクトA })

    /** 未指定タブを選んだ後のタブ状態。 */
    const tested = projectTabsReducer(state, { type: 'projectSelected', project: null })

    tested.should.have.property('selectedProject', null)
  })

  it('別のプロジェクトを登録しても現在の選択を維持します', () => {
    /** 既存のタブを選んだまま、別名の登録フォームを開いている状態。 */
    const state = arrangeOpenRegistration(プロジェクトB.name, {
      projects: [プロジェクトA],
      selectedProject: プロジェクトA,
    })

    /** 新規登録後のタブ状態。登録前に選択していた参照を確認します。 */
    const tested = projectTabsReducer(state, { type: 'projectRegistered', project: プロジェクトB })

    tested.should.have.property('selectedProject', プロジェクトA)
  })

  it('名前を入力したプロジェクトの追加をキャンセルすると一覧に追加しません', () => {
    /** 名前を入力したが登録を完了していないダイアログ。 */
    const opened = arrangeOpenRegistration(プロジェクトA.name)

    /** 下書きをキャンセルしたときの登録一覧を確かめる状態。 */
    const tested = projectTabsReducer(opened, { type: 'dialogCancelled' })

    tested.projects.should.toStrictEqual([])
  })

  it('登録操作でプロジェクトを一覧に追加し登録ダイアログの更新結果を反映します', () => {
    /** 空の一覧に最初のプロジェクトを登録する直前の下書き。 */
    const named = arrangeOpenRegistration(プロジェクトA.name)

    /** 登録による一覧追加とフォームの初期化を合わせて照合する結果。 */
    const tested = projectTabsReducer(named, { type: 'projectRegistered', project: プロジェクトA })

    tested.should.toStrictEqual({
      /** 認証中の利用者のプロジェクト一覧。 */
      projects: [new Project('プロジェクトA')],
      /** 選択中のプロジェクト。「未指定」のタブでは null。 */
      selectedProject: null,
      /** 一覧の取得に失敗し、表示内容を確定できないときに真。 */
      isListUnconfirmed: false,
      /** プロジェクト追加ダイアログの開閉状態と名前の下書き。 */
      registration: { projectName: '', isOpen: false, error: 'none' },
    })
  })

  it('既にプロジェクトが登録済みなら次のプロジェクトを一覧の末尾へ追加します', () => {
    /** 一件を登録済みで、次に追加する名前を入力している状態。 */
    const named = arrangeOpenRegistration(プロジェクトB.name, { projects: [プロジェクトA] })

    /** 二件目の追加後に、元の登録順が保たれているかを確かめる状態。 */
    const tested = projectTabsReducer(named, { type: 'projectRegistered', project: プロジェクトB })

    tested.projects.should.toStrictEqual([new Project('プロジェクトA'), new Project('プロジェクトB')])
  })

  describe.each([
    {
      /** 登録要求の通常失敗を表す通知。 */
      type: 'projectRegistrationFailed'
    },
    {
      /** 再認証を要求する通知。 */
      type: 'projectAuthenticationRequired'
    }
  ] as const)('登録の失敗 ($type)', /** @param action ケースごとに一覧の状態へ反映する登録失敗通知。 */ action => {
    it('空の一覧にプロジェクトを追加しません', () => {
      projectTabsReducer(initialProjectTabsViewState, action).projects.should.toStrictEqual([])
    })

    it('既存の一覧にプロジェクトを追加しません', () => {
      /** 登録要求の失敗前に表示していた既存の一覧。 */
      const state = arrangeTabState({ projects: [開発] })

      projectTabsReducer(state, action).projects.should.toStrictEqual([new Project('開発')])
    })
  })

  it('一覧取得中に登録が成功してから一覧応答が届くと取得結果を登録済みの前へ並べます', () => {
    /** 一覧取得の応答より先に登録が確定したプロジェクトを含むタブ状態。 */
    const registered = projectTabsReducer(initialProjectTabsViewState, {
      type: 'projectRegistered', project: 登録済み
    })

    projectTabsReducer(registered, { type: 'projectsLoaded', projects: [調査, 開発] }).projects
      .should.toStrictEqual([new Project('調査'), new Project('開発'), new Project('登録済み')])
  })
})

/**
 * 初期のタブ状態で登録ダイアログを開き、指定した名前を入力済みにします。
 * @param name 追加ダイアログの下書き。
 * @param overrides 既定のタブ状態から追加で変更する条件。
 */
function arrangeOpenRegistration(name: string, overrides: Partial<typeof initialProjectTabsViewState> = {}) {
  return arrangeTabState({
    registration: { ...initialProjectRegistrationState, projectName: name, isOpen: true },
    ...overrides,
  })
}

/** 初期状態からケースで確認する条件だけを変更したタブ状態を用意します。 */
function arrangeTabState(overrides: Partial<typeof initialProjectTabsViewState>) {
  return { ...initialProjectTabsViewState, ...overrides }
}
