// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it, vi, type Mock } from 'vitest'
import { TimeRecorderSession } from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecorderSession'
import type { TimeRecordService } from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecordService'
import { deferred } from '../../test/deferred'
import { presentedRecord, timestamp } from '../../test/timeRecords'

const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
const 開始時刻 = timestamp('2026-08-01T09:00:00Z')
const 終了時刻 = timestamp('2026-08-01T10:30:00Z')
const 記録 = presentedRecord(記録ID, 開始時刻)
const 終了済み記録 = presentedRecord(記録ID, 開始時刻, 終了時刻)

describe('TimeRecorderSession', () => {
  let getTimeRecords: Mock<TimeRecordService['getTimeRecords']>
  let startTimeRecord: Mock<TimeRecordService['startTimeRecord']>
  let endTimeRecord: Mock<TimeRecordService['endTimeRecord']>
  let session: TimeRecorderSession

  beforeEach(() => {
    getTimeRecords = vi.fn(async () => [])
    startTimeRecord = vi.fn(async () => 記録)
    endTimeRecord = vi.fn(async () => 終了済み記録)
    session = new TimeRecorderSession()
    session.connect({ getTimeRecords, startTimeRecord, endTimeRecord })
  })

  describe('開始応答を待っているとき', () => {
    let response: ReturnType<typeof deferred<typeof 記録>>
    let operation: Promise<void>

    beforeEach(() => {
      response = deferred<typeof 記録>()
      startTimeRecord.mockReturnValueOnce(response.promise)
      operation = session.startTimeRecord()
    })

    it('追加の開始要求を送りません', async () => {
      await session.startTimeRecord()
      startTimeRecord.should.have.callCount(1)

      response.resolve(記録)
      await operation
    })

    it('開始要求が成功した後は、その記録の終了を要求できます', async () => {
      response.resolve(記録)
      await operation

      await session.endTimeRecord()

      endTimeRecord.should.have.been.calledOnceWith(記録.record)
    })

    it('開始失敗後に空の一覧を確認すると、もう一度開始できます', async () => {
      response.reject(new Error('開始失敗'))
      await operation.should.rejects.toThrow('開始失敗')

      await session.startTimeRecord()

      startTimeRecord.should.have.callCount(2)
    })
  })

  describe('終了応答を待っているとき', () => {
    let response: ReturnType<typeof deferred<typeof 終了済み記録>>
    let operation: Promise<void>

    beforeEach(async () => {
      await session.startTimeRecord()
      response = deferred<typeof 終了済み記録>()
      endTimeRecord.mockReturnValueOnce(response.promise)
      operation = session.endTimeRecord()
    })

    it('追加の開始・終了要求を送りません', async () => {
      await session.startTimeRecord()
      await session.endTimeRecord()
      startTimeRecord.should.have.callCount(1)
      endTimeRecord.should.have.been.calledOnceWith(記録.record)

      response.resolve(終了済み記録)
      await operation
    })

    it('終了要求が成功した後は、新しい記録の開始を要求できます', async () => {
      response.resolve(終了済み記録)
      await operation

      await session.startTimeRecord()

      startTimeRecord.should.have.callCount(2)
    })

    it('終了失敗後に記録中の一覧を確認すると、もう一度その記録を終了できます', async () => {
      getTimeRecords.mockResolvedValue([記録])
      response.reject(new Error('終了失敗'))
      await operation.should.rejects.toThrow('終了失敗')

      await session.endTimeRecord()

      endTimeRecord.mock.calls.should.deep.equal([[記録.record], [記録.record]])
    })
  })

  describe.each([
    {
      操作名: '開始',
      直前の記録: 終了済み記録,
      再取得する記録: 記録,
      再取得後の終了対象: 記録.record,
      操作: () => session.startTimeRecord(),
      要求: () => startTimeRecord,
      次の操作: () => session.endTimeRecord(),
      次の要求: () => endTimeRecord,
      次の要求の引数: [[記録.record]],
    },
    {
      操作名: '終了',
      直前の記録: 記録,
      再取得する記録: 終了済み記録,
      再取得後の終了対象: null,
      操作: () => session.endTimeRecord(),
      要求: () => endTimeRecord,
      次の操作: () => session.startTimeRecord(),
      次の要求: () => startTimeRecord,
      次の要求の引数: [[]],
    },
  ])('$操作名 に失敗したとき', ({ 直前の記録, 再取得する記録, 再取得後の終了対象, 操作, 要求, 次の操作, 次の要求, 次の要求の引数 }) => {
    const 操作失敗 = new Error('操作失敗')
    const 一覧取得失敗 = new Error('一覧取得失敗')

    beforeEach(async () => {
      getTimeRecords.mockResolvedValueOnce([直前の記録])
      await session.loadTimeRecords()
      要求().mockRejectedValueOnce(操作失敗)
    })

    it('一覧を再取得できたら、呼び出し元に操作時のエラーを返します', async () => {
      getTimeRecords.mockResolvedValueOnce([再取得する記録])

      await 操作().should.rejects.toBe(操作失敗)
    })

    it('一覧を再取得できたら、その一覧と終了対象を反映します', async () => {
      getTimeRecords.mockResolvedValueOnce([再取得する記録])

      await 操作().should.rejects.toBe(操作失敗)

      getTimeRecords.should.have.callCount(2)
      session.getSnapshot().state.records.should.toStrictEqual([再取得する記録])
      session.getSnapshot().state.should.have.property('endTarget', 再取得後の終了対象)
    })

    it('一覧の再取得にも失敗したら、呼び出し元に一覧取得時のエラーを返します', async () => {
      getTimeRecords.mockRejectedValueOnce(一覧取得失敗)

      await 操作().should.rejects.toBe(一覧取得失敗)
    })

    describe('一覧の再取得にも失敗したとき', () => {
      beforeEach(async () => {
        getTimeRecords.mockRejectedValue(一覧取得失敗)
        await 操作().should.rejects.toThrow()
      })

      it('直前の一覧を残し、最新状態を未確認にします', () => {
        session.getSnapshot().state.records.should.toStrictEqual([直前の記録])
        session.getSnapshot().should.have.property('isStateUnconfirmed', true)
        session.getSnapshot().should.have.property('isBusy', false)
      })

      it('未確認の間は新たな開始・終了や自動再取得を要求しません', async () => {
        await session.startTimeRecord()
        await session.endTimeRecord()

        要求().should.have.callCount(1)
        次の要求().should.have.callCount(0)
        getTimeRecords.should.have.callCount(2)
      })

      it('手動再取得で記録の状態を確認すると、一覧と終了対象を復元します', async () => {
        getTimeRecords.mockResolvedValueOnce([再取得する記録])

        await session.reloadTimeRecords()

        session.getSnapshot().state.records.should.toStrictEqual([再取得する記録])
        session.getSnapshot().state.should.have.property('endTarget', 再取得後の終了対象)
        session.getSnapshot().should.have.property('isStateUnconfirmed', false)
      })

      it('手動再取得で状態を確認した後は、記録に応じて次の操作ができます', async () => {
        getTimeRecords.mockResolvedValueOnce([再取得する記録])
        await session.reloadTimeRecords()

        await 次の操作()

        次の要求().mock.calls.should.deep.equal(次の要求の引数)
      })
    })
  })

  describe('開始要求と一覧の再取得に失敗したとき', () => {
    beforeEach(async () => {
      getTimeRecords.mockResolvedValueOnce([終了済み記録])
      await session.loadTimeRecords()
      startTimeRecord.mockRejectedValueOnce(new Error('開始失敗'))
      getTimeRecords.mockRejectedValue(new Error('一覧取得失敗'))
      await session.startTimeRecord().should.rejects.toThrow('一覧取得失敗')
    })

    it('手動で空の一覧を確認した直後に開始を一度要求できます', async () => {
      getTimeRecords.mockResolvedValueOnce([])

      await session.reloadTimeRecords()
      await session.startTimeRecord()

      startTimeRecord.should.have.callCount(2)
    })

    it('手動再取得にも失敗すると直前の一覧と未確認状態を保ちます', async () => {
      await session.reloadTimeRecords().should.rejects.toThrow('一覧取得失敗')

      session.getSnapshot().state.records.should.toStrictEqual([終了済み記録])
      session.getSnapshot().should.have.property('isStateUnconfirmed', true)
      session.getSnapshot().should.have.property('isBusy', false)
      getTimeRecords.should.have.callCount(3)
    })
  })

  it('手動再取得の応答を待つ間は重複した再取得の要求を送りません', async () => {
    await session.loadTimeRecords()
    const response = deferred<(typeof 記録)[]>()
    getTimeRecords.mockReturnValueOnce(response.promise)

    const 再取得 = session.reloadTimeRecords()
    const 重複再取得 = session.reloadTimeRecords()
    getTimeRecords.should.have.callCount(2)

    response.resolve([])
    await Promise.all([再取得, 重複再取得])
  })

  describe('初回一覧の応答を待っているとき', () => {
    let response: ReturnType<typeof deferred<(typeof 記録)[]>>
    let 初回取得: Promise<void>

    beforeEach(() => {
      response = deferred<(typeof 記録)[]>()
      getTimeRecords.mockReturnValueOnce(response.promise)
      初回取得 = session.loadTimeRecords()
    })

    it('開始と再取得に失敗すると、遅れて届いた古い初回一覧で未確認状態を解除しません', async () => {
      startTimeRecord.mockRejectedValueOnce(new Error('開始失敗'))
      getTimeRecords.mockRejectedValueOnce(new Error('一覧取得失敗'))
      await session.startTimeRecord().should.rejects.toThrow('一覧取得失敗')

      response.resolve([])
      await 初回取得
      await session.startTimeRecord()

      session.getSnapshot().should.have.property('isStateUnconfirmed', true)
      startTimeRecord.should.have.callCount(1)
    })

    it('手動再取得だけが失敗した場合、初回一覧に新たに開始した記録を加えます', async () => {
      getTimeRecords.mockRejectedValueOnce(new Error('一覧取得失敗'))
      await session.reloadTimeRecords().should.rejects.toThrow('一覧取得失敗')
      await session.startTimeRecord()

      response.resolve([])
      await 初回取得

      session.getSnapshot().state.records.should.toStrictEqual([記録])
      session.getSnapshot().state.should.have.property('endTarget', 記録.record)
    })

    describe('初回一覧より前に記録を開始したとき', () => {
      const 過去の記録 = presentedRecord('以前の記録', 開始時刻, 終了時刻)

      beforeEach(async () => {
        await session.startTimeRecord()
        response.resolve([過去の記録])
        await 初回取得
      })

      it('古い初回一覧に過去の記録と新しい記録が残り、新しい記録が終了対象になります', () => {
        session.getSnapshot().state.should.toStrictEqual({
          records: [過去の記録, 記録],
          endTarget: 記録.record,
          displayedRecord: 記録,
        })
      })

      it('古い一覧を受け取った後でも開始した記録を指定して終了できます', async () => {
        await session.endTimeRecord()

        endTimeRecord.should.have.been.calledOnceWith(記録.record)
      })
    })
  })

  it.each([
    { 名称: 'プロジェクト未指定', project: undefined },
    { 名称: 'プロジェクト指定', project: new Project('プロジェクトA') },
  ])('$名称 で記録中にもう一度開始しても、最初の記録だけが残ります', async ({ project }) => {
    session.selectProject(project)
    await session.startTimeRecord()
    startTimeRecord.mockResolvedValueOnce(presentedRecord('別の記録', 終了時刻))

    await session.startTimeRecord()

    startTimeRecord.should.have.callCount(1)
    session.getSnapshot().state.records.should.toStrictEqual([記録])
  })

  it('サービスの切断後に古い一覧と開始失敗が届いても、一覧を変更せず再取得も行いません', async () => {
    const 一覧の応答 = deferred<(typeof 記録)[]>()
    const 開始の応答 = deferred<typeof 記録>()
    const 開始失敗 = new Error('開始失敗')
    getTimeRecords.mockReturnValueOnce(一覧の応答.promise)
    startTimeRecord.mockReturnValueOnce(開始の応答.promise)
    const 一覧取得 = session.loadTimeRecords()
    const 開始操作 = session.startTimeRecord()

    session.close()
    一覧の応答.resolve([記録])
    await 一覧取得
    開始の応答.reject(開始失敗)
    await 開始操作.should.rejects.toBe(開始失敗)

    session.getSnapshot().state.records.should.toStrictEqual([])
    session.getSnapshot().controls.should.toStrictEqual({ canChangeRecord: true, canReload: true, notice: null })
    getTimeRecords.should.have.callCount(1)
  })

  it('記録中でなければ終了を要求しません', async () => {
    await session.endTimeRecord()

    endTimeRecord.should.have.callCount(0)
  })

  it('終了の通信に失敗しても、再取得で終了を確認すると一覧と操作欄に同じ終了時刻を反映します', async () => {
    const project = new Project('プロジェクトA')
    const 終了失敗 = new Error('終了通信の失敗')
    session.selectProject(project)
    await session.loadTimeRecords()
    await session.startTimeRecord()
    session.getSnapshot().state.should.have.property('displayedRecord', 記録)
    endTimeRecord.mockRejectedValueOnce(終了失敗)
    getTimeRecords.mockResolvedValueOnce([終了済み記録])

    await session.endTimeRecord().should.rejects.toBe(終了失敗)

    endTimeRecord.should.have.been.calledOnceWith(記録.record)
    getTimeRecords.should.have.callCount(2)
    session.getSnapshot().state.records.should.toStrictEqual([終了済み記録])
    session.getSnapshot().state.should.have.property('endTarget', null)
    session.getSnapshot().state.should.have.property('displayedRecord', 終了済み記録)
  })
})
