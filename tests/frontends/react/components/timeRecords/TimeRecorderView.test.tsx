import { render } from '@testing-library/react'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { it, vi } from 'vitest'
import TimeRecordListView from '../../../../../src/frontends/react/src/components/timeRecords/TimeRecordListView'
import TimeRecorderPanel from '../../../../../src/frontends/react/src/components/timeRecords/TimeRecorderPanel'
import { TimeRecorderView } from '../../../../../src/frontends/react/src/components/timeRecords/TimeRecorderView'

vi.mock('../../../../../src/frontends/react/src/components/timeRecords/TimeRecorderPanel', () => ({ default: vi.fn(() => null) }))
vi.mock('../../../../../src/frontends/react/src/components/timeRecords/TimeRecordListView', () => ({ default: vi.fn(() => null) }))

it('記録の一覧を一覧表示へ渡し進行中の記録と操作をパネルへ渡します', () => {
  const activeRecord = TimeRecord.start('active', Temporal.Instant.from('2026-08-01T09:00:00Z'))
  const records = [activeRecord]
  const panel = { activeRecord, canOperate: false, isStateUnconfirmed: true, toggleRecording: vi.fn() }

  render(<TimeRecorderView records={records} {...panel} />)

  vi.mocked(TimeRecordListView).mock.calls.map(([props]) => props).should.toStrictEqual([{ records }])
  vi.mocked(TimeRecorderPanel).mock.calls.map(([props]) => props).should.toStrictEqual([panel])
})
