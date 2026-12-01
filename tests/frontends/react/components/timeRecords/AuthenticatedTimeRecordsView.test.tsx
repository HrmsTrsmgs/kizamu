import { fireEvent, render, screen } from '@testing-library/react'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it, vi } from 'vitest'
import ProjectRegistrationDialog from '../../../../../src/frontends/react/src/components/projects/ProjectRegistrationDialog'
import ProjectTabs from '../../../../../src/frontends/react/src/components/projects/ProjectTabs'
import AuthenticatedTimeRecordsView from '../../../../../src/frontends/react/src/components/timeRecords/AuthenticatedTimeRecordsView'
import { TimeRecorderView } from '../../../../../src/frontends/react/src/components/timeRecords/TimeRecorderView'
import { useProjectTabs } from '../../../../../src/frontends/react/src/presentation/projects/useProjectTabs'
import { useTimeRecorder } from '../../../../../src/frontends/react/src/presentation/timeRecords/useTimeRecorder'
import { createTimeRecordGatewayStub } from '../../test/createTimeRecordGatewayStub'
import { createProjectGatewayStub } from '../../test/createProjectGatewayStub'

vi.mock('../../../../../src/frontends/react/src/components/projects/ProjectRegistrationDialog', () => ({ default: vi.fn(() => null) }))
vi.mock('../../../../../src/frontends/react/src/components/projects/ProjectTabs', () => ({ default: vi.fn(() => null) }))
vi.mock('../../../../../src/frontends/react/src/components/timeRecords/TimeRecorderView', () => ({ TimeRecorderView: vi.fn(() => null) }))
vi.mock('../../../../../src/frontends/react/src/presentation/projects/useProjectTabs')
vi.mock('../../../../../src/frontends/react/src/presentation/timeRecords/useTimeRecorder')

describe('AuthenticatedTimeRecordsView', () => {
  let tabs: ReturnType<typeof useProjectTabs>
  let recorder: ReturnType<typeof useTimeRecorder>
  const プロジェクト = new Project('プロジェクトA')
  const 記録 = TimeRecord.start('record', Temporal.Instant.from('2026-08-01T09:00:00Z'))

  beforeEach(() => {
    vi.clearAllMocks()
    tabs = {
      projects: [プロジェクト],
      isListUnconfirmed: false,
      selectedProject: undefined,
      selectProject: vi.fn(),
      registration: {
        isOpen: false, isRegistrationFailed: false, isAuthenticationRequired: false, projectName: '下書き', open: vi.fn(), changeName: vi.fn(), register: vi.fn(), cancel: vi.fn(),
      },
    }
    recorder = {
      records: [記録], activeRecord: 記録, canOperate: true, isStateUnconfirmed: false, isAuthenticationRequired: false, toggleRecording: vi.fn(),
    }
    vi.mocked(useProjectTabs).mockReturnValue(tabs)
    vi.mocked(useTimeRecorder).mockReturnValue(recorder)
  })

  it('渡された記録サービスを使い未指定では記録画面へ状態と操作を渡します', () => {
    const timeRecords = createTimeRecordGatewayStub()

    render(<AuthenticatedTimeRecordsView projectGateway={createProjectGatewayStub()} timeRecords={timeRecords} onSignOut={vi.fn()} onAuthenticationRequired={vi.fn()} />)

    vi.mocked(useTimeRecorder).should.have.been.calledOnceWith(timeRecords)
    vi.mocked(TimeRecorderView).mock.calls.map(([props]) => props).should.toStrictEqual([recorder])
  })

  it('選択されたプロジェクトの関連付けが未実装であることを表示します', () => {
    vi.mocked(useProjectTabs).mockReturnValue({ ...tabs, selectedProject: プロジェクト })

    記録画面を表示する()

    screen.getByText('プロジェクトへの記録の関連付けは未実装です。').should.toBeInTheDocument()
    vi.mocked(TimeRecorderView).should.have.callCount(0)
  })

  it('タブへ登録済みのプロジェクトと選択状態と操作を渡します', () => {
    vi.mocked(useProjectTabs).mockReturnValue({ ...tabs, selectedProject: プロジェクト })

    記録画面を表示する()

    vi.mocked(ProjectTabs).mock.calls.map(([props]) => props).should.toStrictEqual([{
      projects: tabs.projects,
      selectedProject: プロジェクト,
      onAddProject: tabs.registration.open,
      onSelectProject: tabs.selectProject,
    }])
  })

  it('追加画面が閉じている場合は登録ダイアログを配置しません', () => {
    記録画面を表示する()

    vi.mocked(ProjectRegistrationDialog).should.have.callCount(0)
  })

  it('追加画面が開いている場合は登録ダイアログへ下書きと操作を渡します', () => {
    vi.mocked(useProjectTabs).mockReturnValue({ ...tabs, registration: { ...tabs.registration, isOpen: true, isRegistrationFailed: true } })

    記録画面を表示する()

    vi.mocked(ProjectRegistrationDialog).mock.calls.map(([props]) => props).should.toStrictEqual([{
      projectName: '下書き',
      isRegistrationFailed: true,
      onProjectNameChange: tabs.registration.changeName,
      onRegister: tabs.registration.register,
      onCancel: tabs.registration.cancel,
    }])
  })

  it('登録で再認証が必要になると親へ通知します', () => {
    vi.mocked(useProjectTabs).mockReturnValue({ ...tabs, registration: { ...tabs.registration, isAuthenticationRequired: true } })
    const onAuthenticationRequired = vi.fn()
    const timeRecords = createTimeRecordGatewayStub()

    render(<AuthenticatedTimeRecordsView projectGateway={createProjectGatewayStub()} timeRecords={timeRecords} onSignOut={vi.fn()} onAuthenticationRequired={onAuthenticationRequired} />)

    onAuthenticationRequired.should.have.been.calledOnceWith(timeRecords)
  })

  it('ログアウトボタンを押すと親から受け取った操作を呼びます', () => {
    const onSignOut = vi.fn()
    記録画面を表示する(onSignOut)

    fireEvent.click(screen.getByRole('button', { name: 'ログアウト' }))

    onSignOut.should.have.callCount(1)
  })

  function 記録画面を表示する(onSignOut = vi.fn()) {
    render(<AuthenticatedTimeRecordsView projectGateway={createProjectGatewayStub()} timeRecords={createTimeRecordGatewayStub()} onSignOut={onSignOut} onAuthenticationRequired={vi.fn()} />)
  }
})
