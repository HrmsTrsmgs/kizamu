// @vitest-environment node
import { beforeEach, describe, it, vi } from 'vitest'
import { createTimeRecordGatewayMock } from '../../test/createTimeRecordGatewayMock'
import { AuthenticationRequiredError } from '../../../../../src/frontends/react/src/presentation/authentication/authenticationRequiredError'
import { TimeRecorderViewModel } from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecorderViewModel'
import { deferred } from '../../test/deferred'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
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

  it('選んだプロジェクトと同じ識別子を持つ所属の記録だけを取得できます', async () => {
    const 対象 = new TimeRecord('対象', 開始時刻, 終了時刻, new Project('開発', 'development'))
    const 別のプロジェクトの記録 = new TimeRecord('別', 開始時刻, 終了時刻, new Project('調査', 'research'))
    await 初回一覧を読み込む([過去の記録, 対象, 別のプロジェクトの記録])

    tested.recordsFor(new Project('別の名前', 'development')).should.toStrictEqual([対象])
  })

  it('未指定を選ぶと所属のない記録だけを取得できます', async () => {
    const 所属付きの記録 = new TimeRecord('所属付き', 開始時刻, 終了時刻, new Project('開発', 'development'))
    await 初回一覧を読み込む([所属付きの記録, 過去の記録])

    tested.recordsFor(undefined).should.toStrictEqual([過去の記録])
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

  it('初回取得の要求中も完了後も一覧を再取得しません', async () => {
    const 応答 = deferred<readonly TimeRecord[]>()
    service.getTimeRecords.mockReturnValueOnce(応答.promise)
    const 初回取得 = tested.loadTimeRecords()

    await tested.loadTimeRecords()
    service.getTimeRecords.should.have.callCount(1)

    応答.resolve([記録])
    await 初回取得
    await tested.loadTimeRecords()

    service.getTimeRecords.should.have.callCount(1)
    tested.getSnapshot().records.should.toStrictEqual([記録])
  })

  it('初回一覧の取得に失敗すると最新状態が未確認になり開始を要求できません', async () => {
    service.getTimeRecords.mockRejectedValueOnce(new Error('一覧取得失敗'))

    await tested.loadTimeRecords()

    tested.getSnapshot().isStateUnconfirmed.should.equal(true)
    tested.getSnapshot().isAuthenticationRequired.should.equal(false)
    tested.getSnapshot().canOperate.should.equal(false)
    await tested.toggleRecording()
    service.startTimeRecord.should.have.callCount(0)
  })

  it('認証エラーを受け取る前は再ログインが必要な状態ではありません', async () => {
    tested.getSnapshot().isAuthenticationRequired.should.equal(false)

    await 初回一覧を読み込む([過去の記録])
    await tested.toggleRecording()

    tested.getSnapshot().isAuthenticationRequired.should.equal(false)
  })

  it('初回一覧で認証エラーを受け取ると再ログインが必要になり記録操作を止めます', async () => {
    service.getTimeRecords.mockRejectedValueOnce(new AuthenticationRequiredError())

    await tested.loadTimeRecords()
    await tested.toggleRecording()

    service.getTimeRecords.should.have.callCount(1)
    service.startTimeRecord.should.have.callCount(0)
    service.endTimeRecord.should.have.callCount(0)
    tested.getSnapshot().canOperate.should.equal(false)
    tested.getSnapshot().records.should.toStrictEqual([])
    tested.getSnapshot().isAuthenticationRequired.should.equal(true)
    tested.getSnapshot().isStateUnconfirmed.should.equal(false)
  })

  it('初回取得に失敗した後は一覧を再取得しません', async () => {
    service.getTimeRecords.mockRejectedValueOnce(new Error('一覧取得失敗'))
    await tested.loadTimeRecords()

    await tested.loadTimeRecords()

    service.getTimeRecords.should.have.callCount(1)
    tested.getSnapshot().isStateUnconfirmed.should.equal(true)
    tested.getSnapshot().isAuthenticationRequired.should.equal(false)
  })

  it('初回取得した記録は応答順で一覧に並びます', async () => {
    service.getTimeRecords.mockResolvedValueOnce([過去の記録, 記録])

    await tested.loadTimeRecords()

    tested.getSnapshot().records.should.toStrictEqual([過去の記録, 記録])
  })

  it('初回一覧に記録中の作業があると操作欄にその記録を表示します', async () => {
    await 初回一覧を読み込む([過去の記録, 記録])

    tested.getSnapshot().should.have.property('activeRecord', 記録)
    tested.getSnapshot().canOperate.should.equal(true)
  })

  it('記録を開始すると確定した記録を一覧の末尾と操作欄に反映します', async () => {
    await 初回一覧を読み込む([過去の記録])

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
    await 初回一覧を読み込む([過去の記録])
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
    { name: '開始', records: [過去の記録], operation: 'startTimeRecord' as const, response: 記録, startCount: 1, endCount: 0 },
    { name: '終了', records: [過去の記録, 記録], operation: 'endTimeRecord' as const, response: 終了済み記録, startCount: 0, endCount: 1 },
  ])('記録の$name', ({ records, operation, response, startCount, endCount }) => {
    beforeEach(async () => {
      await 初回一覧を読み込む(records)
    })

    it('通信中は追加の要求を送らず応答後に操作を許可します', async () => {
      const 応答 = deferred<typeof 記録>()
      service[operation].mockReturnValueOnce(応答.promise)

      const 操作 = tested.toggleRecording()
      tested.getSnapshot().canOperate.should.equal(false)
      await tested.toggleRecording()

      service.startTimeRecord.should.have.callCount(startCount)
      service.endTimeRecord.should.have.callCount(endCount)
      応答.resolve(response)
      await 操作
      tested.getSnapshot().canOperate.should.equal(true)
    })

    it('認証エラーを受け取ると一覧を保持して再ログインが必要になり記録操作を止めます', async () => {
      service[operation].mockRejectedValueOnce(new AuthenticationRequiredError())

      await tested.toggleRecording()
      await tested.toggleRecording()

      service.getTimeRecords.should.have.callCount(1)
      service.startTimeRecord.should.have.callCount(startCount)
      service.endTimeRecord.should.have.callCount(endCount)
      tested.getSnapshot().records.should.toStrictEqual(records)
      tested.getSnapshot().should.have.property('activeRecord', records.find(record => record.isRecording) ?? null)
      tested.getSnapshot().canOperate.should.equal(false)
      tested.getSnapshot().isAuthenticationRequired.should.equal(true)
      tested.getSnapshot().isStateUnconfirmed.should.equal(false)
    })

    it('失敗すると再取得せず確定した一覧を保持して記録操作を止めます', async () => {
      service[operation].mockRejectedValueOnce(new Error('記録操作失敗'))

      await tested.toggleRecording()

      service.getTimeRecords.should.have.callCount(1)
      tested.getSnapshot().records.should.toStrictEqual(records)
      tested.getSnapshot().isStateUnconfirmed.should.equal(true)
      tested.getSnapshot().isAuthenticationRequired.should.equal(false)
      tested.getSnapshot().canOperate.should.equal(false)

      await tested.toggleRecording()
      service.startTimeRecord.should.have.callCount(startCount)
      service.endTimeRecord.should.have.callCount(endCount)
    })
  })

  it('購読者に初回取得中と応答確定後のスナップショットを順に通知します', async () => {
    const 通知内容: ReturnType<TimeRecorderViewModel['getSnapshot']>[] = []
    tested.subscribe(() => 通知内容.push(tested.getSnapshot()))
    service.getTimeRecords.mockResolvedValueOnce([記録])

    await tested.loadTimeRecords()

    通知内容.should.toStrictEqual([
      { records: [], activeRecord: null, canOperate: false, isStateUnconfirmed: false, isAuthenticationRequired: false },
      { records: [記録], activeRecord: 記録, canOperate: true, isStateUnconfirmed: false, isAuthenticationRequired: false },
    ])
  })

  it('購読を解除した通知先には変更を通知せず他の購読者への通知は続けます', async () => {
    const 解除する通知先 = vi.fn()
    const 継続する通知先 = vi.fn()
    const 解除する = tested.subscribe(解除する通知先)
    tested.subscribe(継続する通知先)
    await tested.loadTimeRecords()

    解除する()
    await tested.toggleRecording()

    解除する通知先.should.have.callCount(2)
    継続する通知先.should.have.callCount(4)
  })

  async function 初回一覧を読み込む(records: TimeRecord[]) {
    service.getTimeRecords.mockResolvedValueOnce(records)
    await tested.loadTimeRecords()
  }
})
