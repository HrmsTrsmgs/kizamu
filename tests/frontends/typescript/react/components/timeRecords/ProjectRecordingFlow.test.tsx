import { fireEvent, render, screen } from '@testing-library/react'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { describe, it, vi } from 'vitest'
import AuthenticatedTimeRecordsView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/AuthenticatedTimeRecordsView'
import { createProjectGatewayStubWith } from '../../test/createProjectGatewayStub'
import { createTimeRecordGatewayStub } from '../../test/createTimeRecordGatewayStub'

describe('プロジェクトごとの記録画面', () => {
  it(
    'プロジェクトのタブを選ぶとそのプロジェクトの作業記録だけが一覧に表示されます',
    async function プロジェクトのタブを選ぶとそのプロジェクトの作業記録だけが一覧に表示されます() {
      ArrangeForプロジェクトのタブを選ぶとそのプロジェクトの作業記録だけが一覧に表示されます([
        { projectName: '開発', startedAt: '2026-08-01T09:00:00Z' },
        { projectName: '調査', startedAt: '2026-08-01T10:30:00Z' },
      ])

      fireEvent.click(await screen.findByRole('tab', { name: /調査/ }))

      const list = await screen.findByRole('list', { name: '作業記録一覧' })
      Array.from(list.querySelectorAll('li time'), it => it.getAttribute('datetime')).should.deep.equal(['2026-08-01T10:30:00.000Z'])
    },
  )

  /** @param entries プロジェクトごとの進行中の記録を用意するための所属名と開始時刻。 */
  function ArrangeForプロジェクトのタブを選ぶとそのプロジェクトの作業記録だけが一覧に表示されます(
    entries: readonly { projectName: string; startedAt: string }[],
  ) {
    const records = entries.map(({ projectName, startedAt }) => {
      const project = new Project(projectName, projectName)
      return { project, record: new TimeRecord(`record-${projectName}`, Temporal.Instant.from(startedAt), null, project) }
    })
    render(<AuthenticatedTimeRecordsView
      projectGateway={createProjectGatewayStubWith({ getProjects: async () => records.map(({ project }) => project) })}
      timeRecords={createTimeRecordGatewayStub({ getTimeRecords: async () => records.map(({ record }) => record) })}
      onSignOut={vi.fn()}
      onAuthenticationRequired={vi.fn()}
    />)
  }
})
