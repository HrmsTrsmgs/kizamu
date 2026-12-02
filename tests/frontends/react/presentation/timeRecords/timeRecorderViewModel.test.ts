// @vitest-environment node
import { beforeEach, describe, it, vi } from 'vitest'
import { createTimeRecordGatewayMock } from '../../test/createTimeRecordGatewayMock'
import { AuthenticationRequiredError } from '../../../../../src/frontends/react/src/presentation/authentication/authenticationRequiredError'
import { TimeRecorderViewModel } from '../../../../../src/frontends/react/src/presentation/timeRecords/timeRecorderViewModel'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'

/** 開始結果と復元した記録に共通する開始時刻。 */
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
/** 終了要求が成功したときに返す確定時刻。 */
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
/** 一覧取得や開始操作で返す未終了の記録。 */
const 記録 = TimeRecord.start('record', 開始時刻)
/** 終了応答に使う、元の記録の識別子を保持した記録。 */
const 終了済み記録 = 記録.end(終了時刻)
/** 操作対象以外の終了済み履歴が保持されるかを確かめる記録。 */
const 過去の記録 = new TimeRecord('履歴', Temporal.Instant.from('2026-08-01T07:00:00Z'), Temporal.Instant.from('2026-08-01T08:00:00Z'))

describe('TimeRecorderViewModel', () => {
  /** 一覧・開始・終了の応答と呼び出し回数を制御する通信の代役。 */
  let service: ReturnType<typeof createTimeRecordGatewayMock>
  /** 開始可否、進行中の記録、一覧と購読通知を公開操作から確認する画面状態。 */
  let tested: TimeRecorderViewModel

  beforeEach(() => {
    service = createTimeRecordGatewayMock(記録, 終了済み記録)
    tested = new TimeRecorderViewModel(service)
  })

  it('選んだプロジェクトと同じ識別子を持つ所属の記録だけを取得できます', async () => {
    /** 選んだプロジェクトと同じ識別子の所属を持つ記録。 */
    const 対象 = new TimeRecord('対象', 開始時刻, 終了時刻, new Project('開発', 'development'))
    /** 選択と異なる識別子の所属を持ち、一覧から除外される記録。 */
    const 別のプロジェクトの記録 = new TimeRecord('別', 開始時刻, 終了時刻, new Project('調査', 'research'))
    await 初回一覧を読み込む([過去の記録, 対象, 別のプロジェクトの記録])

    tested.recordsFor(new Project('別の名前', 'development')).should.toStrictEqual([対象])
  })

  it('未指定を選ぶと所属のない記録だけを取得できます', async () => {
    /** 未指定の一覧に含まれない、所属のある記録。 */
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
    /** 初回一覧の確定を遅らせ、その間の開始操作を試せるようにする応答。 */
    const 応答 = Promise.withResolvers<(typeof 記録)[]>()
    service.getTimeRecords.mockReturnValueOnce(応答.promise)
    /** 応答待ちの状態から開始可能な状態への切り替わりを待つ初回要求。 */
    const 初回取得 = tested.loadTimeRecords()

    tested.getSnapshot().canOperate.should.equal(false)
    await tested.toggleRecording()
    service.startTimeRecord.should.have.callCount(0)

    応答.resolve([])
    await 初回取得

    tested.getSnapshot().canOperate.should.equal(true)
  })

  it('初回取得の要求中も完了後も一覧を再取得しません', async () => {
    /** 最初の一覧を返す前と後の両方で、重複要求の有無を観測するための応答。 */
    const 応答 = Promise.withResolvers<readonly TimeRecord[]>()
    service.getTimeRecords.mockReturnValueOnce(応答.promise)
    /** 二度目以降の一覧要求と区別して完了を待つ最初の読み込み。 */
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
    /** 対象の記録の後にも残っているべき終了済みの履歴。 */
    const 後の履歴 = new TimeRecord('後の履歴', Temporal.Instant.from('2026-08-01T09:10:00Z'), Temporal.Instant.from('2026-08-01T09:20:00Z'))
    await 初回一覧を読み込む([過去の記録, 記録, 後の履歴])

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

    /** 先の記録とは別の、まだ記録中の作業。 */
    const 次の記録 = TimeRecord.start('次の記録', 終了時刻)
    service.startTimeRecord.mockResolvedValueOnce(次の記録)
    await tested.toggleRecording()

    tested.getSnapshot().records.should.toStrictEqual([過去の記録, 終了済み記録, 次の記録])
    tested.getSnapshot().should.have.property('activeRecord', 次の記録)
  })

  describe.each([
    {
      /** テスト結果に表示する条件または操作の名前。 */
      name: '開始',
      /** この時点の記録一覧。 */
      records: [過去の記録],
      /** 失敗しても操作欄に記録中の作業を表示しないことを示す期待値。 */
      activeRecord: null,
      /** この条件でゲートウェイに要求する時間記録の操作。 */
      operation: 'startTimeRecord' as const,
      /** ケースでサービスから返す時間記録の応答。 */
      response: 記録,
      /** 切り替え操作で開始要求が呼ばれると期待する回数。 */
      startCount: 1,
      /** 切り替え操作で終了要求が呼ばれると期待する回数。 */
      endCount: 0
    },
    {
      /** テスト結果に表示する条件または操作の名前。 */
      name: '終了',
      /** この時点の記録一覧。 */
      records: [過去の記録, 記録],
      /** 失敗した終了要求の後も操作欄に残るべき記録。 */
      activeRecord: 記録,
      /** この条件でゲートウェイに要求する時間記録の操作。 */
      operation: 'endTimeRecord' as const,
      /** ケースでサービスから返す時間記録の応答。 */
      response: 終了済み記録,
      /** 切り替え操作で開始要求が呼ばれると期待する回数。 */
      startCount: 0,
      /** 切り替え操作で終了要求が呼ばれると期待する回数。 */
      endCount: 1
    },
  ])('記録の$name', ({ records, activeRecord, operation, response, startCount, endCount }) => {
    beforeEach(async () => {
      await 初回一覧を読み込む(records)
    })

    it('通信中は追加の要求を送らず応答後に操作を許可します', async () => {
      /** 開始または終了の応答をテスト側で確定させるまで保留するための値。 */
      const 応答 = Promise.withResolvers<typeof 記録>()
      service[operation].mockReturnValueOnce(応答.promise)

      /** 応答待ちの間に次の操作を重ねた後で、先に開始した操作の完了を待ちます。 */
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
      tested.getSnapshot().should.have.property('activeRecord', activeRecord)
      tested.getSnapshot().canOperate.should.equal(false)
      tested.getSnapshot().isAuthenticationRequired.should.equal(true)
      tested.getSnapshot().isStateUnconfirmed.should.equal(false)
    })

    it('失敗すると再取得せず確定した一覧を保持して記録操作を止めます', async () => {
      service[operation].mockRejectedValueOnce(new Error('記録操作失敗'))

      await tested.toggleRecording()

      service.getTimeRecords.should.have.callCount(1)
      tested.getSnapshot().records.should.toStrictEqual(records)
      tested.getSnapshot().should.have.property('activeRecord', activeRecord)
      tested.getSnapshot().isStateUnconfirmed.should.equal(true)
      tested.getSnapshot().isAuthenticationRequired.should.equal(false)
      tested.getSnapshot().canOperate.should.equal(false)

      await tested.toggleRecording()
      service.startTimeRecord.should.have.callCount(startCount)
      service.endTimeRecord.should.have.callCount(endCount)
    })
  })

  it('購読者に初回取得中と応答確定後のスナップショットを順に通知します', async () => {
    /** 購読者が受け取った状態を到着順に保存し、処理中と確定後を区別します。 */
    const 通知内容: ReturnType<TimeRecorderViewModel['getSnapshot']>[] = []
    tested.subscribe(() => 通知内容.push(tested.getSnapshot()))
    service.getTimeRecords.mockResolvedValueOnce([記録])

    await tested.loadTimeRecords()

    通知内容.should.toStrictEqual([
      {
        /** この時点の記録一覧。 */
        records: [],
        /** 現在記録中の一件。記録中の項目がなければ null。 */
        activeRecord: null,
        /** 記録の開始または終了を受け付けられるときに真。 */
        canOperate: false,
        /** 記録の状態をサーバーに確認できなかったときに真。 */
        isStateUnconfirmed: false,
        /** 記録操作を続けるために再認証が必要なときに真。 */
        isAuthenticationRequired: false
      },
      {
        /** この時点の記録一覧。 */
        records: [記録],
        /** 現在記録中の一件。記録中の項目がなければ null。 */
        activeRecord: 記録,
        /** 記録の開始または終了を受け付けられるときに真。 */
        canOperate: true,
        /** 記録の状態をサーバーに確認できなかったときに真。 */
        isStateUnconfirmed: false,
        /** 記録操作を続けるために再認証が必要なときに真。 */
        isAuthenticationRequired: false
      },
    ])
  })

  it('購読を解除した通知先には変更を通知せず他の購読者への通知は続けます', async () => {
    /** 途中で購読を解除し、その後の変更が届かないことを確かめる通知先。 */
    const 解除する通知先 = vi.fn()
    /** もう一方の購読を解除しても、更新を受け続ける通知先。 */
    const 継続する通知先 = vi.fn()
    /** 最初の購読だけを解除するために登録時に返された関数。 */
    const 解除する = tested.subscribe(解除する通知先)
    tested.subscribe(継続する通知先)
    await tested.loadTimeRecords()

    解除する()
    await tested.toggleRecording()

    解除する通知先.should.have.callCount(2)
    継続する通知先.should.have.callCount(4)
  })

  /**
   * 指定した記録を初回の取得結果として返し、画面状態への反映まで待ちます。
   * @param records 表示に反映する時間記録の一覧。
   */
  async function 初回一覧を読み込む(records: TimeRecord[]) {
    service.getTimeRecords.mockResolvedValueOnce(records)
    await tested.loadTimeRecords()
  }
})
