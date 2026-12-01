import { render } from '@testing-library/react'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { it, vi } from 'vitest'
import TimeRecordListView from '../../../../../src/frontends/react/src/components/timeRecords/TimeRecordListView'
import TimeRecorderPanel from '../../../../../src/frontends/react/src/components/timeRecords/TimeRecorderPanel'
import { TimeRecorderView } from '../../../../../src/frontends/react/src/components/timeRecords/TimeRecorderView'

vi.mock('../../../../../src/frontends/react/src/components/timeRecords/TimeRecorderPanel', () => ({
  /** 画面からの利用を観測するため、既定エクスポートを差し替えるコンポーネント。 */
  default: vi.fn(() => null)
}))
vi.mock('../../../../../src/frontends/react/src/components/timeRecords/TimeRecordListView', () => ({
  /** 画面からの利用を観測するため、既定エクスポートを差し替えるコンポーネント。 */
  default: vi.fn(() => null)
}))

it('記録の一覧を一覧表示へ渡し進行中の記録と操作をパネルへ渡します', () => {
  /** 操作欄が表示対象として受け取る進行中の記録。 */
  const activeRecord = TimeRecord.start('active', Temporal.Instant.from('2026-08-01T09:00:00Z'))
  /** 一覧コンポーネントへそのまま渡される記録の配列。 */
  const records = [activeRecord]
  /** 一覧とは別に操作欄へ渡す状態とボタン操作。 */
  const panel = {
    /** 現在記録中の一件。記録中の項目がなければ null。 */
    activeRecord,
    /** 記録の開始または終了を受け付けられるときに真。 */
    canOperate: false,
    /** 記録の状態をサーバーに確認できなかったときに真。 */
    isStateUnconfirmed: true,
    /** 記録中なら終了を、待機中なら開始を要求する。 */
    toggleRecording: vi.fn()
  }

  render(<TimeRecorderView records={records} {...panel} />)

  vi.mocked(TimeRecordListView).mock.calls.map(([props]) => props).should.toStrictEqual([{
    /** この時点の記録一覧。 */
    records
  }])
  vi.mocked(TimeRecorderPanel).mock.calls.map(([props]) => props).should.toStrictEqual([panel])
})
