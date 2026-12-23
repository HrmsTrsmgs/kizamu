import { fireEvent, render, screen } from '@testing-library/react'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import ProjectRegistrationDialog from '../../../../../../src/frontends/typescript/react/src/components/projects/ProjectRegistrationDialog'
import ProjectTabs from '../../../../../../src/frontends/typescript/react/src/components/projects/ProjectTabs'
import AuthenticatedTimeRecordsView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/AuthenticatedTimeRecordsView'
import { TimeRecorderView } from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecorderView'
import { useProjectTabs } from '../../../../../../src/frontends/typescript/react/src/presentation/projects/useProjectTabs'
import { useTimeRecorder } from '../../../../../../src/frontends/typescript/react/src/presentation/timeRecords/useTimeRecorder'
import { createTimeRecordGatewayStub } from '../../test/createTimeRecordGatewayStub'
import { createProjectGatewayStub } from '../../test/createProjectGatewayStub'

vi.mock('../../../../../../src/frontends/typescript/react/src/components/projects/ProjectRegistrationDialog', () => ({
  /** 登録ダイアログの表示条件と入力状態・操作の受け渡しを観測する代役。 */
  default: vi.fn(() => null)
}))
vi.mock('../../../../../../src/frontends/typescript/react/src/components/projects/ProjectTabs', () => ({
  /** プロジェクトタブの状態・操作の受け渡しを観測する代役。 */
  default: vi.fn(() => null)
}))
vi.mock('../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecorderView', () => ({
  /** 記録画面の表示条件と記録状態・操作の受け渡しを観測する代役。 */
  TimeRecorderView: vi.fn(() => null)
}))
vi.mock('../../../../../../src/frontends/typescript/react/src/presentation/projects/useProjectTabs')
vi.mock('../../../../../../src/frontends/typescript/react/src/presentation/timeRecords/useTimeRecorder')

