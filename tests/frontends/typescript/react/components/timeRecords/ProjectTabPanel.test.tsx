import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it, vi } from 'vitest'
import AuthenticatedTimeRecordsView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/AuthenticatedTimeRecordsView'
import { createProjectGatewayStub, createProjectGatewayStubWith } from '../../test/createProjectGatewayStub'
import { createTimeRecordGatewayStub } from '../../test/createTimeRecordGatewayStub'
import { observeDialogClose } from '../../test/observeDialogClose'

describe('登録済みプロジェクトがない初期画面', () => {
  beforeEach(async () => {
    await arrangePanel()
  })

  it('選択中の未指定タブは作業記録一覧を含む表示領域を参照します', () => {
    const tab = screen.getByRole('tab', { name: '未指定', selected: true })
    const panel = screen.getByRole('tabpanel')

    panel.id.should.not.equal('')
    tab.should.toHaveAttribute('aria-controls', panel.id)
    within(panel).getByRole('list', { name: '作業記録一覧' }).should.toBeInTheDocument()
  })

  it('プロジェクトの登録に成功するとダイアログはDOMに接続された状態で閉じます', async () => {
    const { 閉じたときの接続状態, restore } = observeDialogClose()

    try {
      fireEvent.click(screen.getByRole('button', { name: '追加' }))
      fireEvent.change(screen.getByRole('textbox', { name: 'プロジェクト名' }), { target: { value: 'プロジェクトA' } })
      fireEvent.click(screen.getByRole('button', { name: '登録' }))

      await waitFor(() => 閉じたときの接続状態.should.deep.equal([true]))
    } finally {
      restore()
    }
  })

  it('画面で登録したプロジェクトのタブを選ぶとそのタブはプロジェクトの案内を含む表示領域を参照します', async () => {
    arrangeRegisteredProjectThroughUi('プロジェクトA')

    fireEvent.click(await screen.findByRole('tab', { name: 'プロジェクトA' }))

    const tab = screen.getByRole('tab', { name: 'プロジェクトA', selected: true })
    const panel = screen.getByRole('tabpanel')
    panel.id.should.not.equal('')
    tab.should.toHaveAttribute('aria-controls', panel.id)
    within(panel).getByText('プロジェクトへの記録の関連付けは未実装です。').should.toBeInTheDocument()
  })

  /**
   * 画面から指定名のプロジェクト登録を要求します。登録結果がタブへ反映されるまでの待機は呼び出し側で行います。
   * @param projectName 画面から登録を要求するプロジェクト名。
   */
  function arrangeRegisteredProjectThroughUi(projectName: string) {
    fireEvent.click(screen.getByRole('button', { name: '追加' }))
    fireEvent.change(screen.getByRole('textbox', { name: 'プロジェクト名' }), { target: { value: projectName } })
    fireEvent.click(screen.getByRole('button', { name: '登録' }))
  }

  it('初期表示の記録表示領域は選択中の未指定タブを名前として参照します', () => {
    const tab = screen.getByRole('tab', { name: '未指定', selected: true })
    const panel = screen.getByRole('tabpanel')

    tab.id.should.not.equal('')
    panel.should.toHaveAttribute('aria-labelledby', tab.id)
    panel.should.toHaveAccessibleName('未指定')
  })
})

describe('プロジェクトAを登録済みの画面', () => {
  beforeEach(async () => {
    await arrangePanel(createProjectGatewayStubWith({ getProjects: async () => [new Project('プロジェクトA')] }))
  })

  it('登録済みのタブを選ぶと記録表示領域は選択したタブを名前として参照します', async () => {
    fireEvent.click(await screen.findByRole('tab', { name: 'プロジェクトA' }))

    const tab = screen.getByRole('tab', { name: 'プロジェクトA', selected: true })
    const panel = screen.getByRole('tabpanel')

    tab.id.should.not.equal('')
    panel.should.toHaveAttribute('aria-labelledby', tab.id)
    panel.should.toHaveAccessibleName('プロジェクトA')
  })
})

/**
 * 指定されたプロジェクトの取得先で記録画面を表示し、初回取得後に操作可能になるまで待ちます。
 * @param projectGateway プロジェクト一覧と登録を提供する接続先。省略時は登録済み一覧を持たない正常な代役。
 * @returns 記録を開始できる画面状態になるまでの待機処理。
 */
async function arrangePanel(projectGateway = createProjectGatewayStub()) {
  render(<AuthenticatedTimeRecordsView projectGateway={projectGateway} timeRecords={createTimeRecordGatewayStub()} onSignOut={vi.fn()} onAuthenticationRequired={vi.fn()} />)
  await waitFor(() => screen.getByRole('button', { name: '記録を開始' }).should.toBeEnabled())
}
