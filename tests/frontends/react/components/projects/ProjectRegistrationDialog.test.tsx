import { fireEvent, render, screen, within } from '@testing-library/react'
import type { ComponentProps } from 'react'
import { beforeEach, describe, it, vi } from 'vitest'
import ProjectRegistrationDialog from '../../../../../src/frontends/react/src/components/projects/ProjectRegistrationDialog'
import { readHeadingReferences } from '../../test/headingReferences'

describe('ProjectRegistrationDialogを二つ表示したとき', () => {
  beforeEach(() => {
    const props = { projectName: '', isRegistrationFailed: false, onProjectNameChange: vi.fn(), onRegister: vi.fn(), onCancel: vi.fn() }

    render(
      <>
        <ProjectRegistrationDialog {...props} />
        <ProjectRegistrationDialog {...props} />
      </>,
    )
  })

  it('二つの登録ダイアログはそれぞれの見出しを参照します', () => {
    const dialogs = screen.getAllByRole('dialog', { name: 'プロジェクトを追加' })
    const { headingIds, references } = readHeadingReferences(
      dialogs,
      dialogs.map(dialog => within(dialog).getByRole('heading', { name: 'プロジェクトを追加' })),
    )

    headingIds.should.have.length(2)
    headingIds.should.not.include('')
    new Set(headingIds).size.should.equal(2)
    references.should.deep.equal(headingIds)
  })

  it('二つの登録ダイアログのラベルはそれぞれの名前入力欄を参照します', () => {
    const dialogs = screen.getAllByRole('dialog')
    const inputIds = dialogs.map(dialog => within(dialog).getByRole('textbox', { name: 'プロジェクト名' }).id)

    dialogs.should.have.length(2)
    new Set(inputIds).size.should.equal(2)
    dialogs.map(dialog => within(dialog).getByText('プロジェクト名').getAttribute('for')).should.deep.equal(inputIds)
  })
})

it('登録失敗時は通知を表示します', () => {
  ダイアログを表示する({ isRegistrationFailed: true })

  screen.getByRole('alert').should.toHaveTextContent('プロジェクトの登録結果を確認できませんでした。')
})

it('登録失敗していないときは通知を表示しません', () => {
  ダイアログを表示する()

  screen.queryAllByRole('alert').should.have.length(0)
})

it('渡されたプロジェクト名を入力欄に表示します', () => {
  ダイアログを表示する({ projectName: 'プロジェクトA' })

  screen.getByRole('textbox', { name: 'プロジェクト名' }).should.toHaveValue('プロジェクトA')
})

it('変更したプロジェクト名を親へ通知します', () => {
  const onProjectNameChange = vi.fn<(name: string) => void>()
  ダイアログを表示する({ onProjectNameChange })

  fireEvent.change(screen.getByRole('textbox', { name: 'プロジェクト名' }), { target: { value: 'プロジェクトB' } })

  onProjectNameChange.should.have.been.calledOnceWith('プロジェクトB')
})

it.each(['登録', 'キャンセル'])('%s ボタンを押すと対応する操作を親へ通知します', ボタン名 => {
  const 操作の通知: string[] = []
  ダイアログを表示する({
    onRegister: () => { 操作の通知.push('登録') },
    onCancel: () => { 操作の通知.push('キャンセル') },
  })

  fireEvent.click(screen.getByRole('button', { name: ボタン名 }))

  操作の通知.should.deep.equal([ボタン名])
})

function ダイアログを表示する(overrides: Partial<ComponentProps<typeof ProjectRegistrationDialog>> = {}) {
  render(
    <ProjectRegistrationDialog
      projectName=""
      isRegistrationFailed={false}
      onProjectNameChange={vi.fn()}
      onRegister={vi.fn()}
      onCancel={vi.fn()}
      {...overrides}
    />,
  )
}
