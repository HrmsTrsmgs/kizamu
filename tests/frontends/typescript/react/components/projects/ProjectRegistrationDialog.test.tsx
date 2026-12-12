import { fireEvent, render, screen, within } from '@testing-library/react'
import { useState, type ComponentProps } from 'react'
import { beforeEach, describe, it, vi } from 'vitest'
import ProjectRegistrationDialog from '../../../../../../src/frontends/typescript/react/src/components/projects/ProjectRegistrationDialog'
import { readHeadingReferences } from '../../test/headingReferences'
import { observeDialogClose } from '../../test/observeDialogClose'

describe('ProjectRegistrationDialogを二つ表示したとき', () => {
  beforeEach(() => {
    /** 二つのダイアログに同じ入力条件を与え、ID の独立性を検証するデータ。 */
    const props = createDialogProps()

    render(
      <>
        <ProjectRegistrationDialog {...props} />
        <ProjectRegistrationDialog {...props} />
      </>,
    )
  })

  it('二つの登録ダイアログはそれぞれの見出しを参照します', () => {
    /** 同じ名前を持つ二つの登録ダイアログ。 */
    const dialogs = screen.getAllByRole('dialog', { name: 'プロジェクトを追加' })
    /** 各見出しの ID とダイアログが実際に参照している ID。 */
    const { headingIds, references } = readHeadingReferences(
      dialogs,
      dialogs.map(
        /** @param dialog 見出しまたは入力欄との対応を確認するダイアログ要素。 */
        dialog => within(dialog).getByRole('heading', { name: 'プロジェクトを追加' })),
    )

    headingIds.should.have.length(2)
    headingIds.should.not.include('')
    new Set(headingIds).size.should.equal(2)
    references.should.deep.equal(headingIds)
  })

  it('二つの登録ダイアログのラベルはそれぞれの名前入力欄を参照します', () => {
    /** ラベルと入力欄の対応を別々に調べるための各ダイアログ。 */
    const dialogs = screen.getAllByRole('dialog')
    /** 各ダイアログ内の名前入力欄の ID。 */
    const inputIds = dialogs.map(
      /** @param dialog 見出しまたは入力欄との対応を確認するダイアログ要素。 */
      dialog => within(dialog).getByRole('textbox', { name: 'プロジェクト名' }).id)

    dialogs.should.have.length(2)
    new Set(inputIds).size.should.equal(2)
    dialogs.map(
      /** @param dialog 見出しまたは入力欄との対応を確認するダイアログ要素。 */
      dialog => within(dialog).getByText('プロジェクト名').getAttribute('for')).should.deep.equal(inputIds)
  })
})

it('登録ダイアログを標準のモーダルとして開きます', () => {
  const モーダルを開いた要素 = arrangeDialogWithModalOpening()

  モーダルを開いた要素.should.deep.equal([screen.getByRole('dialog', { name: 'プロジェクトを追加' })])
})

it('登録ダイアログをキャンセルすると、DOMに接続された状態で閉じます', () => {
  const { 閉じたときの接続状態, restore } = arrangeDialogRemovedByParentOnCancelWithObservedClose()

  try {
    fireEvent.click(screen.getByRole('button', { name: 'キャンセル' }))

    閉じたときの接続状態.should.deep.equal([true])
  } finally {
    restore()
  }
})

it('登録失敗時は通知を表示します', () => {
  arrangeDialog({ isRegistrationFailed: true })

  screen.getByRole('alert').should.toHaveTextContent('プロジェクトの登録結果を確認できませんでした。')
})

it('渡されたプロジェクト名を入力欄に表示します', () => {
  arrangeDialog({ projectName: 'プロジェクトA' })

  screen.getByRole('textbox', { name: 'プロジェクト名' }).should.toHaveValue('プロジェクトA')
})

describe('登録失敗していない初期状態のダイアログ', () => {
  beforeEach(() => {
    arrangeDialog()
  })

  it('登録失敗していないときは通知を表示しません', () => {
    screen.queryAllByRole('alert').should.have.length(0)
  })
})

describe('名前の変更を観測するダイアログ', () => {
  /** 入力後の文字列が親に通知されることを観測するモック。 */
  let onProjectNameChange: ComponentProps<typeof ProjectRegistrationDialog>['onProjectNameChange']

  beforeEach(() => {
    onProjectNameChange = arrangeDialog().onProjectNameChange
  })

  it('変更したプロジェクト名を親へ通知します', () => {
    fireEvent.change(screen.getByRole('textbox', { name: 'プロジェクト名' }), {
      /** プロジェクト名の入力元を表すイベントターゲット。 */
      target: {
        /** 入力イベントで渡す変更後のプロジェクト名。 */
        value: 'プロジェクトB'
      }
    })

    onProjectNameChange.should.have.been.calledOnceWith('プロジェクトB')
  })
})

