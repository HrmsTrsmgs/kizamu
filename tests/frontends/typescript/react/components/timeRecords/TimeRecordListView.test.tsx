import { render, screen, within } from '@testing-library/react'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it, vi } from 'vitest'
import TimeRecordListView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordListView'
import TimeRecordTimesView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordTimesView'

vi.mock('../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordTimesView', () => ({
  /** 画面からの利用を観測するため、既定エクスポートを差し替えるコンポーネント。 */
  default: vi.fn<typeof TimeRecordTimesView>(({ record }) => <span data-testid="record-id">{record.id}</span>)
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

  it('一覧では進行中の記録だけに記録中の印を付けます', () => {
    render(<TimeRecordListView records={[終了済み記録, 進行中の記録]} />)

    /** 記録と記録中の印を結び付けて確認するための一覧行。 */
    const rows = within(screen.getByRole('list', { name: '作業記録一覧' })).getAllByRole('listitem')
    rows.map(
      /** @param row 記録IDと記録中の印を調べる一覧行。 */
      row => [within(row).getByTestId('record-id').textContent, row.querySelector('.record-status.is-active') !== null])
      .should.have.deep.members([[終了済み記録.id, false], [進行中の記録.id, true]])
  })
})
