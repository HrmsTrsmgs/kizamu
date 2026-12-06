import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { beforeEach, describe, it, vi } from 'vitest'
import AuthenticatedTimeRecordsView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/AuthenticatedTimeRecordsView'
import { createProjectGatewayStub } from '../../test/createProjectGatewayStub'
import { createTimeRecordGatewayStub } from '../../test/createTimeRecordGatewayStub'

describe('プロジェクトタブと記録表示領域', () => {
  beforeEach(async () => {
    render(<AuthenticatedTimeRecordsView projectGateway={createProjectGatewayStub()} timeRecords={createTimeRecordGatewayStub()} onSignOut={vi.fn()} onAuthenticationRequired={vi.fn()} />)
    await waitFor(() => screen.getByRole('button', { name: '記録を開始' }).should.toBeEnabled())
  })

  it('選択中の未指定タブは作業記録一覧を含む表示領域を参照します', () => {
    const tab = screen.getByRole('tab', { name: '未指定', selected: true })
    const panel = screen.getByRole('tabpanel')

    panel.id.should.not.equal('')
    tab.should.toHaveAttribute('aria-controls', panel.id)
    within(panel).getByRole('list', { name: '作業記録一覧' }).should.toBeInTheDocument()
  })

  it('プロジェクトの登録に成功するとダイアログはDOMに接続された状態で閉じます', async () => {
    const { 閉じたときの接続状態, restore } = ArrangeForプロジェクトの登録に成功するとダイアログはDOMに接続された状態で閉じます()

    try {
      fireEvent.click(screen.getByRole('button', { name: '追加' }))
      fireEvent.change(screen.getByRole('textbox', { name: 'プロジェクト名' }), { target: { value: 'プロジェクトA' } })
      fireEvent.click(screen.getByRole('button', { name: '登録' }))

      await waitFor(() => 閉じたときの接続状態.should.deep.equal([true]))
    } finally {
      restore()
    }
  })

  /** ダイアログを閉じるときのDOM接続状態を記録します。 */
  function ArrangeForプロジェクトの登録に成功するとダイアログはDOMに接続された状態で閉じます() {
    const 閉じたときの接続状態: boolean[] = []
    const close = HTMLDialogElement.prototype.close
    const spy = vi.spyOn(HTMLDialogElement.prototype, 'close').mockImplementation(function (this: HTMLDialogElement) {
      閉じたときの接続状態.push(this.isConnected)
      close.call(this)
    })
    return { 閉じたときの接続状態, restore: () => spy.mockRestore() }
  }

  it('登録済みのタブを選ぶとそのタブはプロジェクトの案内を含む表示領域を参照します', async () => {
    fireEvent.click(screen.getByRole('button', { name: '追加' }))
    fireEvent.change(screen.getByRole('textbox', { name: 'プロジェクト名' }), { target: { value: 'プロジェクトA' } })
    fireEvent.click(screen.getByRole('button', { name: '登録' }))
    fireEvent.click(await screen.findByRole('tab', { name: 'プロジェクトA' }))

    const tab = screen.getByRole('tab', { name: 'プロジェクトA', selected: true })
    const panel = screen.getByRole('tabpanel')
    panel.id.should.not.equal('')
    tab.should.toHaveAttribute('aria-controls', panel.id)
    within(panel).getByText('プロジェクトへの記録の関連付けは未実装です。').should.toBeInTheDocument()
  })

  it('初期表示の記録表示領域は選択中の未指定タブを名前として参照します', () => {
    const tab = screen.getByRole('tab', { name: '未指定', selected: true })
    const panel = screen.getByRole('tabpanel')

    tab.id.should.not.equal('')
    panel.should.toHaveAttribute('aria-labelledby', tab.id)
    panel.should.toHaveAccessibleName('未指定')
  })

  it('登録済みのタブを選ぶと記録表示領域は選択したタブを名前として参照します', async () => {
    fireEvent.click(screen.getByRole('button', { name: '追加' }))
    fireEvent.change(screen.getByRole('textbox', { name: 'プロジェクト名' }), { target: { value: 'プロジェクトA' } })
    fireEvent.click(screen.getByRole('button', { name: '登録' }))
    fireEvent.click(await screen.findByRole('tab', { name: 'プロジェクトA' }))

    const tab = screen.getByRole('tab', { name: 'プロジェクトA', selected: true })
    const panel = screen.getByRole('tabpanel')

    tab.id.should.not.equal('')
    panel.should.toHaveAttribute('aria-labelledby', tab.id)
    panel.should.toHaveAccessibleName('プロジェクトA')
  })
})