describe('登録とキャンセルの通知を観測するダイアログ', () => {
  /** 登録とキャンセルの通知を順に記録します。 */
  let 操作の通知: string[]

  beforeEach(() => {
    操作の通知 = arrangeDialogWithTrackedOperations()
  })

  it.each(['登録', 'キャンセル'])('%s ボタンを押すと対応する操作を親へ通知します', /** @param ボタン名 クリックするボタンのアクセシブルな名前。 */ ボタン名 => {
    fireEvent.click(screen.getByRole('button', { name: ボタン名 }))

    操作の通知.should.deep.equal([ボタン名])
  })

  it('登録ダイアログが cancel イベントを受けるとキャンセルを親へ一度通知します', () => {
    // jsdom では Escape キー操作から cancel イベントが発生しないため、イベントを直接送ります。
    fireEvent(screen.getByRole('dialog', { name: 'プロジェクトを追加' }), new Event('cancel', { cancelable: true }))

    操作の通知.should.deep.equal(['キャンセル'])
  })
})

/**
 * 既定では名前が未入力で登録失敗のない、指定の条件を反映したダイアログを用意します。
 * @param overrides このケースで既定値から変更するコンポーネントのプロパティ。
 * @returns 描画済みのダイアログへ実際に渡されたProps。
 */
function arrangeDialog(overrides: Partial<ComponentProps<typeof ProjectRegistrationDialog>> = {}) {
  /** 描画時に実際に使用したProps。 */
  const props = createDialogProps(overrides)
  render(<ProjectRegistrationDialog {...props} />)
  return props
}

/** ダイアログを描画し、標準のモーダルとして開いた要素を取得します。 */
function arrangeDialogWithModalOpening() {
  /** モーダルを開いた対象を記録する標準メソッドのスパイ。 */
  const showModal = vi.spyOn(HTMLDialogElement.prototype, 'showModal')
  try {
    arrangeDialog()
    return [...showModal.mock.contexts]
  } finally {
    showModal.mockRestore()
  }
}

/** キャンセルでダイアログを取り除き、close 時の接続状態を記録します。 */
function arrangeDialogRemovedByParentOnCancelWithObservedClose() {
  const observation = observeDialogClose()

  function DialogContainer() {
    const [isOpen, setIsOpen] = useState(true)
    return isOpen && <ProjectRegistrationDialog {...createDialogProps({ onCancel: () => setIsOpen(false) })} />
  }

  try {
    render(<DialogContainer />)
    return observation
  } catch (error) {
    observation.restore()
    throw error
  }
}

/**
 * 登録とキャンセルの通知を順番に記録できるダイアログを描画します。
 * @returns 画面から親へ届いた登録・キャンセルの通知を順に蓄積する配列。
 */
function arrangeDialogWithTrackedOperations() {
  /** ダイアログから親に通知された操作の名前。 */
  const operations: string[] = []
  arrangeDialog({
    /** 登録通知を観測履歴に残す通知先。 */
    onRegister: () => { operations.push('登録') },
    /** キャンセル通知を観測履歴に残す通知先。 */
    onCancel: () => { operations.push('キャンセル') },
  })
  return operations
}

/**
 * 名前が未入力で登録失敗のない、ケース固有のダイアログの入力条件と通知先を用意します。
 * @param overrides このケースで変更するプロパティ。
 * @returns 既定では各通知を観測でき、指定された上書きを優先するProps。
 */
function createDialogProps(overrides: Partial<ComponentProps<typeof ProjectRegistrationDialog>> = {}) {
  return {
    /** 追加ダイアログの入力欄に保持するプロジェクト名。 */
    projectName: '',
    /** 登録要求が失敗し、ダイアログでエラーを表示するときに真。 */
    isRegistrationFailed: false,
    /** 入力欄の内容が変更されたときに新しい名前を受け取る。 */
    onProjectNameChange: vi.fn(),
    /** 利用者がダイアログで登録を選んだときの通知先。 */
    onRegister: vi.fn(),
    /** 利用者がダイアログでキャンセルを選んだときの通知先。 */
    onCancel: vi.fn(),
    ...overrides,
  }
}
