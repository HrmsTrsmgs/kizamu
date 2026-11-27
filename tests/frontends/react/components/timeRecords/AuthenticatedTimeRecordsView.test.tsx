import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { beforeEach, describe, it } from 'vitest'
import { createTimeRecordGatewayMock } from '../../test/createTimeRecordGatewayMock'
import { should } from '../../../../should.mjs'
import { deferred } from '../../test/deferred'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import AuthenticatedTimeRecordsView from '../../../../../src/frontends/react/src/components/timeRecords/AuthenticatedTimeRecordsView'

const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
const 記録 = TimeRecord.start(記録ID, 開始時刻)
const 終了済み記録 = 記録.end(終了時刻)

describe('AuthenticatedTimeRecordsViewの記録操作', () => {
  let timeRecords: ReturnType<typeof createTimeRecordGatewayMock>

  beforeEach(() => {
    timeRecords = createTimeRecordGatewayMock(記録, 終了済み記録)
  })

  it('初回一覧の応答を待つ間は開始ボタンが無効で取得後は有効になります', async () => {
    const 応答 = deferred<(typeof 記録)[]>()
    timeRecords.getTimeRecords.mockReturnValueOnce(応答.promise)
    記録画面を表示する()

    screen.getByRole('button', { name: '記録を開始' }).should.toBeDisabled()

    await act(async () => 応答.resolve([]))

    screen.getByRole('button', { name: '記録を開始' }).should.toBeEnabled()
  })

  it('初回一覧の取得に失敗するとページの再読み込みを案内して記録操作を無効にします', async () => {
    timeRecords.getTimeRecords.mockRejectedValueOnce(new Error('一覧取得失敗'))
    記録画面を表示する()

    ;(await screen.findByRole('alert')).should.toHaveTextContent('再読み込み')
    screen.getByRole('button', { name: '記録を開始' }).should.toBeDisabled()
    should.not.exist(screen.queryByRole('button', { name: '再取得' }))
  })

  it('開始ボタンを押すと確定した記録の開始時刻と終了ボタンを表示します', async () => {
    await 開始可能な画面を表示する()

    fireEvent.click(screen.getByRole('button', { name: '記録を開始' }))

    ;(await screen.findByRole('button', { name: '記録を終了' })).should.toBeInTheDocument()
    timeRecords.startTimeRecord.should.have.callCount(1)
    timeRecords.endTimeRecord.should.have.callCount(0)
    screen.getByLabelText('開始時刻').should.toHaveTextContent('2026/08/01 18:00')
    within(screen.getByRole('list', { name: '作業記録一覧' })).getAllByRole('listitem').should.have.length(1)
  })

  it('初回一覧に記録中の作業があると操作欄にも開始時刻を表示します', async () => {
    timeRecords.getTimeRecords.mockResolvedValueOnce([記録])
    記録画面を表示する()
    await screen.findByRole('button', { name: '記録を終了' })

    screen.getByLabelText('開始時刻').should.toHaveTextContent('2026/08/01 18:00')
  })

  it('終了後は操作欄が待機中になり一覧にだけ終了時刻と作業時間を表示します', async () => {
    await 開始可能な画面を表示する()
    fireEvent.click(screen.getByRole('button', { name: '記録を開始' }))

    fireEvent.click(await screen.findByRole('button', { name: '記録を終了' }))

    ;(await screen.findByRole('button', { name: '記録を開始' })).should.toBeEnabled()
    timeRecords.endTimeRecord.should.have.been.calledOnceWith(記録)
    const panel = within(screen.getByRole('region', { name: 'プロジェクト未指定' }))
    panel.getByText('待機中').should.toBeInTheDocument()
    should.not.exist(panel.queryByLabelText('開始時刻'))
    should.not.exist(panel.queryByLabelText('終了時刻'))
    should.not.exist(panel.queryByText('1時間30分'))
    const list = within(screen.getByRole('list', { name: '作業記録一覧' }))
    list.getByText('2026/08/01 19:30').should.toBeInTheDocument()
    list.getByText('1時間30分').should.toBeInTheDocument()
  })

  it('記録操作の失敗後は最新状態の未確認とページの再読み込みを案内して記録操作を無効にします', async () => {
    timeRecords.startTimeRecord.mockRejectedValueOnce(new Error('開始失敗'))
    await 開始可能な画面を表示する()

    fireEvent.click(screen.getByRole('button', { name: '記録を開始' }))

    const alert = await screen.findByRole('alert')
    alert.should.toHaveTextContent('確認')
    alert.should.toHaveTextContent('再読み込み')
    screen.getByRole('button', { name: '記録を開始' }).should.toBeDisabled()
    should.not.exist(screen.queryByRole('button', { name: '再取得' }))
  })

  function 記録画面を表示する() {
    render(<AuthenticatedTimeRecordsView timeRecords={timeRecords} onSignOut={() => {}} />)
  }

  async function 開始可能な画面を表示する() {
    記録画面を表示する()
    await waitFor(() => screen.getByRole('button', { name: '記録を開始' }).should.toBeEnabled())
  }
})
