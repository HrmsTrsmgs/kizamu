import { render, screen, within } from '@testing-library/react'
import { TimeRecord } from 'kizamu-domain-typescript'
import { describe, it } from 'vitest'
import TimeRecordListView from '../../../../../src/frontends/react/src/components/timeRecords/TimeRecordListView'
import { Temporal } from 'temporal-polyfill'

const 記録 = TimeRecord.start('record', Temporal.Instant.from('2026-08-01T09:00:00Z'))
const 終了済み記録 = 記録.end(Temporal.Instant.from('2026-08-01T10:30:00Z'))

describe('TimeRecordListView', () => {
  it('終了済みの記録が一件あると、画面に「1件」と表示されます', () => {
    render(<TimeRecordListView records={[終了済み記録]} />)

    screen.getByText('1件').should.toBeInTheDocument()
  })

  it('作業記録一覧には、進行中の記録を「記録中」として表示します', () => {
    render(<TimeRecordListView records={[記録]} />)

    within(screen.getByRole('list', { name: '作業記録一覧' })).getByText('記録中').should.toBeInTheDocument()
  })
})
