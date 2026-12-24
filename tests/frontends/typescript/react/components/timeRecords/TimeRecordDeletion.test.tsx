import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it, vi } from 'vitest'
import AuthenticatedTimeRecordsView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/AuthenticatedTimeRecordsView'
import { createProjectGatewayStubWith } from '../../test/createProjectGatewayStub'
import { createTimeRecordGatewayMock } from '../../test/createTimeRecordGatewayMock'

/** 一覧の先頭に表示する終了済みの記録。 */
const 前の記録 = new TimeRecord('前', Temporal.Instant.from('2026-08-01T07:00:00Z'), Temporal.Instant.from('2026-08-01T08:00:00Z'))
/** 一覧の二行目に表示し、削除の対象にする終了済みの記録。 */
const 対象の記録 = new TimeRecord('対象', Temporal.Instant.from('2026-08-01T09:00:00Z'), Temporal.Instant.from('2026-08-01T10:30:00Z'))

describe('記録画面での記録の削除と復元', () => {
  /** 二件の終了済みの記録を返し、削除と復元の要求を観測する記録サービスの代役。 */
  let service: ReturnType<typeof createTimeRecordGatewayMock>

  beforeEach(() => {
    service = createTimeRecordGatewayMock(前の記録, 前の記録)
    service.getTimeRecords.mockResolvedValue([前の記録, 対象の記録])
    render(<AuthenticatedTimeRecordsView
      projectGateway={createProjectGatewayStubWith({ getProjects: async () => [] })}
      timeRecords={service}
      onSignOut={vi.fn()}
      onAuthenticationRequired={vi.fn()}
    />)
  })

  // [記録の削除・表示 1] 一覧の行に削除ボタンと確認ダイアログを追加するときに解除します。
  it.skip('記録の行の削除ボタンを押すとその記録の時刻を示す確認が開きます', async () => {
    await 対象の行の削除ボタンを押す()

    const 確認 = await screen.findByRole('dialog')
    Array.from(確認.querySelectorAll('time'), it => it.getAttribute('datetime'))
      .should.deep.equal(['2026-08-01T09:00:00.000Z', '2026-08-01T10:30:00.000Z'])
    service.deleteTimeRecord.should.have.callCount(0)
  })

  // [記録の削除・表示 2] 確認ダイアログから記録の削除を要求するときに解除します。
  it.skip('確認で削除を押すと選んだ記録の削除を要求します', async () => {
    await 対象の行の削除ボタンを押す()

    await 確認のボタンを押す('削除')

    await waitFor(() => service.deleteTimeRecord.should.have.been.calledOnceWith(対象の記録))
  })

  // [記録の削除・表示 3] 確認ダイアログのキャンセルを追加するときに解除します。
  it.skip('確認でキャンセルを押すと削除を要求せずに確認を閉じます', async () => {
    await 対象の行の削除ボタンを押す()

    await 確認のボタンを押す('キャンセル')

    await waitFor(() => screen.queryAllByRole('dialog').should.deep.equal([]))
    service.deleteTimeRecord.should.have.callCount(0)
  })

  // [記録の削除・表示 4] 一覧の行の削除ボタンに操作可否を反映するときに解除します。
  it.skip('記録を操作できない間は各行の削除ボタンを押せません', async () => {
    service.startTimeRecord.mockRejectedValueOnce(new Error('開始失敗'))
    await screen.findAllByRole('listitem')

    fireEvent.click(screen.getByRole('button', { name: '記録を開始' }))

    await waitFor(() => {
      const 削除ボタン = screen.getAllByRole<HTMLButtonElement>('button', { name: '削除' })
      削除ボタン.map(it => it.disabled).should.deep.equal([true, true])
    })
  })

  // [記録の削除・表示 5] 直近に削除した記録を元に戻すボタンを追加するときに解除します。
  it.skip('記録を削除した後に元に戻すを押すとその記録の復元を要求します', async () => {
    await 対象の行の削除ボタンを押す()
    await 確認のボタンを押す('削除')

    fireEvent.click(await screen.findByRole('button', { name: '元に戻す' }))

    await waitFor(() => service.restoreTimeRecord.should.have.been.calledOnceWith(対象の記録))
  })

  /** 一覧の表示を待ち、二行目にある削除ボタンを押します。 */
  async function 対象の行の削除ボタンを押す() {
    const 行 = await screen.findAllByRole('listitem')
    fireEvent.click(within(行[1]).getByRole('button', { name: '削除' }))
  }

  /**
   * 確認ダイアログが開くのを待ち、その中のボタンを押します。
   * @param name 押すボタンの表示名。
   */
  async function 確認のボタンを押す(name: string) {
    fireEvent.click(within(await screen.findByRole('dialog')).getByRole('button', { name }))
  }
})
