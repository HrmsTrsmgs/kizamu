import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it, vi } from 'vitest'
import AuthenticatedTimeRecordsView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/AuthenticatedTimeRecordsView'
import { createProjectGatewayStubWith } from '../../test/createProjectGatewayStub'
import { createTimeRecordGatewayStub } from '../../test/createTimeRecordGatewayStub'

describe('記録画面からの検索', () => {
  beforeEach(async () => {
    const 開発 = new Project('開発', 'development')
    render(<AuthenticatedTimeRecordsView
      projectGateway={createProjectGatewayStubWith({ getProjects: async () => [開発] })}
      timeRecords={createTimeRecordGatewayStub({
        getTimeRecords: async () => [
          arrangeRecord('2026-08-01T09:00:00Z'),
          arrangeRecord('2026-08-01T10:30:00Z', 開発),
        ],
      })}
      onSignOut={vi.fn()}
      onAuthenticationRequired={vi.fn()}
    />)
    await screen.findByRole('tab', { name: '開発' })
    await waitFor(() => screen.getByRole('button', { name: '記録を開始' }).should.toBeEnabled())
  })

  // 記録検索・React画面への接続 1: このグループのRGRで、この番号のRedに着手するときに解除する。
  it.skip('記録画面を開いた直後は検索欄を表示しません', () => {
    screen.getByRole('button', { name: '記録を検索' }).should.toBeInTheDocument()
    screen.queryAllByRole('region', { name: '記録の検索' }).should.have.length(0)
  })

  // 記録検索・React画面への接続 2: このグループのRGRで、この番号のRedに着手するときに解除する。
  it.skip('検索を開くと選択中のタブにかかわらずすべてのプロジェクトの記録が表示されます', () => {
    fireEvent.click(screen.getByRole('button', { name: '記録を検索' }))

    const list = within(screen.getByRole('region', { name: '記録の検索' })).getByRole('list', { name: '作業記録一覧' })
    Array.from(list.querySelectorAll('li'), row => row.querySelector('time')?.getAttribute('datetime'))
      .should.deep.equal(['2026-08-01T09:00:00.000Z', '2026-08-01T10:30:00.000Z'])
  })

  // 記録検索・React画面への接続 3: このグループのRGRで、この番号のRedに着手するときに解除する。
  it.skip('検索で登録済みのプロジェクトを選ぶとそのプロジェクトの記録だけが表示されます', () => {
    fireEvent.click(screen.getByRole('button', { name: '記録を検索' }))
    const 検索 = within(screen.getByRole('region', { name: '記録の検索' }))

    fireEvent.change(検索.getByRole('combobox', { name: 'プロジェクト' }), {
      target: { value: 検索.getByRole<HTMLOptionElement>('option', { name: '開発' }).value },
    })

    Array.from(検索.getByRole('list', { name: '作業記録一覧' }).querySelectorAll('li'), row => row.querySelector('time')?.getAttribute('datetime'))
      .should.deep.equal(['2026-08-01T10:30:00.000Z'])
  })

  // 記録検索・React画面への接続 4: このグループのRGRで、この番号のRedに着手するときに解除する。
  it.skip('開いた検索を閉じると検索欄が表示されなくなります', () => {
    fireEvent.click(screen.getByRole('button', { name: '記録を検索' }))

    fireEvent.click(screen.getByRole('button', { name: '検索を閉じる' }))

    screen.queryAllByRole('region', { name: '記録の検索' }).should.have.length(0)
  })
})

/**
 * 指定した時刻に開始した終了済みの記録を用意します。
 * @param startedAt ISO形式の開始時刻。識別子にも使います。
 * @param project 記録の所属先。省略時は所属なし。
 * @returns 開始の30分後に終了した作業記録。
 */
function arrangeRecord(startedAt: string, project?: Project): TimeRecord {
  const instant = Temporal.Instant.from(startedAt)
  return new TimeRecord(startedAt, instant, instant.add({ minutes: 30 }), project)
}
