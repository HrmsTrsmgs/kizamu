// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it } from 'vitest'
import { getAdjacentProjectTabIndex, getProjectTabsView, initialProjectTabsViewState, projectTabsReducer } from '../../../../../../src/frontends/typescript/react/src/presentation/projects/projectTabsReducer'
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
    const state = arrangeTabState({ tabs: [null, プロジェクトA, 選ぶプロジェクト] })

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
      tabs: [null, プロジェクトA],
      selectedProject: プロジェクトA,
    })

    /** 新規登録後のタブ状態。登録前に選択していた参照を確認します。 */
    const tested = projectTabsReducer(state, { type: 'projectRegistered', dialogId: initialProjectRegistrationState.dialogId, project: プロジェクトB })

    tested.should.have.property('selectedProject', プロジェクトA)
  })

  it('名前を入力したプロジェクトの追加をキャンセルすると一覧に追加しません', () => {
    /** 名前を入力したが登録を完了していないダイアログ。 */
    const opened = arrangeOpenRegistration(プロジェクトA.name)

    /** 下書きをキャンセルしたときの登録一覧を確かめる状態。 */
    const tested = projectTabsReducer(opened, { type: 'dialogCancelled' })

    tested.tabs.should.toStrictEqual([null])
  })

  it('登録操作でプロジェクトを一覧に追加し登録ダイアログの更新結果を反映します', () => {
    /** 空の一覧に最初のプロジェクトを登録する直前の下書き。 */
    const named = arrangeOpenRegistration(プロジェクトA.name)

    /** 登録による一覧追加とフォームの初期化を合わせて照合する結果。 */
    const tested = projectTabsReducer(named, { type: 'projectRegistered', dialogId: named.registration.dialogId, project: プロジェクトA })

    tested.should.toStrictEqual({
      /** 認証中の利用者のプロジェクト一覧。 */
      tabs: [null, new Project('プロジェクトA')] as const,
      /** 選択中のプロジェクト。「未指定」のタブでは null。 */
      selectedProject: null,
      /** 一覧の取得に失敗し、表示内容を確定できないときに真。 */
      isListUnconfirmed: false,
      /** 一覧取得で認証が失効しているかどうか。 */
      isProjectListAuthenticationRequired: false,
      /** プロジェクト追加ダイアログの開閉状態と名前の下書き。 */
      registration: { projectName: '', isOpen: false, error: 'none', dialogId: named.registration.dialogId + 1 },
    })
  })

  it('一覧取得で認証が切れた後に登録が成功しても再認証が必要です', () => {
    const named = arrangeOpenRegistration(プロジェクトA.name)
    const listFailed = projectTabsReducer(named, { type: 'projectListAuthenticationRequired' })
    const registered = projectTabsReducer(listFailed, { type: 'projectRegistered', dialogId: named.registration.dialogId, project: プロジェクトA })

    getProjectTabsView(registered).registration.isAuthenticationRequired.should.equal(true)
  })

  it('閉じる前に送った登録が成功すると開き直した追加ダイアログと下書きを保って一覧に追加します', () => {
    /** 最初の登録を送信した時点のダイアログ。 */
    const 送信時 = arrangeOpenRegistration(プロジェクトA.name)
    /** 応答前に閉じて開き直し、次の名前を入力した状態。 */
    const 開き直し後 = arrangeReopenedRegistration(送信時, 'プロジェクトB')

    /** 閉じる前に送った登録の成功を反映した状態。 */
    const tested = projectTabsReducer(開き直し後, { type: 'projectRegistered', dialogId: 送信時.registration.dialogId, project: プロジェクトA })

    tested.tabs.should.toStrictEqual([null, new Project('プロジェクトA')])
    tested.registration.should.include({ isOpen: true, projectName: 'プロジェクトB' })
  })

  it('一覧にあるプロジェクトと同じIDの登録応答が届いてもタブを重複させません', () => {
    /** 初回一覧に表示済みのプロジェクト。 */
    const 一覧の項目 = arrangeDevelopmentProject('A')

    /** 同じ保存済みIDの登録応答を反映したタブ状態。 */
    const tested = projectTabsReducer(arrangeRegisteredTabs([一覧の項目]), {
      type: 'projectRegistered', dialogId: initialProjectRegistrationState.dialogId,
      project: arrangeDevelopmentProject('A'),
    })

    tested.tabs.should.have.ordered.members([null, 一覧の項目])
  })

  it('初回一覧に同じ保存済みIDがあると登録済みタブを取得順の位置に残します', () => {
    /** 初回一覧の取得前に登録されたプロジェクト。 */
    const 登録済み = arrangeDevelopmentProject('A')
    /** 名前は同じで保存済みIDが異なる一覧の先頭項目。 */
    const 別IDの一覧項目 = arrangeDevelopmentProject('B')

    /** 初回一覧と照合した後のタブ状態。 */
    const tested = projectTabsReducer(arrangeRegisteredTabs([登録済み]), {
      type: 'projectsLoaded',
      projects: [別IDの一覧項目, arrangeDevelopmentProject('A')],
    })

    tested.tabs.should.have.ordered.members([null, 別IDの一覧項目, 登録済み])
  })

  it('選択中の登録と同じ保存済みIDが初回一覧にあると選択を維持します', () => {
    /** 初回一覧を取得する前から選択されている登録済みプロジェクト。 */
    const 選択中の登録 = arrangeDevelopmentProject('A')

    /** 選択中の登録を初回一覧と照合した後のタブ状態。 */
    const tested = projectTabsReducer(arrangeRegisteredTabs([選択中の登録], 選択中の登録), {
      type: 'projectsLoaded',
      projects: [arrangeDevelopmentProject('A')],
    })

    tested.should.have.property('selectedProject', 選択中の登録)
  })

  it('初回一覧に同名のIDなしの項目があってもIDなしの登録を末尾に残します', () => {
    /** 初回一覧を取得する前のIDなしの登録。 */
    const IDなしの登録 = arrangeDevelopmentProject()
    /** 同名でIDを持たない別のプロジェクト。 */
    const IDなしの一覧項目 = arrangeDevelopmentProject()

    /** 初回一覧と照合した後のタブ状態。 */
    const tested = projectTabsReducer(arrangeRegisteredTabs([IDなしの登録]), {
      type: 'projectsLoaded',
      projects: [IDなしの一覧項目],
    })

    tested.tabs.should.have.ordered.members([null, IDなしの一覧項目, IDなしの登録])
  })

  it('既にプロジェクトが登録済みなら次のプロジェクトを一覧の末尾へ追加します', () => {
    /** 一件を登録済みで、次に追加する名前を入力している状態。 */
    const named = arrangeOpenRegistration(プロジェクトB.name, { tabs: [null, プロジェクトA] })

    /** 二件目の追加後に、元の登録順が保たれているかを確かめる状態。 */
    const tested = projectTabsReducer(named, { type: 'projectRegistered', dialogId: initialProjectRegistrationState.dialogId, project: プロジェクトB })

    tested.tabs.should.toStrictEqual([null, new Project('プロジェクトA'), new Project('プロジェクトB')])
  })
  describe.each([
    {
      /** このケースの失敗種別。 */
      name: '通常の登録失敗',
      /** 登録要求の通常失敗を表す通知を、対象のダイアログIDから作ります。 */
      action: (dialogId: number) => ({ type: 'projectRegistrationFailed', dialogId }) as const
    },
    {
      /** このケースの失敗種別。 */
      name: '認証切れ',
      /** 再認証を要求する通知を作ります。 */
      action: () => ({ type: 'projectAuthenticationRequired' }) as const
    }
  ])('登録の失敗 ($name)', /** @param testCase ケースごとの失敗通知の作り方。 */ ({ action }) => {
    it('空の一覧にプロジェクトを追加しません', () => {
      projectTabsReducer(initialProjectTabsViewState, action(initialProjectTabsViewState.registration.dialogId)).tabs.should.toStrictEqual([null])
    })

    it('既存の一覧にプロジェクトを追加しません', () => {
      /** 登録要求の失敗前に表示していた既存の一覧。 */
      const state = arrangeTabState({ tabs: [null, 開発] })

      projectTabsReducer(state, action(state.registration.dialogId)).tabs.should.toStrictEqual([null, new Project('開発')])
    })
  })

  it('一覧取得中に登録が成功してから一覧応答が届くと取得結果を登録済みの前へ並べます', () => {
    /** 一覧取得の応答より先に登録が確定したプロジェクトを含むタブ状態。 */
    const registered = projectTabsReducer(initialProjectTabsViewState, {
      type: 'projectRegistered', dialogId: initialProjectRegistrationState.dialogId, project: 登録済み
    })

    projectTabsReducer(registered, { type: 'projectsLoaded', projects: [調査, 開発] }).tabs
      .should.toStrictEqual([null, new Project('調査'), new Project('開発'), new Project('登録済み')])
  })
})

