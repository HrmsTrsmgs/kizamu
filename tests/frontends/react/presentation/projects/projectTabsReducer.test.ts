// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { describe, it } from 'vitest'
import { getAdjacentProjectTabIndex, initialProjectTabsViewState, projectTabsReducer } from '../../../../../src/frontends/react/src/presentation/projects/projectTabsReducer'
import { initialProjectRegistrationViewState } from '../../../../../src/frontends/react/src/presentation/projects/projectRegistrationReducer'

describe('projectTabsReducer', () => {
  it('同名のプロジェクトがあっても選んだプロジェクトを保持します', () => {
    /** 同じ一覧に先に存在する同名のプロジェクト。 */
    const 前のプロジェクト = new Project('プロジェクトA')
    /** 後から選択された別インスタンス。名前が同じでもこの参照を保持するか確かめます。 */
    const 選ぶプロジェクト = new Project('プロジェクトA')
    /** 同名の二件が並んだ、選択操作前のタブ状態。 */
    const state = {
      ...initialProjectTabsViewState,
      /** 認証中の利用者のプロジェクト一覧。 */
      tabs: [null, 前のプロジェクト, 選ぶプロジェクト] as const
    }

    /** 二件目を選択した後の状態。選択結果を元のプロジェクト参照と照合します。 */
    const tested = projectTabsReducer(state, { type: 'projectSelected', project: 選ぶプロジェクト })

    tested.should.have.property('selectedProject', 選ぶプロジェクト)
  })

  it('未指定を選ぶとプロジェクトの選択を解除します', () => {
    /** 未指定に戻す直前にプロジェクトを選択している状態。 */
    const state = {
      ...initialProjectTabsViewState,
      /** 選択中のプロジェクト。「未指定」のタブでは null。 */
      selectedProject: new Project('プロジェクトA')
    }

    /** 未指定タブを選んだ後のタブ状態。 */
    const tested = projectTabsReducer(state, { type: 'projectSelected', project: null })

    tested.should.have.property('selectedProject', null)
  })

  it('別のプロジェクトを登録しても現在の選択を維持します', () => {
    /** 別のプロジェクトを追加しても選択が維持されるかを確かめる基準。 */
    const 選択中のプロジェクト = new Project('プロジェクトA')
    /** 既存のタブを選んだまま、別名の登録フォームを開いている状態。 */
    const state = {
      ...initialProjectTabsViewState,
      /** 認証中の利用者のプロジェクト一覧。 */
      tabs: [null, 選択中のプロジェクト] as const,
      /** 選択中のプロジェクト。「未指定」のタブでは null。 */
      selectedProject: 選択中のプロジェクト,
      /** プロジェクト追加ダイアログの開閉状態と名前の下書き。 */
      registration: {
        ...initialProjectRegistrationViewState,
        /** 追加ダイアログの入力欄に保持するプロジェクト名。 */
        projectName: 'プロジェクトB',
        /** プロジェクト追加ダイアログを開いているときに真。 */
        isOpen: true
      },
    }

    /** 新規登録後のタブ状態。登録前に選択していた参照を確認します。 */
    const tested = projectTabsReducer(state, { type: 'projectRegistered', project: new Project('プロジェクトB') })

    tested.should.have.property('selectedProject', 選択中のプロジェクト)
  })

  it('名前を入力したプロジェクトの追加をキャンセルすると一覧に追加しません', () => {
    /** 名前を入力したが登録を完了していないダイアログ。 */
    const opened = {
      ...initialProjectTabsViewState,
      /** プロジェクト追加ダイアログの開閉状態と名前の下書き。 */
      registration: {
        ...initialProjectRegistrationViewState,
        /** 追加ダイアログの入力欄に保持するプロジェクト名。 */
        projectName: 'プロジェクトA',
        /** プロジェクト追加ダイアログを開いているときに真。 */
        isOpen: true
      },
    }

    /** 下書きをキャンセルしたときの登録一覧を確かめる状態。 */
    const tested = projectTabsReducer(opened, { type: 'dialogCancelled' })

    tested.tabs.should.toStrictEqual([null])
  })

  it('登録操作でプロジェクトを一覧に追加し登録ダイアログの更新結果を反映します', () => {
    /** 空の一覧に最初のプロジェクトを登録する直前の下書き。 */
    const named = {
      ...initialProjectTabsViewState,
      /** プロジェクト追加ダイアログの開閉状態と名前の下書き。 */
      registration: {
        ...initialProjectRegistrationViewState,
        /** 追加ダイアログの入力欄に保持するプロジェクト名。 */
        projectName: 'プロジェクトA',
        /** プロジェクト追加ダイアログを開いているときに真。 */
        isOpen: true
      },
    }

    /** 登録による一覧追加とフォームの初期化を合わせて照合する結果。 */
    const tested = projectTabsReducer(named, { type: 'projectRegistered', project: new Project('プロジェクトA') })

    tested.should.toStrictEqual({
      /** 認証中の利用者のプロジェクト一覧。 */
      tabs: [null, new Project('プロジェクトA')] as const,
      /** 選択中のプロジェクト。「未指定」のタブでは null。 */
      selectedProject: null,
      /** 一覧の取得に失敗し、表示内容を確定できないときに真。 */
      isListUnconfirmed: false,
      /** プロジェクト追加ダイアログの開閉状態と名前の下書き。 */
      registration: initialProjectRegistrationViewState,
    })
  })

  it('一覧にあるプロジェクトと同じIDの登録応答が届いてもタブを重複させません', () => {
    const 一覧の項目 = new Project('開発', 'development')
    const state = { ...initialProjectTabsViewState, tabs: [null, 一覧の項目] as const }

    const tested = projectTabsReducer(state, { type: 'projectRegistered', project: new Project('開発', 'development') })

    tested.tabs.should.deep.equal([null, 一覧の項目])
  })

  it('既にプロジェクトが登録済みなら次のプロジェクトを一覧の末尾へ追加します', () => {
    /** 一件を登録済みで、次に追加する名前を入力している状態。 */
    const named = {
      ...initialProjectTabsViewState,
      /** 認証中の利用者のプロジェクト一覧。 */
      tabs: [null, new Project('プロジェクトA')] as const,
      /** プロジェクト追加ダイアログの開閉状態と名前の下書き。 */
      registration: {
        ...initialProjectRegistrationViewState,
        /** 追加ダイアログの入力欄に保持するプロジェクト名。 */
        projectName: 'プロジェクトB',
        /** プロジェクト追加ダイアログを開いているときに真。 */
        isOpen: true
      },
    }

    /** 二件目の追加後に、元の登録順が保たれているかを確かめる状態。 */
    const tested = projectTabsReducer(named, { type: 'projectRegistered', project: new Project('プロジェクトB') })

    tested.tabs.should.toStrictEqual([null, new Project('プロジェクトA'), new Project('プロジェクトB')])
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
