import { render, screen, within } from '@testing-library/react'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it, vi } from 'vitest'
import TimeRecordListView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordListView'
import TimeRecordTimesView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordTimesView'

vi.mock('../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordTimesView', () => ({
  /** 画面からの利用を観測するため、既定エクスポートを差し替えるコンポーネント。 */
  default: vi.fn(() => null)
}))

/** 終了時刻がなく、一覧に記録中の印を付ける対象。 */
const 進行中の記録 = TimeRecord.start('active', Temporal.Instant.from('2026-08-01T09:00:00Z'))
/** 記録中の表示や件数・順序を比較する終了済みの項目。 */
const 終了済み記録 = new TimeRecord(
  'ended', Temporal.Instant.from('2026-08-01T08:00:00Z'), Temporal.Instant.from('2026-08-01T08:30:00Z'),
)

describe('TimeRecordListView', () => {
  beforeEach(() => vi.clearAllMocks())

  it('終了済みの記録が一件あると画面に「1件」と表示します', () => {
    render(<TimeRecordListView records={[終了済み記録]} />)

    screen.getByText('1件').should.toBeInTheDocument()
  })

  it('一覧に渡された順に各記録を時刻表示へ渡します', () => {
    render(<TimeRecordListView records={[進行中の記録, 終了済み記録]} />)

    vi.mocked(TimeRecordTimesView).mock.calls.map(([props]) => props.record)
      .should.toStrictEqual([進行中の記録, 終了済み記録])
  })

  // 実質時間・部品契約 1: Blazorの各行の時刻表示にはその行の記録の実質時間を渡す契約に対応します。
  // Reactの一覧から各行への実質時間の受け渡しを確認する工程で解除する。
  it.skip('各行の時刻表示にはその行の記録の実質時間を渡します', () => {
    /** 実質時間45分を渡す、1時間の終了済み記録。 */
    const 一時間の終了済み記録 = new TimeRecord('one-hour-record', 終了済み記録.startedAt, 進行中の記録.startedAt)
    render(<TimeRecordListView
      records={[進行中の記録, 一時間の終了済み記録]}
      apportionedDurationFor={record => record.isRecording ? null : Temporal.Duration.from({ minutes: 45 })}
    />)

    vi.mocked(TimeRecordTimesView).mock.calls.map(([props]) => props.apportionedDuration)
      .should.toStrictEqual([null, Temporal.Duration.from({ minutes: 45 })])
  })

  it('一覧では進行中の記録だけに記録中の印を付けます', () => {
    render(<TimeRecordListView records={[終了済み記録, 進行中の記録]} />)

    /** 各行に記録中の印があるかを表示順に確認するための DOM 要素。 */
    const rows = within(screen.getByRole('list', { name: '作業記録一覧' })).getAllByRole('listitem')
    rows.map(
      /** @param row 記録中の印が付いているかを調べる一覧行。 */
      row => row.querySelector('.record-status.is-active') !== null).should.deep.equal([false, true])
  })
})
