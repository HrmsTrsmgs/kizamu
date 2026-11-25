import { render, screen, within } from '@testing-library/react'
import { TimeRecord } from 'kizamu-domain-typescript'
import { it, vi } from 'vitest'
import { TimeRecorderView } from '../../../../../src/frontends/react/src/components/timeRecords/TimeRecorderView'
import { timestamp } from '../../test/timeRecords'

it('終了済みの記録の作業時間を操作欄と作業記録一覧に表示します', () => {
  const 開始時刻 = timestamp('2026-08-01T09:00:00Z').instant
  const 終了時刻 = timestamp('2026-08-01T10:30:00Z').instant
  const 終了済み記録 = TimeRecord.start('record', 開始時刻).end(終了時刻)

  render(
    <TimeRecorderView
      records={[終了済み記録]}
      displayedRecord={終了済み記録}
      controls={{ canChangeRecord: true, canReload: true, notice: null }}
      isRecording={false}
      toggleRecording={vi.fn()}
      reloadTimeRecords={vi.fn()}
    />,
  )

  const panel = within(screen.getByRole('region', { name: 'プロジェクト未指定' }))
  const list = within(screen.getByRole('list', { name: '作業記録一覧' }))
  panel.getByText('作業時間').should.toBeInTheDocument()
  panel.getByText('1時間30分').should.toBeInTheDocument()
  list.getByText('作業時間').should.toBeInTheDocument()
  list.getByText('1時間30分').should.toBeInTheDocument()
})
