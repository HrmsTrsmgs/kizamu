import { render } from '@testing-library/react'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { it, vi } from 'vitest'
import type { ComponentProps } from 'react'
import TimeRecordListView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordListView'
import TimeRecorderPanel from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecorderPanel'
import { TimeRecorderView } from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecorderView'

vi.mock('../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecorderPanel', () => ({
  /** 画面からの利用を観測するため、既定エクスポートを差し替えるコンポーネント。 */
  default: vi.fn(() => null)
}))
vi.mock('../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordListView', () => ({
  /** 画面からの利用を観測するため、既定エクスポートを差し替えるコンポーネント。 */
  default: vi.fn(() => null)
}))

/** 操作欄が表示対象として受け取る進行中の記録。 */
const activeRecord = TimeRecord.start('active', Temporal.Instant.from('2026-08-01T09:00:00Z'))

it('記録の一覧を一覧表示へ渡し進行中の記録と操作をパネルへ渡します', () => {
  /** 一覧と操作欄の子コンポーネントに渡すデータ。 */
  const { records, panel } = arrangeViewProps(activeRecord, { canOperate: false, isStateUnconfirmed: true })

  render(<TimeRecorderView records={records} {...panel} />)

  vi.mocked(TimeRecordListView).mock.calls.map(([props]) => props).should.toStrictEqual([{
    /** この時点の記録一覧。 */
    records
  }])
  vi.mocked(TimeRecorderPanel).mock.calls.map(([props]) => props).should.toStrictEqual([panel])
})

/** 同じ進行中の記録を一覧と操作欄へ渡し、パネルの表示状態とボタン操作を準備します。 */
function arrangeViewProps(activeRecord: TimeRecord, state: Pick<ComponentProps<typeof TimeRecorderPanel>, 'canOperate' | 'isStateUnconfirmed'>) {
  return {
    /** 一覧コンポーネントへ渡す記録の配列。 */
    records: [activeRecord],
    /** 操作欄に渡す状態とボタン操作。 */
    panel: { activeRecord, ...state, toggleRecording: vi.fn() },
  }
}
