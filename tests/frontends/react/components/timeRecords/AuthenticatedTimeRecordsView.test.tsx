import { fireEvent, render, screen } from '@testing-library/react'
import type { ComponentProps } from 'react'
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

vi.mock('../../../../../src/frontends/react/src/components/projects/ProjectRegistrationDialog', () => ({
  /** 画面からの利用を観測するため、既定エクスポートを差し替えるコンポーネント。 */
  default: vi.fn(() => null)
}))
vi.mock('../../../../../src/frontends/react/src/components/projects/ProjectTabs', () => ({
  /** 画面からの利用を観測するため、既定エクスポートを差し替えるコンポーネント。 */
  default: vi.fn(() => null)
}))
vi.mock('../../../../../src/frontends/react/src/components/timeRecords/TimeRecorderView', () => ({
  /** 記録画面への接続を観測するために差し替えるコンポーネント。 */
  TimeRecorderView: vi.fn(() => null)
}))
vi.mock('../../../../../src/frontends/react/src/presentation/projects/useProjectTabs')
vi.mock('../../../../../src/frontends/react/src/presentation/timeRecords/useTimeRecorder')

describe('AuthenticatedTimeRecordsView', () => {
  /** プロジェクトの選択・登録状態をケースごとに指定するフックの戻り値。 */
  let tabs: ReturnType<typeof useProjectTabs>
  /** 未指定タブの操作パネルへ渡す記録状態と操作。 */
  let recorder: ReturnType<typeof useTimeRecorder>
  /** タブに表示し、選択にも使う同一のプロジェクト。 */
  const プロジェクト = new Project('プロジェクトA')
  /** 記録中の状態を子画面へ渡すための作業記録。 */
  const 記録 = TimeRecord.start('record', Temporal.Instant.from('2026-08-01T09:00:00Z'))

  beforeEach(() => {
    vi.clearAllMocks()
    tabs = {
      projects: [プロジェクト],
      isListUnconfirmed: false,
      selectedProject: null,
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
    /** 記録フックへ渡されるセッションのサービス。 */
    const timeRecords = createTimeRecordGatewayStub()

    記録画面を表示する({ timeRecords })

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
      /** 認証中の利用者のプロジェクト一覧。 */
      projects: tabs.projects,
      /** 選択中のプロジェクト。「未指定」のタブでは null。 */
      selectedProject: プロジェクト,
      /** 利用者がプロジェクト追加を選んだときの通知先。 */
      onAddProject: tabs.registration.open,
      /** タブを選んだときにプロジェクトまたは「未指定」の null を受け取る。 */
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
      /** 追加ダイアログの入力欄に保持するプロジェクト名。 */
      projectName: '下書き',
      /** 登録要求が失敗し、ダイアログでエラーを表示するときに真。 */
      isRegistrationFailed: true,
      /** 入力欄の内容が変更されたときに新しい名前を受け取る。 */
      onProjectNameChange: tabs.registration.changeName,
      /** 利用者がダイアログで登録を選んだときの通知先。 */
      onRegister: tabs.registration.register,
      /** 利用者がダイアログでキャンセルを選んだときの通知先。 */
      onCancel: tabs.registration.cancel,
    }])
  })

  it('登録で再認証が必要になると親へ通知します', () => {
    vi.mocked(useProjectTabs).mockReturnValue({ ...tabs, registration: { ...tabs.registration, isAuthenticationRequired: true } })
    /** 再認証が必要になったセッションを受け取る通知モック。 */
    const onAuthenticationRequired = vi.fn()
    /** 再認証の発生元として親へ引き渡すサービス。 */
    const timeRecords = createTimeRecordGatewayStub()

    記録画面を表示する({ timeRecords, onAuthenticationRequired })

    onAuthenticationRequired.should.have.been.calledOnceWith(timeRecords)
  })

  it('ログアウトボタンを押すと親から受け取った操作を呼びます', () => {
    /** ログアウトボタンのクリックを受け取る親側のモック。 */
    const onSignOut = vi.fn()
    記録画面を表示する({ onSignOut })

    fireEvent.click(screen.getByRole('button', { name: 'ログアウト' }))

    onSignOut.should.have.callCount(1)
  })

  /**
   * テスト用の取得先と通知先を渡してログイン後の画面を描画します。
   * 記録サービスまたは通知先はケースで差し替えられます。
   */
  function 記録画面を表示する(
    { timeRecords = createTimeRecordGatewayStub(), onSignOut = vi.fn(), onAuthenticationRequired = vi.fn() }: Partial<Pick<ComponentProps<typeof AuthenticatedTimeRecordsView>, 'timeRecords' | 'onSignOut' | 'onAuthenticationRequired'>> = {},
  ) {
    render(<AuthenticatedTimeRecordsView
      projectGateway={createProjectGatewayStub()}
      timeRecords={timeRecords}
      onSignOut={onSignOut}
      onAuthenticationRequired={onAuthenticationRequired}
    />)
  }
})
