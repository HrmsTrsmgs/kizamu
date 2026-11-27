// @vitest-environment node
import { beforeEach, describe, it } from 'vitest'
import { createTimeRecordGatewayMock } from '../../test/createTimeRecordGatewayMock'
import { TimeRecorderViewModel } from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecorderViewModel'
import { deferred } from '../../test/deferred'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'

const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
const 記録 = TimeRecord.start('record', 開始時刻)
const 終了済み記録 = 記録.end(終了時刻)
const 過去の記録 = new TimeRecord('履歴', Temporal.Instant.from('2026-08-01T07:00:00Z'), Temporal.Instant.from('2026-08-01T08:00:00Z'))

describe('TimeRecorderViewModel', () => {
  let service: ReturnType<typeof createTimeRecordGatewayMock>
  let tested: TimeRecorderViewModel

  beforeEach(() => {
    service = createTimeRecordGatewayMock(記録, 終了済み記録)
    tested = new TimeRecorderViewModel(service)
  })

  it('初回一覧を取得する前は記録の開始を要求できません', async () => {
    await tested.toggleRecording()

    service.startTimeRecord.should.have.callCount(0)
    tested.getSnapshot().canOperate.should.equal(false)
  })

  it('初回一覧の応答を待つ間は記録を開始できず取得後に開始できます', async () => {
    const 応答 = deferred<(typeof 記録)[]>()
    service.getTimeRecords.mockReturnValueOnce(応答.promise)
    const 初回取得 = tested.loadTimeRecords()

    tested.getSnapshot().canOperate.should.equal(false)
    await tested.toggleRecording()
    service.startTimeRecord.should.have.callCount(0)

    応答.resolve([])
    await 初回取得

    tested.getSnapshot().canOperate.should.equal(true)
  })

  it('初回一覧の取得に失敗すると最新状態が未確認になり開始を要求できません', async () => {
    service.getTimeRecords.mockRejectedValueOnce(new Error('一覧取得失敗'))

    await tested.loadTimeRecords()

    tested.getSnapshot().isStateUnconfirmed.should.equal(true)
    tested.getSnapshot().canOperate.should.equal(false)
    await tested.toggleRecording()
    service.startTimeRecord.should.have.callCount(0)
  })

  it('初回取得した記録は応答順で一覧に並びます', async () => {
    service.getTimeRecords.mockResolvedValueOnce([過去の記録, 記録])

    await tested.loadTimeRecords()

    tested.getSnapshot().records.should.toStrictEqual([過去の記録, 記録])
  })

  it('初回一覧に記録中の作業があると操作欄にその記録を表示します', async () => {
    await 初回一覧を読み込む(true)

    tested.getSnapshot().should.have.property('activeRecord', 記録)
    tested.getSnapshot().canOperate.should.equal(true)
  })

  it('記録を開始すると確定した記録を一覧の末尾と操作欄に反映します', async () => {
    await 初回一覧を読み込む(false)

    await tested.toggleRecording()

    service.startTimeRecord.should.have.callCount(1)
    tested.getSnapshot().records.should.toStrictEqual([過去の記録, 記録])
    tested.getSnapshot().should.have.property('activeRecord', 記録)
  })

  it('初回一覧で記録中だった記録を終了すると元の位置で更新し他の履歴は残ります', async () => {
    const 後の履歴 = new TimeRecord('後の履歴', Temporal.Instant.from('2026-08-01T09:10:00Z'), Temporal.Instant.from('2026-08-01T09:20:00Z'))
    service.getTimeRecords.mockResolvedValueOnce([過去の記録, 記録, 後の履歴])
    await tested.loadTimeRecords()

    await tested.toggleRecording()

    service.endTimeRecord.should.have.been.calledOnceWith(記録)
    tested.getSnapshot().records.should.toStrictEqual([過去の記録, 終了済み記録, 後の履歴])
  })

  it('この画面で開始した記録を終了すると操作欄は待機中になり次の記録を開始できます', async () => {
    await 初回一覧を読み込む(false)
    await tested.toggleRecording()

    await tested.toggleRecording()

    service.endTimeRecord.should.have.been.calledOnceWith(記録)
    tested.getSnapshot().should.have.property('activeRecord', null)

    const 次の記録 = TimeRecord.start('次の記録', 終了時刻)
    service.startTimeRecord.mockResolvedValueOnce(次の記録)
    await tested.toggleRecording()

    tested.getSnapshot().records.should.toStrictEqual([過去の記録, 終了済み記録, 次の記録])
    tested.getSnapshot().should.have.property('activeRecord', 次の記録)
  })

  describe.each([
    { name: '開始', isRecording: false, response: 記録 },
    { name: '終了', isRecording: true, response: 終了済み記録 },
  ])('記録の$name', ({ isRecording, response }) => {
    beforeEach(async () => {
      await 初回一覧を読み込む(isRecording)
    })

    it('通信中は追加の要求を送らず応答後に操作を許可します', async () => {
      const 応答 = deferred<typeof 記録>()
      const gateway = isRecording ? service.endTimeRecord : service.startTimeRecord
      gateway.mockReturnValueOnce(応答.promise)

      const 操作 = tested.toggleRecording()
      tested.getSnapshot().canOperate.should.equal(false)
      await tested.toggleRecording()

      記録操作の要求回数を確認する(isRecording, 1)
      応答.resolve(response)
      await 操作
      tested.getSnapshot().canOperate.should.equal(true)
    })

    it('失敗すると再取得せず確定した一覧を保持して記録操作を止めます', async () => {
      const 確定した一覧 = tested.getSnapshot().records
      const gateway = isRecording ? service.endTimeRecord : service.startTimeRecord
      gateway.mockRejectedValueOnce(new Error('記録操作失敗'))

      await tested.toggleRecording()

      service.getTimeRecords.should.have.callCount(1)
      tested.getSnapshot().records.should.toStrictEqual(確定した一覧)
      tested.getSnapshot().isStateUnconfirmed.should.equal(true)
      tested.getSnapshot().canOperate.should.equal(false)

      await tested.toggleRecording()
      記録操作の要求回数を確認する(isRecording, 1)
    })
  })

  async function 初回一覧を読み込む(記録中: boolean) {
    service.getTimeRecords.mockResolvedValueOnce(記録中 ? [過去の記録, 記録] : [過去の記録])
    await tested.loadTimeRecords()
  }

  function 記録操作の要求回数を確認する(終了操作: boolean, 回数: number) {
    service.startTimeRecord.should.have.callCount(終了操作 ? 0 : 回数)
    service.endTimeRecord.should.have.callCount(終了操作 ? 回数 : 0)
  }
})