describe('getAdjacentProjectTabIndex', () => {
  /** 未指定の後ろに、三件の登録済みプロジェクトが並びます。 */
  const tabs = [null, new Project('プロジェクトA'), new Project('プロジェクトB'), new Project('プロジェクトC')] as const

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

/**
 * 指定の名前が入力済みで登録ダイアログが開いているタブ状態を用意します。
 * @param name 追加ダイアログの下書き。
 * @param overrides 既定のタブ状態から追加で変更する条件。
 * @returns 指定された登録の下書きとタブ状態を含むReducerの入力。
 */
function arrangeOpenRegistration(name: string, overrides: Partial<typeof initialProjectTabsViewState> = {}) {
  return arrangeTabState({
    registration: { ...initialProjectRegistrationState, projectName: name, isOpen: true },
    ...overrides,
  })
}

/**
 * 開いている追加ダイアログを閉じて開き直し、指定した名前を入力します。
 * @param state 閉じる前のタブ状態。
 * @param name 開き直した後に入力する名前。
 * @returns 開き直して名前を入力したタブ状態。
 */
function arrangeReopenedRegistration(state: typeof initialProjectTabsViewState, name: string) {
  return ([
    { type: 'dialogCancelled' },
    { type: 'dialogOpened' },
    { type: 'projectNameChanged', name },
  ] as const).reduce(projectTabsReducer, state)
}

/**
 * 初期状態からケースで確認する条件だけを変更したタブ状態を用意します。
 * @param overrides 初期状態からこのケースで変更する値。
 * @returns 変更点だけを反映した新しいタブ状態。
 */
function arrangeTabState(overrides: Partial<typeof initialProjectTabsViewState>) {
  return { ...initialProjectTabsViewState, ...overrides }
}

/**
 * 表示名をそろえ、指定した保存済みIDを持つプロジェクトを用意します。
 * @param id 保存後のプロジェクトとして復元する識別子。省略時は保存前の状態。
 * @returns 共通の表示名と指定された識別子を持つプロジェクト。
 */
function arrangeDevelopmentProject(id?: string) {
  return new Project('開発', id)
}

/**
 * 初回一覧を取得する前の登録済みタブと、必要に応じて選択を用意します。
 * @param projects 未指定タブの後に登録済みとして並べるプロジェクト。
 * @param selectedProject 現在選択しているプロジェクト。既定では初期状態の選択。
 * @returns 未指定タブ、登録済みのタブと選択状態を持つ初回取得前のタブ状態。
 */
function arrangeRegisteredTabs(projects: readonly Project[], selectedProject = initialProjectTabsViewState.selectedProject) {
  return arrangeTabState({ tabs: [null, ...projects], selectedProject })
}