describe('AuthenticatedTimeRecordsView', () => {
  /** プロジェクトの選択・登録状態をケースごとに指定するフックの戻り値。 */
  let tabs: ReturnType<typeof useProjectTabs>
  /** 未指定タブの操作パネルへ渡す記録状態と操作。 */
  let recorder: Omit<ReturnType<typeof useTimeRecorder>, 'recordsFor' | 'activeRecordFor' | 'endRecording' | 'startRecordingFor'>
  /** タブに表示し、選択にも使う同一のプロジェクト。 */
  const プロジェクト = new Project('プロジェクトA')
  /** 記録中の状態を子画面へ渡すための作業記録。 */
  const 記録 = TimeRecord.start('record', Temporal.Instant.from('2026-08-01T09:00:00Z'))

  beforeEach(() => {
    vi.clearAllMocks()
    tabs = {
      tabs: [null, プロジェクト],
      isListUnconfirmed: false,
      selectedProject: null,
      selectProject: vi.fn(),
      getAdjacentTabIndex: vi.fn(),
      registration: {
        isOpen: false, isRegistrationFailed: false, isAuthenticationRequired: false, projectName: '下書き', open: vi.fn(), changeName: vi.fn(), register: vi.fn(), cancel: vi.fn(),
      },
    }
    recorder = {
      records: [記録], activeRecord: 記録, canOperate: true, isStateUnconfirmed: false, isAuthenticationRequired: false, toggleRecording: vi.fn(),
    }
    vi.mocked(useTimeRecorder).mockReturnValue({ ...recorder, recordsFor: vi.fn(() => []), activeRecordFor: vi.fn(() => null), endRecording: vi.fn(), startRecordingFor: vi.fn() })
  })

  describe('未指定タブを選択した初期画面', () => {
    /** ログイン中のサービスと親への操作の通知先。 */
    let sessionBindings: ReturnType<typeof arrangeView>

    beforeEach(() => {
      sessionBindings = arrangeView()
    })

    it('記録フックへ渡された記録サービスを引き渡します', () => {
      vi.mocked(useTimeRecorder).should.have.been.calledOnceWith(sessionBindings.timeRecords)
    })

    it('未指定では記録画面へ状態と操作を渡します', () => {
      vi.mocked(TimeRecorderView).mock.calls.map(([props]) => props).should.toStrictEqual([recorder])
    })

    it('記録中の記録がないプロジェクトはタブへ記録中でないと伝えます', () => {
      const [props] = vi.mocked(ProjectTabs).mock.calls[0]
      props.hasActiveRecord(プロジェクト).should.equal(false)
    })

    it('追加画面が閉じている場合は登録ダイアログを配置しません', () => {
      vi.mocked(ProjectRegistrationDialog).should.have.callCount(0)
    })

    it('ログアウトボタンを押すと親から受け取った操作を呼びます', () => {
      fireEvent.click(screen.getByRole('button', { name: 'ログアウト' }))

      sessionBindings.onSignOut.should.have.callCount(1)
    })
  })

  it('選択されたプロジェクトの関連付けが未実装であることを表示します', () => {
    arrangeView({ selectedProject: プロジェクト })

    screen.getByText('プロジェクトへの記録の関連付けは未実装です。').should.toBeInTheDocument()
    vi.mocked(TimeRecorderView).should.have.callCount(0)
  })

  it('タブへ表示順と選択状態と移動先を求める操作を渡します', () => {
    arrangeView({ selectedProject: プロジェクト })

    vi.mocked(ProjectTabs).mock.calls.map(([props]) => props).should.toStrictEqual([{
      tabs: tabs.tabs,
      selectedProject: プロジェクト,
      getAdjacentTabIndex: tabs.getAdjacentTabIndex,
      onAddProject: tabs.registration.open,
      /** タブを選んだときにプロジェクトまたは「未指定」の null を受け取る。 */
      onSelectProject: tabs.selectProject,
      /** 各プロジェクトに記録中の記録があるかを調べる。 */
      hasActiveRecord: expect.any(Function),
    }])
  })

  it('登録に失敗して追加画面が開いている場合は登録ダイアログへ失敗状態・下書き・操作を渡します', () => {
    arrangeViewWithRegistration({ isOpen: true, isRegistrationFailed: true })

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
    /** 再認証の発生元のサービスと親への通知先。 */
    const { timeRecords, onAuthenticationRequired } = arrangeViewWithRegistration({ isAuthenticationRequired: true })

    onAuthenticationRequired.should.have.been.calledOnceWith(timeRecords)
  })

  /**
   * 指定の登録ダイアログの状態を反映したログイン済み画面を用意します。
   * @param overrides 既定の登録ダイアログの状態から変更する条件。
   * @returns 描画に使用した記録サービスと、親への通知を観測する代役。
   */
  function arrangeViewWithRegistration(overrides: Partial<typeof tabs.registration>) {
    return arrangeView({ registration: { ...tabs.registration, ...overrides } })
  }

  /**
   * 指定のタブ状態を持ち、記録サービスと親への通知を観測できるログイン済み画面を用意します。
   * @param overrides フックの既定のタブ状態からこのケースで変更する条件。
   * @returns 記録サービスと、ログアウト・認証切れの通知を観測する代役。
   */
  function arrangeView(overrides: Partial<typeof tabs> = {}) {
    vi.mocked(useProjectTabs).mockReturnValue({ ...tabs, ...overrides })
    /** 記録フックへ渡すセッションのサービス。 */
    const timeRecords = createTimeRecordGatewayStub()
    /** ログアウト通知を観測する代役。 */
    const onSignOut = vi.fn()
    /** 認証が必要になったセッションを観測する代役。 */
    const onAuthenticationRequired = vi.fn()
    render(<AuthenticatedTimeRecordsView
      projectGateway={createProjectGatewayStub()}
      timeRecords={timeRecords}
      onSignOut={onSignOut}
      onAuthenticationRequired={onAuthenticationRequired}
    />)
    return { timeRecords, onSignOut, onAuthenticationRequired }
  }
})
