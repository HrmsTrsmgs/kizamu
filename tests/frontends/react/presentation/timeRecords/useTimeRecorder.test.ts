import { act, renderHook, waitFor } from '@testing-library/react'
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it } from 'vitest'
import { createTimeRecordServiceMock } from '../../test/createTimeRecordServiceMock'
import type { TimeRecordService } from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecordService'
import { useTimeRecorder } from '../../../../../src/frontends/react/src/presentation/timeRecords/useTimeRecorder'
import { deferred } from '../../test/deferred'
import { presentedRecord, timestamp } from '../../test/timeRecords'

const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
const 次の記録ID = '019cdeac-b600-7000-8000-000000000002'
const 開始時刻 = timestamp('2026-08-01T09:00:00Z')
const 終了時刻 = timestamp('2026-08-01T10:30:00Z')
const 記録 = presentedRecord(記録ID, 開始時刻)
const 終了済み記録 = presentedRecord(記録ID, 開始時刻, 終了時刻)

describe('useTimeRecorder', () => {
  let service: ReturnType<typeof createTimeRecordServiceMock>

  beforeEach(() => {
    service = createTimeRecordServiceMock(記録, 終了済み記録)
  })

  it('同じイベント内で記録の開始を二度要求しても、開始要求は一度だけ送ります', async () => {
    const response = deferred<typeof 記録>()
    service.startTimeRecord.mockReturnValueOnce(response.promise)
    const { result: tested } = renderRecorder()
    let operation = Promise.resolve()

    act(() => {
      operation = tested.current.startTimeRecord()
      void tested.current.startTimeRecord()
    })

    service.startTimeRecord.should.have.callCount(1)
    await act(async () => {
      response.resolve(記録)
      await operation
    })
  })

  describe('初期一覧に終了済みと記録中の記録があるとき', () => {
    const 一覧の記録中の記録 = presentedRecord(次の記録ID, 開始時刻)

    beforeEach(() => {
      service.getTimeRecords.mockResolvedValue([終了済み記録, 一覧の記録中の記録])
    })

    it('初期化時に作業記録の一覧を一度だけ要求します', async () => {
      const { result: tested } = renderRecorder()

      await waitFor(() => tested.current.state.records.should.have.lengthOf(2))
      service.getTimeRecords.should.have.callCount(1)
    })

    it('初回一覧に終了済みと記録中の作業があると、両方を一覧に載せ、記録中の作業を終了対象にします', async () => {
      const { result: tested } = renderRecorder()

      await waitFor(() => tested.current.state.records.should.toStrictEqual([終了済み記録, 一覧の記録中の記録]))
      tested.current.state.should.have.property('endTarget', 一覧の記録中の記録.record)
    })
  })

  it('待機中に記録を操作すると開始を要求し、応答の記録を一覧・操作欄・終了対象に反映します', async () => {
    const { result: tested } = renderRecorder()

    await act(() => tested.current.toggleRecording())

    service.startTimeRecord.should.have.callCount(1)
    tested.current.state.should.toStrictEqual({
      records: [記録], endTarget: 記録.record, displayedRecord: 記録,
    })
  })

  it('記録の開始応答を待つ間にプロジェクトを切り替えても、応答の記録は開始元のプロジェクトの終了対象になります', async () => {
    const プロジェクトA = new Project('プロジェクトA')
    const 応答 = deferred<typeof 記録>()
    service.startTimeRecord.mockReturnValue(応答.promise)
    const { result: tested } = renderRecorder()
    await waitFor(() => service.getTimeRecords.should.have.callCount(1))

    act(() => tested.current.selectProject(プロジェクトA))
    let 開始操作 = Promise.resolve()
    act(() => { 開始操作 = tested.current.startTimeRecord() })
    act(() => tested.current.selectProject(undefined))
    await act(async () => {
      応答.resolve(記録)
      await 開始操作
    })

    tested.current.state.records.should.deep.equal([記録])
    tested.current.state.should.have.property('endTarget', null)
    act(() => tested.current.selectProject(プロジェクトA))
    tested.current.state.should.have.property('endTarget', 記録.record)
  })

  it('プロジェクトBの開始応答を待つ間はAの終了要求を送らず、応答後はAの記録を指定して終了を要求できます', async () => {
    const プロジェクトA = new Project('プロジェクトA')
    const プロジェクトB = new Project('プロジェクトB')
    const Bの開始応答 = deferred<typeof 記録>()
    const { result: tested } = renderRecorder()

    act(() => tested.current.selectProject(プロジェクトA))
    await act(() => tested.current.startTimeRecord())
    act(() => tested.current.selectProject(プロジェクトB))
    service.startTimeRecord.mockReturnValueOnce(Bの開始応答.promise)
    let Bの開始操作 = Promise.resolve()
    act(() => { Bの開始操作 = tested.current.startTimeRecord() })
    service.startTimeRecord.should.have.callCount(2)

    act(() => tested.current.selectProject(プロジェクトA))
    tested.current.state.should.have.property('endTarget', 記録.record)
    await act(() => tested.current.endTimeRecord())
    service.endTimeRecord.should.have.callCount(0)

    await act(async () => {
      Bの開始応答.resolve(presentedRecord(次の記録ID, 終了時刻))
      await Bの開始操作
    })
    await act(() => tested.current.endTimeRecord())

    service.endTimeRecord.should.have.been.calledOnceWith(記録.record)
  })

  it('Aで記録を開始して未開始のBを選んだ後に空の初回一覧が届いても、Aに戻ってその記録だけを終了できます', async () => {
    const プロジェクトA = new Project('プロジェクトA')
    const プロジェクトB = new Project('プロジェクトB')
    const 応答 = deferred<(typeof 記録)[]>()
    service.getTimeRecords.mockReturnValueOnce(応答.promise)
    const { result: tested } = renderRecorder()

    act(() => tested.current.selectProject(プロジェクトA))
    await act(() => tested.current.startTimeRecord())
    act(() => tested.current.selectProject(プロジェクトB))

    await act(async () => {
      応答.resolve([])
      await 応答.promise
    })

    tested.current.state.should.have.property('endTarget', null)
    await act(() => tested.current.endTimeRecord())
    service.endTimeRecord.should.have.callCount(0)

    act(() => tested.current.selectProject(プロジェクトA))
    await act(() => tested.current.endTimeRecord())

    service.endTimeRecord.should.have.been.calledOnceWith(記録.record)
    tested.current.state.records.should.toStrictEqual([終了済み記録])
  })

  it('記録開始後に別の記録サービスから一覧を取得すると、サーバーで終了した記録を更新し、サーバーから消えた記録を一覧から除きます', async () => {
    const 過去の記録 = presentedRecord(次の記録ID, 開始時刻, 終了時刻)
    service.getTimeRecords.mockResolvedValue([過去の記録])
    const { result: tested, rerender } = renderRecorder()
    await waitFor(() => tested.current.state.records.should.toStrictEqual([過去の記録]))
    await act(() => tested.current.startTimeRecord())

    rerender({
      service: { ...service, getTimeRecords: async () => [終了済み記録] },
    })

    await waitFor(() => tested.current.state.records.should.toStrictEqual([終了済み記録]))
    tested.current.state.should.have.property('endTarget', null)
  })

  it('記録中に操作すると対象の記録を指定して終了を要求し、応答の終了済み記録を一覧と操作欄に反映します', async () => {
    const { result: tested } = await renderStartedRecorder()

    await act(() => tested.current.toggleRecording())

    service.endTimeRecord.should.have.been.calledOnceWith(記録.record)
    tested.current.state.should.toStrictEqual({
      records: [終了済み記録], endTarget: null, displayedRecord: 終了済み記録,
    })
  })

  describe('プロジェクトAとBで順に記録を開始したとき', () => {
    const プロジェクトA = new Project('プロジェクトA')
    const プロジェクトB = new Project('プロジェクトB')
    const Bの記録 = presentedRecord(次の記録ID, 終了時刻)
    let tested: ReturnType<typeof renderRecorder>['result']

    beforeEach(async () => {
      service.startTimeRecord.mockResolvedValueOnce(記録).mockResolvedValueOnce(Bの記録)
      tested = await 二つのプロジェクトで記録を開始する(プロジェクトA, プロジェクトB)
    })

    it('利用者がプロジェクトAの記録の終了応答を待つ間にBを選ぶと、Aだけが終了済みになり、Bの記録は引き続き終了できます', async () => {
      const Aの終了済み記録 = presentedRecord(記録ID, timestamp('2026-08-01T09:01:00Z'), 終了時刻)
      const 応答 = deferred<typeof Aの終了済み記録>()
      service.endTimeRecord.mockReturnValueOnce(応答.promise)

      act(() => tested.current.selectProject(プロジェクトA))
      let 終了操作 = Promise.resolve()
      act(() => { 終了操作 = tested.current.endTimeRecord() })
      service.endTimeRecord.should.have.been.calledOnceWith(記録.record)
      act(() => tested.current.selectProject(プロジェクトB))
      await act(async () => {
        応答.resolve(Aの終了済み記録)
        await 終了操作
      })

      tested.current.state.records.should.toStrictEqual([Aの終了済み記録, Bの記録])
      service.endTimeRecord.mockResolvedValue(presentedRecord(次の記録ID, 終了時刻, timestamp('2026-08-01T10:31:00Z')))
      await act(() => tested.current.endTimeRecord())
      service.endTimeRecord.mock.calls.should.deep.equal([[記録.record], [Bの記録.record]])

      act(() => tested.current.selectProject(プロジェクトA))
      service.endTimeRecord.mockResolvedValue(Aの終了済み記録)
      await act(() => tested.current.endTimeRecord())
      service.endTimeRecord.should.have.callCount(2)
    })

    it('終了通信の失敗を待つ間に別のプロジェクトを選んでも、再取得で確認した終了済み記録の終了は再要求しません', async () => {
      const Bの終了済み記録 = presentedRecord(次の記録ID, 終了時刻, timestamp('2026-08-01T10:31:00Z'))
      const 応答 = deferred<typeof Bの終了済み記録>()
      const 終了失敗 = new Error('終了通信の失敗')
      service.getTimeRecords.mockResolvedValueOnce([記録, Bの終了済み記録])
      service.endTimeRecord.mockReturnValueOnce(応答.promise)

      let Bの終了操作 = Promise.resolve()
      act(() => { Bの終了操作 = tested.current.endTimeRecord() })
      service.endTimeRecord.should.have.been.calledOnceWith(Bの記録.record)
      act(() => tested.current.selectProject(プロジェクトA))
      await act(async () => {
        応答.reject(終了失敗)
        await Bの終了操作.should.rejects.toBe(終了失敗)
      })

      tested.current.state.records.should.toStrictEqual([記録, Bの終了済み記録])

      act(() => tested.current.selectProject(プロジェクトB))
      service.endTimeRecord.mockResolvedValue(Bの終了済み記録)
      await act(() => tested.current.endTimeRecord())

      act(() => tested.current.selectProject(プロジェクトA))
      service.endTimeRecord.mockResolvedValue(終了済み記録)
      await act(() => tested.current.endTimeRecord())

      service.endTimeRecord.mock.calls.should.deep.equal([[Bの記録.record], [記録.record]])
    })
  })

  function renderRecorder() {
    return renderHook<ReturnType<typeof useTimeRecorder>, { service: TimeRecordService }>(
      ({ service }) => useTimeRecorder(service),
      { initialProps: { service } },
    )
  }

  async function renderStartedRecorder() {
    const tested = renderRecorder()
    await act(() => tested.result.current.startTimeRecord())

    return tested
  }

  async function 二つのプロジェクトで記録を開始する(first: Project, second: Project) {
    const { result: tested } = renderRecorder()
    act(() => tested.current.selectProject(first))
    await act(() => tested.current.startTimeRecord())
    act(() => tested.current.selectProject(second))
    await act(() => tested.current.startTimeRecord())

    return tested
  }
})
