// @vitest-environment node
import { Project } from 'kizamu-domain-typescript'
import { beforeEach, describe, it } from 'vitest'
import { createTimeRecordGatewayMock } from '../../test/createTimeRecordGatewayMock'
import { TimeRecorderViewModel } from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecorderViewModel'
import { deferred } from '../../test/deferred'
import { presentedRecord, timestamp } from '../../test/timeRecords'

const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
const 次の記録ID = '019cdeac-b600-7000-8000-000000000002'
const 開始時刻 = timestamp('2026-08-01T09:00:00Z')
const 終了時刻 = timestamp('2026-08-01T10:30:00Z')
const 記録 = presentedRecord(記録ID, 開始時刻)
const 終了済み記録 = presentedRecord(記録ID, 開始時刻, 終了時刻)
const プロジェクトA = new Project('プロジェクトA')
const プロジェクトB = new Project('プロジェクトB')
const Bの記録 = presentedRecord(次の記録ID, 終了時刻)

describe('TimeRecorderViewModel', () => {
  let service: ReturnType<typeof createTimeRecordGatewayMock>
  let tested: TimeRecorderViewModel

  beforeEach(() => {
    service = createTimeRecordGatewayMock(記録, 終了済み記録)
    tested = new TimeRecorderViewModel()
    tested.connect(service)
  })

  it('待機中に記録を操作すると開始を要求します', async () => {
    await tested.toggleRecording()

    service.startTimeRecord.should.have.callCount(1)
  })

  it('記録中に記録を操作すると、その記録の終了を要求します', async () => {
    await tested.startTimeRecord()

    await tested.toggleRecording()

    service.endTimeRecord.should.have.been.calledOnceWith(記録.record)
  })

  it('開始応答を待たず続けて開始を要求しても、開始要求は一度だけ送ります', async () => {
    const response = deferred<typeof 記録>()
    service.startTimeRecord.mockReturnValueOnce(response.promise)

    const operation = tested.startTimeRecord()
    await tested.startTimeRecord()

    service.startTimeRecord.should.have.callCount(1)
    response.resolve(記録)
    await operation
  })

  describe('開始応答を待っているとき', () => {
    let response: ReturnType<typeof deferred<typeof 記録>>
    let operation: Promise<void>

    beforeEach(() => {
      response = deferred<typeof 記録>()
      service.startTimeRecord.mockReturnValueOnce(response.promise)
      operation = tested.startTimeRecord()
    })

    it('開始要求が成功した後は、その記録の終了を要求できます', async () => {
      response.resolve(記録)
      await operation

      await tested.endTimeRecord()

      service.endTimeRecord.should.have.been.calledOnceWith(記録.record)
    })

    it('開始失敗後に空の一覧を確認すると、もう一度開始できます', async () => {
      response.reject(new Error('開始失敗'))
      await operation.should.rejects.toThrow('開始失敗')

      await tested.startTimeRecord()

      service.startTimeRecord.should.have.callCount(2)
    })
  })

  describe('終了応答を待っているとき', () => {
    let response: ReturnType<typeof deferred<typeof 終了済み記録>>
    let operation: Promise<void>

    beforeEach(async () => {
      await tested.startTimeRecord()
      response = deferred<typeof 終了済み記録>()
      service.endTimeRecord.mockReturnValueOnce(response.promise)
      operation = tested.endTimeRecord()
    })

    it('追加の開始・終了要求を送りません', async () => {
      await tested.startTimeRecord()
      await tested.endTimeRecord()
      service.startTimeRecord.should.have.callCount(1)
      service.endTimeRecord.should.have.been.calledOnceWith(記録.record)

      response.resolve(終了済み記録)
      await operation
    })

    it('終了要求が成功した後は、新しい記録の開始を要求できます', async () => {
      response.resolve(終了済み記録)
      await operation

      await tested.startTimeRecord()

      service.startTimeRecord.should.have.callCount(2)
    })

    it('終了失敗後に記録中の一覧を確認すると、もう一度その記録を終了できます', async () => {
      service.getTimeRecords.mockResolvedValue([記録])
      response.reject(new Error('終了失敗'))
      await operation.should.rejects.toThrow('終了失敗')

      await tested.endTimeRecord()

      service.endTimeRecord.mock.calls.should.deep.equal([[記録.record], [記録.record]])
    })
  })

  describe('プロジェクトを切り替えるとき', () => {
    it('プロジェクトの開始応答を待つ間に未指定のタブへ切り替えても、開始元に戻るとその記録が終了対象になります', async () => {
      const 応答 = deferred<typeof 記録>()
      service.startTimeRecord.mockReturnValueOnce(応答.promise)
      tested.selectProject(プロジェクトA)

      const 開始操作 = tested.startTimeRecord()
      tested.selectProject(undefined)
      応答.resolve(記録)
      await 開始操作

      tested.getSnapshot().state.records.should.deep.equal([記録])
      tested.getSnapshot().state.should.have.property('endTarget', null)
      tested.selectProject(プロジェクトA)
      tested.getSnapshot().state.should.have.property('endTarget', 記録.record)
    })

    describe('プロジェクトAで記録を開始した後', () => {
      beforeEach(async () => {
        await プロジェクトで記録を開始する(プロジェクトA)
      })

      it('プロジェクトBの開始応答を待つ間はAの終了を要求せず、応答後はAの記録を指定して終了を要求できます', async () => {
        const Bの開始応答 = deferred<typeof 記録>()
        service.startTimeRecord.mockReturnValueOnce(Bの開始応答.promise)
        tested.selectProject(プロジェクトB)

        const Bの開始操作 = tested.startTimeRecord()
        service.startTimeRecord.should.have.callCount(2)
        tested.selectProject(プロジェクトA)
        tested.getSnapshot().state.should.have.property('endTarget', 記録.record)
        await tested.endTimeRecord()
        service.endTimeRecord.should.have.callCount(0)

        Bの開始応答.resolve(Bの記録)
        await Bの開始操作
        await tested.endTimeRecord()

        service.endTimeRecord.should.have.been.calledOnceWith(記録.record)
      })

      describe('続けてプロジェクトBで記録を開始した後', () => {
        const Bの終了済み記録 = presentedRecord(次の記録ID, 終了時刻, timestamp('2026-08-01T10:31:00Z'))

        beforeEach(async () => {
          service.startTimeRecord.mockResolvedValueOnce(Bの記録)
          await プロジェクトで記録を開始する(プロジェクトB)
        })

        it('プロジェクトAの終了応答を待つ間にBを選んでも、Aだけが終了済みになり、Bの記録は引き続き終了できます', async () => {
          const Aの終了済み記録 = presentedRecord(記録ID, timestamp('2026-08-01T09:01:00Z'), 終了時刻)
          const 応答 = deferred<typeof Aの終了済み記録>()
          service.endTimeRecord.mockReturnValueOnce(応答.promise)
          tested.selectProject(プロジェクトA)

          const 終了操作 = tested.endTimeRecord()
          service.endTimeRecord.should.have.been.calledOnceWith(記録.record)
          tested.selectProject(プロジェクトB)
          応答.resolve(Aの終了済み記録)
          await 終了操作

          tested.getSnapshot().state.records.should.toStrictEqual([Aの終了済み記録, Bの記録])
          service.endTimeRecord.mockResolvedValue(Bの終了済み記録)
          await tested.endTimeRecord()
          service.endTimeRecord.mock.calls.should.deep.equal([[記録.record], [Bの記録.record]])

          tested.selectProject(プロジェクトA)
          service.endTimeRecord.mockResolvedValue(Aの終了済み記録)
          await tested.endTimeRecord()
          service.endTimeRecord.should.have.callCount(2)
        })

        it('終了通信の失敗を待つ間に別のプロジェクトを選んでも、再取得で確認した終了済み記録の終了は再要求しません', async () => {
          const 応答 = deferred<typeof Bの終了済み記録>()
          const 終了失敗 = new Error('終了通信の失敗')
          service.getTimeRecords.mockResolvedValueOnce([記録, Bの終了済み記録])
          service.endTimeRecord.mockReturnValueOnce(応答.promise)

          const Bの終了操作 = tested.endTimeRecord()
          service.endTimeRecord.should.have.been.calledOnceWith(Bの記録.record)
          tested.selectProject(プロジェクトA)
          応答.reject(終了失敗)
          await Bの終了操作.should.rejects.toBe(終了失敗)

          tested.getSnapshot().state.records.should.toStrictEqual([記録, Bの終了済み記録])

          tested.selectProject(プロジェクトB)
          service.endTimeRecord.mockResolvedValue(Bの終了済み記録)
          await tested.endTimeRecord()

          tested.selectProject(プロジェクトA)
          service.endTimeRecord.mockResolvedValue(終了済み記録)
          await tested.endTimeRecord()

          service.endTimeRecord.mock.calls.should.deep.equal([[Bの記録.record], [記録.record]])
        })
      })
    })
  })

  describe.each([
    {
      操作名: '開始',
      直前の記録: 終了済み記録,
      再取得する記録: 記録,
      再取得後の終了対象: 記録.record,
      操作: () => tested.startTimeRecord(),
      要求: () => service.startTimeRecord,
      次の操作: () => tested.endTimeRecord(),
      次の要求: () => service.endTimeRecord,
      次の要求の引数: [[記録.record]],
    },
    {
      操作名: '終了',
      直前の記録: 記録,
      再取得する記録: 終了済み記録,
      再取得後の終了対象: null,
      操作: () => tested.endTimeRecord(),
      要求: () => service.endTimeRecord,
      次の操作: () => tested.startTimeRecord(),
      次の要求: () => service.startTimeRecord,
      次の要求の引数: [[]],
    },
  ])('$操作名 に失敗したとき', ({ 直前の記録, 再取得する記録, 再取得後の終了対象, 操作, 要求, 次の操作, 次の要求, 次の要求の引数 }) => {
    const 操作失敗 = new Error('操作失敗')
    const 一覧取得失敗 = new Error('一覧取得失敗')

    beforeEach(async () => {
      service.getTimeRecords.mockResolvedValueOnce([直前の記録])
      await tested.loadTimeRecords()
      要求().mockRejectedValueOnce(操作失敗)
    })

    it('一覧を再取得できたら、呼び出し元に操作時のエラーを返します', async () => {
      service.getTimeRecords.mockResolvedValueOnce([再取得する記録])

      await 操作().should.rejects.toBe(操作失敗)
    })

    it('一覧を再取得できたら、その一覧と終了対象を反映します', async () => {
      service.getTimeRecords.mockResolvedValueOnce([再取得する記録])

      await 操作().should.rejects.toBe(操作失敗)

      service.getTimeRecords.should.have.callCount(2)
      tested.getSnapshot().state.records.should.toStrictEqual([再取得する記録])
      tested.getSnapshot().state.should.have.property('endTarget', 再取得後の終了対象)
    })

    it('一覧の再取得にも失敗したら、呼び出し元に一覧取得時のエラーを返します', async () => {
      service.getTimeRecords.mockRejectedValueOnce(一覧取得失敗)

      await 操作().should.rejects.toBe(一覧取得失敗)
    })

    describe('一覧の再取得にも失敗したとき', () => {
      beforeEach(async () => {
        service.getTimeRecords.mockRejectedValue(一覧取得失敗)
        await 操作().should.rejects.toThrow()
      })

      it('直前の一覧を残し、最新状態を未確認にします', () => {
        tested.getSnapshot().state.records.should.toStrictEqual([直前の記録])
        tested.getSnapshot().should.have.property('isStateUnconfirmed', true)
        tested.getSnapshot().should.have.property('isBusy', false)
      })

      it('未確認の間は新たな開始・終了や自動再取得を要求しません', async () => {
        await tested.startTimeRecord()
        await tested.endTimeRecord()

        要求().should.have.callCount(1)
        次の要求().should.have.callCount(0)
        service.getTimeRecords.should.have.callCount(2)
      })

      it('手動再取得で記録の状態を確認すると、一覧と終了対象を復元します', async () => {
        service.getTimeRecords.mockResolvedValueOnce([再取得する記録])

        await tested.reloadTimeRecords()

        tested.getSnapshot().state.records.should.toStrictEqual([再取得する記録])
        tested.getSnapshot().state.should.have.property('endTarget', 再取得後の終了対象)
        tested.getSnapshot().should.have.property('isStateUnconfirmed', false)
      })

      it('手動再取得で状態を確認した後は、記録に応じて次の操作ができます', async () => {
        service.getTimeRecords.mockResolvedValueOnce([再取得する記録])
        await tested.reloadTimeRecords()

        await 次の操作()

        次の要求().mock.calls.should.deep.equal(次の要求の引数)
      })
    })
  })

  describe('開始要求と一覧の再取得に失敗したとき', () => {
    beforeEach(async () => {
      service.getTimeRecords.mockResolvedValueOnce([終了済み記録])
      await tested.loadTimeRecords()
      service.startTimeRecord.mockRejectedValueOnce(new Error('開始失敗'))
      service.getTimeRecords.mockRejectedValue(new Error('一覧取得失敗'))
      await tested.startTimeRecord().should.rejects.toThrow('一覧取得失敗')
    })

    it('手動で空の一覧を確認した直後に開始を一度要求できます', async () => {
      service.getTimeRecords.mockResolvedValueOnce([])

      await tested.reloadTimeRecords()
      await tested.startTimeRecord()

      service.startTimeRecord.should.have.callCount(2)
    })

    it('手動再取得にも失敗すると直前の一覧と未確認状態を保ちます', async () => {
      await tested.reloadTimeRecords().should.rejects.toThrow('一覧取得失敗')

      tested.getSnapshot().state.records.should.toStrictEqual([終了済み記録])
      tested.getSnapshot().should.have.property('isStateUnconfirmed', true)
      tested.getSnapshot().should.have.property('isBusy', false)
      service.getTimeRecords.should.have.callCount(3)
    })
  })

  it('手動再取得の応答を待つ間は重複した再取得の要求を送りません', async () => {
    await tested.loadTimeRecords()
    const response = deferred<(typeof 記録)[]>()
    service.getTimeRecords.mockReturnValueOnce(response.promise)

    const 再取得 = tested.reloadTimeRecords()
    const 重複再取得 = tested.reloadTimeRecords()
    service.getTimeRecords.should.have.callCount(2)

    response.resolve([])
    await Promise.all([再取得, 重複再取得])
  })

  describe('初回一覧の応答を待っているとき', () => {
    let response: ReturnType<typeof deferred<(typeof 記録)[]>>
    let 初回取得: Promise<void>

    beforeEach(() => {
      response = deferred<(typeof 記録)[]>()
      service.getTimeRecords.mockReturnValueOnce(response.promise)
      初回取得 = tested.loadTimeRecords()
    })

    it('開始と再取得に失敗すると、遅れて届いた古い初回一覧で未確認状態を解除しません', async () => {
      service.startTimeRecord.mockRejectedValueOnce(new Error('開始失敗'))
      service.getTimeRecords.mockRejectedValueOnce(new Error('一覧取得失敗'))
      await tested.startTimeRecord().should.rejects.toThrow('一覧取得失敗')

      response.resolve([])
      await 初回取得
      await tested.startTimeRecord()

      tested.getSnapshot().should.have.property('isStateUnconfirmed', true)
      service.startTimeRecord.should.have.callCount(1)
    })

    it('手動再取得だけが失敗した場合、初回一覧に新たに開始した記録を加えます', async () => {
      service.getTimeRecords.mockRejectedValueOnce(new Error('一覧取得失敗'))
      await tested.reloadTimeRecords().should.rejects.toThrow('一覧取得失敗')
      await tested.startTimeRecord()

      response.resolve([])
      await 初回取得

      tested.getSnapshot().state.records.should.toStrictEqual([記録])
      tested.getSnapshot().state.should.have.property('endTarget', 記録.record)
    })

    it('初回一覧の取得中にプロジェクトAで記録を開始して未開始のBを選んでも、Aに戻るとその記録だけを終了できます', async () => {
      await プロジェクトで記録を開始する(プロジェクトA)
      tested.selectProject(プロジェクトB)

      response.resolve([])
      await 初回取得

      tested.getSnapshot().state.should.have.property('endTarget', null)
      await tested.endTimeRecord()
      service.endTimeRecord.should.have.callCount(0)

      tested.selectProject(プロジェクトA)
      await tested.endTimeRecord()

      service.endTimeRecord.should.have.been.calledOnceWith(記録.record)
      tested.getSnapshot().state.records.should.toStrictEqual([終了済み記録])
    })

    describe('初回一覧より前に記録を開始したとき', () => {
      const 過去の記録 = presentedRecord('以前の記録', 開始時刻, 終了時刻)

      beforeEach(async () => {
        await tested.startTimeRecord()
        response.resolve([過去の記録])
        await 初回取得
      })

      it('古い初回一覧に過去の記録と新しい記録が残り、新しい記録が終了対象になります', () => {
        tested.getSnapshot().state.should.toStrictEqual({
          records: [過去の記録, 記録],
          endTarget: 記録.record,
          displayedRecord: 記録,
        })
      })

      it('古い一覧を受け取った後でも開始した記録を指定して終了できます', async () => {
        await tested.endTimeRecord()

        service.endTimeRecord.should.have.been.calledOnceWith(記録.record)
      })
    })
  })

  it.each([
    { 名称: 'プロジェクト未指定', project: undefined },
    { 名称: 'プロジェクト指定', project: new Project('プロジェクトA') },
  ])('$名称 で記録中にもう一度開始しても、最初の記録だけが残ります', async ({ project }) => {
    tested.selectProject(project)
    await tested.startTimeRecord()
    service.startTimeRecord.mockResolvedValueOnce(presentedRecord('別の記録', 終了時刻))

    await tested.startTimeRecord()

    service.startTimeRecord.should.have.callCount(1)
    tested.getSnapshot().state.records.should.toStrictEqual([記録])
  })

  it('サービスの切断後に古い一覧と開始失敗が届いても、一覧を変更せず再取得も行いません', async () => {
    const 一覧の応答 = deferred<(typeof 記録)[]>()
    const 開始の応答 = deferred<typeof 記録>()
    const 開始失敗 = new Error('開始失敗')
    service.getTimeRecords.mockReturnValueOnce(一覧の応答.promise)
    service.startTimeRecord.mockReturnValueOnce(開始の応答.promise)
    const 一覧取得 = tested.loadTimeRecords()
    const 開始操作 = tested.startTimeRecord()

    tested.close()
    一覧の応答.resolve([記録])
    await 一覧取得
    開始の応答.reject(開始失敗)
    await 開始操作.should.rejects.toBe(開始失敗)

    tested.getSnapshot().state.records.should.toStrictEqual([])
    tested.getSnapshot().controls.should.toStrictEqual({ canChangeRecord: true, canReload: true, notice: null })
    service.getTimeRecords.should.have.callCount(1)
  })

  it('記録中でなければ終了を要求しません', async () => {
    await tested.endTimeRecord()

    service.endTimeRecord.should.have.callCount(0)
  })

  it('終了の通信に失敗しても、再取得で終了を確認すると一覧と操作欄に同じ終了時刻を反映します', async () => {
    const project = new Project('プロジェクトA')
    const 終了失敗 = new Error('終了通信の失敗')
    tested.selectProject(project)
    await tested.loadTimeRecords()
    await tested.startTimeRecord()
    tested.getSnapshot().state.should.have.property('displayedRecord', 記録)
    service.endTimeRecord.mockRejectedValueOnce(終了失敗)
    service.getTimeRecords.mockResolvedValueOnce([終了済み記録])

    await tested.endTimeRecord().should.rejects.toBe(終了失敗)

    service.endTimeRecord.should.have.been.calledOnceWith(記録.record)
    service.getTimeRecords.should.have.callCount(2)
    tested.getSnapshot().state.records.should.toStrictEqual([終了済み記録])
    tested.getSnapshot().state.should.have.property('endTarget', null)
    tested.getSnapshot().state.should.have.property('displayedRecord', 終了済み記録)
  })

  async function プロジェクトで記録を開始する(project: Project) {
    tested.selectProject(project)
    await tested.startTimeRecord()
  }
})
