// @vitest-environment node
import { beforeEach, describe, it, vi } from 'vitest'
import { should } from '../../../../../should.mjs'
import { createTimeRecordGatewayMock } from '../../test/createTimeRecordGatewayMock'
import { AuthenticationRequiredError } from '../../../../../../src/frontends/typescript/react/src/presentation/authentication/authenticationRequiredError'
import { TimeRecorderViewModel } from '../../../../../../src/frontends/typescript/react/src/presentation/timeRecords/timeRecorderViewModel'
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
  /** 終了対象より後に並ぶ終了済みの履歴。 */
  let 後の履歴: TimeRecord
  /** 先の記録を終えた後に開始する別の記録。 */
  let 次の記録: TimeRecord

  beforeEach(() => {
    後の履歴 = new TimeRecord('後の履歴', Temporal.Instant.from('2026-08-01T09:10:00Z'), Temporal.Instant.from('2026-08-01T09:20:00Z'))
    次の記録 = TimeRecord.start('次の記録', 終了時刻)
    service = createTimeRecordGatewayMock(記録, 終了済み記録)
    tested = new TimeRecorderViewModel(service)
  })

  describe('プロジェクト所属のある記録', () => {
    let 開発: Project
    let 調査: Project

    beforeEach(() => {
      開発 = new Project('開発', 'development')
      調査 = new Project('調査', 'research')
    })

    describe('終了済みの記録', () => {
      /** 開発プロジェクトに所属する終了済みの記録。 */
      let 開発の記録: TimeRecord
      /** 開発とは異なるプロジェクトに所属する終了済みの記録。 */
      let 調査の記録: TimeRecord
      /** 未指定の記録と区別する、所属のある記録。 */
      let 所属付きの記録: TimeRecord

      beforeEach(() => {
        開発の記録 = new TimeRecord('対象', 開始時刻, 終了時刻, 開発)
        調査の記録 = new TimeRecord('別', 開始時刻, 終了時刻, 調査)
        所属付きの記録 = new TimeRecord('所属付き', 開始時刻, 終了時刻, 開発)
      })

      it('選んだプロジェクトと同じ識別子を持つ所属の記録だけを取得できます', async () => {
        await arrangeLoadedRecords([過去の記録, 開発の記録, 調査の記録])

        tested.recordsFor(new Project('別の名前', 'development')).should.toStrictEqual([開発の記録])
      })

      it('別のプロジェクトの記録と重なった時間はそれぞれの実質時間に半分ずつ数えます', async () => {
        /** 開始時刻から2時間の開発の記録。 */
        const 開発の重なる記録 = new TimeRecord('development-record', 開始時刻, 開始時刻.add({ hours: 2 }), 開発)
        /** 開発の記録の1時間後に始まり、1時間重なる調査の記録。 */
        const 調査の重なる記録 = new TimeRecord('research-record', 開始時刻.add({ hours: 1 }), 開始時刻.add({ hours: 3 }), 調査)
        await arrangeLoadedRecords([開発の重なる記録, 調査の重なる記録])

        should.equal(tested.apportionedDurationFor(開発の重なる記録)?.total('minutes'), 90)
        should.equal(tested.apportionedDurationFor(調査の重なる記録)?.total('minutes'), 90)
      })

      it('重なり方が途中で変わる記録の時間帯ごとの並行数を時系列で取得できます', async () => {
        /** 開始時刻から2時間の開発の記録。 */
        const 開発の重なる記録 = new TimeRecord('development-record', 開始時刻, 開始時刻.add({ hours: 2 }), 開発)
        /** 開発の記録の1時間後に始まり、1時間重なる調査の記録。 */
        const 調査の重なる記録 = new TimeRecord('research-record', 開始時刻.add({ hours: 1 }), 開始時刻.add({ hours: 3 }), 調査)
        await arrangeLoadedRecords([開発の重なる記録, 調査の重なる記録])

        ;[tested.apportionedPeriodsFor(開発の重なる記録)].should.toStrictEqual([[
          { startedAt: 開始時刻, endedAt: 開始時刻.add({ hours: 1 }), concurrentCount: 1 },
          { startedAt: 開始時刻.add({ hours: 1 }), endedAt: 開始時刻.add({ hours: 2 }), concurrentCount: 2 },
        ]])
      })

      // 実質時間 14-2: 一覧の順番に関係なく、指定した記録の時間帯を取得する契約です。
      // 実質時間14の後、指定した記録の選択を確認するときに解除する。
      it.skip('一覧の二件目の記録を指定するとその記録の時間帯ごとの並行数を時系列で取得できます', async () => {
        /** 開始時刻から2時間の開発の記録。 */
        const 開発の重なる記録 = new TimeRecord('development-record', 開始時刻, 開始時刻.add({ hours: 2 }), 開発)
        /** 開発の記録の1時間後に始まり、1時間重なる調査の記録。 */
        const 調査の重なる記録 = new TimeRecord('research-record', 開始時刻.add({ hours: 1 }), 開始時刻.add({ hours: 3 }), 調査)
        await arrangeLoadedRecords([開発の重なる記録, 調査の重なる記録])

        ;[tested.apportionedPeriodsFor(調査の重なる記録)].should.toStrictEqual([[
          { startedAt: 開始時刻.add({ hours: 1 }), endedAt: 開始時刻.add({ hours: 2 }), concurrentCount: 2 },
          { startedAt: 開始時刻.add({ hours: 2 }), endedAt: 開始時刻.add({ hours: 3 }), concurrentCount: 1 },
        ]])
      })

      it('未指定を選ぶと所属のない記録だけを取得できます', async () => {
        await arrangeLoadedRecords([所属付きの記録, 過去の記録])

        tested.recordsFor(undefined).should.toStrictEqual([過去の記録])
      })
    })

    it('記録中の記録と重なる終了済みの記録の実質時間は重なりを分けずに数えます', async () => {
      /** 開始時刻から2時間の調査の記録。 */
      const 調査の終了済み記録 = new TimeRecord('research-record', 開始時刻, 開始時刻.add({ hours: 2 }), 調査)
      /** 調査の記録の1時間後に始まり、まだ終了していない開発の記録。 */
      const 開発の進行中記録 = new TimeRecord('development-record', 開始時刻.add({ hours: 1 }), null, 開発)
      await arrangeLoadedRecords([調査の終了済み記録, 開発の進行中記録])

      should.equal(tested.apportionedDurationFor(調査の終了済み記録)?.total('minutes'), 120)
    })

    // 実質時間 16: 記録中の記録は按分の対象に含めず、終了済みの記録の時間帯を重なりで分けない契約です。公開APIは仮宣言です。
    // 実質時間14の時間帯ごとの並行数の取得ができ、記録中の記録の扱いを固定するときに解除する。
    it.skip('記録中の記録と重なる終了済みの記録の時間帯は重なりで分けず並行数1の一つです', async () => {
      /** 開始時刻から2時間の調査の記録。 */
      const 調査の終了済み記録 = new TimeRecord('research-record', 開始時刻, 開始時刻.add({ hours: 2 }), 調査)
      /** 調査の記録の1時間後に始まり、まだ終了していない開発の記録。 */
      const 開発の進行中記録 = new TimeRecord('development-record', 開始時刻.add({ hours: 1 }), null, 開発)
      await arrangeLoadedRecords([調査の終了済み記録, 開発の進行中記録])

      ;[tested.apportionedPeriodsFor(調査の終了済み記録)].should.toStrictEqual([[
        { startedAt: 開始時刻, endedAt: 開始時刻.add({ hours: 2 }), concurrentCount: 1 },
      ]])
    })

    describe('進行中の記録', () => {
      let 開発の記録: TimeRecord
      let 調査の記録: TimeRecord

      beforeEach(() => {
        開発の記録 = new TimeRecord('development-record', 開始時刻, null, 開発)
        調査の記録 = new TimeRecord('research-record', 開始時刻, null, 調査)
      })

      it('記録中の記録の実質時間はnullです', async () => {
        await arrangeLoadedRecords([開発の記録])

        should.equal(tested.apportionedDurationFor(開発の記録), null)
      })

      // 実質時間 15: 記録中の記録には時間帯ごとの並行数を出さず、nullで表す契約です。公開APIは仮宣言です。
      // 実質時間14の時間帯ごとの並行数の取得ができ、記録中の記録の扱いを固定するときに解除する。
      it.skip('記録中の記録の時間帯ごとの並行数はnullです', async () => {
        await arrangeLoadedRecords([開発の記録])

        should.equal(tested.apportionedPeriodsFor(開発の記録), null)
      })

      it('複数のプロジェクトで記録中ならそれぞれの操作対象を取得できます', async () => {
        await arrangeLoadedRecords([開発の記録, 調査の記録])

        ;[tested.activeRecordFor(調査), tested.activeRecordFor(開発)].should.toStrictEqual([調査の記録, 開発の記録])
      })

      it('開発で記録中でも調査を選んで操作すると調査の記録開始を一度要求します', async () => {
        await arrangeLoadedRecords([開発の記録])
        arrangeOperationResponse('startTimeRecord', 調査の記録)

        await tested.startRecordingFor(調査)

        service.startTimeRecord.should.have.been.calledOnceWith(調査)
      })

      it('開発と調査で記録中に調査の記録を終了するとその記録だけの終了を一度要求します', async () => {
        arrangeOperationResponse('endTimeRecord', 調査の記録.end(終了時刻))
        await arrangeLoadedRecords([開発の記録, 調査の記録])

        await tested.endRecording(調査の記録)

        service.endTimeRecord.should.have.been.calledOnceWith(調査の記録)
      })

      it('調査の記録の終了に失敗してもその記録を進行中として取得できます', async () => {
        await arrangeLoadedRecords([調査の記録])
        arrangeOperationFailure('endTimeRecord', new Error('記録操作失敗'))

        await tested.endRecording(調査の記録)

        should.equal(tested.activeRecordFor(調査), 調査の記録)
      })
    })
  })

  it('初回一覧を取得する前は記録の開始を要求できません', async () => {
    await tested.toggleRecording()

    service.startTimeRecord.should.have.callCount(0)
    tested.getSnapshot().canOperate.should.equal(false)
  })

  it('初回一覧の応答を待つ間は記録を開始できず取得後に開始できます', async () => {
    /** 初回一覧の確定を遅らせ、その間の開始操作を試せるようにする応答。 */
    const 応答 = arrangePendingList()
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
    const 応答 = arrangePendingList()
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
    arrangeListFailure(new Error('一覧取得失敗'))

    await tested.loadTimeRecords()

    tested.getSnapshot().isStateUnconfirmed.should.equal(true)
    tested.getSnapshot().isAuthenticationRequired.should.equal(false)
    tested.getSnapshot().canOperate.should.equal(false)
    await tested.toggleRecording()
    service.startTimeRecord.should.have.callCount(0)
  })

  it('認証エラーを受け取る前は再ログインが必要な状態ではありません', async () => {
    tested.getSnapshot().isAuthenticationRequired.should.equal(false)

    await arrangeLoadedRecords([過去の記録])
    await tested.toggleRecording()

    tested.getSnapshot().isAuthenticationRequired.should.equal(false)
  })

  it('初回一覧で認証エラーを受け取ると再ログインが必要になり記録操作を止めます', async () => {
    arrangeListFailure(new AuthenticationRequiredError())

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

  it('初回取得に失敗した後は一覧を再取得せず失敗状態を保持します', async () => {
    arrangeListFailure(new Error('一覧取得失敗'))
    await tested.loadTimeRecords()

    await tested.loadTimeRecords()

    service.getTimeRecords.should.have.callCount(1)
    tested.getSnapshot().isStateUnconfirmed.should.equal(true)
    tested.getSnapshot().isAuthenticationRequired.should.equal(false)
  })

  it('初回取得した記録は応答順で一覧に並びます', async () => {
    arrangeListResponse([過去の記録, 記録])

    await tested.loadTimeRecords()

    tested.getSnapshot().records.should.toStrictEqual([過去の記録, 記録])
  })

  it('初回一覧に記録中の作業があると操作欄にその記録を表示します', async () => {
    arrangeListResponse([過去の記録, 記録])

    await tested.loadTimeRecords()

    tested.getSnapshot().should.have.property('activeRecord', 記録)
    tested.getSnapshot().canOperate.should.equal(true)
  })

  it('初回一覧で記録中だった記録を終了すると元の位置で更新し他の履歴は残ります', async () => {
    await arrangeLoadedRecords([過去の記録, 記録, 後の履歴])

    await tested.toggleRecording()

    service.endTimeRecord.should.have.been.calledOnceWith(記録)
    tested.getSnapshot().records.should.toStrictEqual([過去の記録, 終了済み記録, 後の履歴])
  })

  describe('過去の記録を読み込み済みで待機中のとき', () => {
    beforeEach(async () => {
      await arrangeLoadedRecords([過去の記録])
    })

    it('記録を開始すると確定した記録を一覧の末尾と操作欄に反映します', async () => {
      await tested.toggleRecording()

      service.startTimeRecord.should.have.callCount(1)
      tested.getSnapshot().records.should.toStrictEqual([過去の記録, 記録])
      tested.getSnapshot().should.have.property('activeRecord', 記録)
    })

    it('この画面で開始した記録を終了すると操作欄は待機中になり次の記録を開始できます', async () => {
      await tested.toggleRecording()

      await tested.toggleRecording()

      service.endTimeRecord.should.have.been.calledOnceWith(記録)
      tested.getSnapshot().should.have.property('activeRecord', null)

      arrangeOperationResponse('startTimeRecord', 次の記録)
      await tested.toggleRecording()

      tested.getSnapshot().records.should.toStrictEqual([過去の記録, 終了済み記録, 次の記録])
      tested.getSnapshot().should.have.property('activeRecord', 次の記録)
    })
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
      await arrangeLoadedRecords(records)
    })

    it('通信中は追加の要求を送らず応答後に操作を許可します', async () => {
      /** 開始または終了の応答をテスト側で確定させるまで保留するための値。 */
      const 応答 = arrangePendingOperation(operation)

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
      arrangeOperationFailure(operation, new AuthenticationRequiredError())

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
      arrangeOperationFailure(operation, new Error('記録操作失敗'))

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
    /** 初回取得で届く通知を到着順に観測します。 */
    const 通知内容 = arrangeSnapshotSubscription([記録])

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
    /** 登録した二つの購読先と一方だけ解除する操作。 */
    const { 解除する通知先, 継続する通知先, 解除する } = arrangeTwoSubscribers()
    await tested.loadTimeRecords()

    解除する()
    await tested.toggleRecording()

    解除する通知先.should.have.callCount(2)
    継続する通知先.should.have.callCount(4)
  })

  /** 初回一覧の応答をテスト側から完了できるようにします。 */
  function arrangePendingList() {
    /** 保留中の記録一覧応答。 */
    const response = Promise.withResolvers<readonly TimeRecord[]>()
    service.getTimeRecords.mockReturnValueOnce(response.promise)
    return response
  }

  /**
   * 指定した記録を初回の取得結果として返し、画面状態への反映まで待ちます.
   * @param records 表示に反映する時間記録の一覧。
   */
  async function arrangeLoadedRecords(records: TimeRecord[]) {
    arrangeListResponse(records)
    await tested.loadTimeRecords()
  }

  /** 次の一覧取得で指定した記録を返します。 */
  function arrangeListResponse(records: TimeRecord[]) {
    service.getTimeRecords.mockResolvedValueOnce(records)
  }

  /** 次の一覧取得で指定した例外が起きるようにします。 */
  function arrangeListFailure(error: Error) {
    service.getTimeRecords.mockRejectedValueOnce(error)
  }

  /** 記録の開始・終了のいずれかをテストから選ぶ操作名。 */
  type RecordingOperation = 'startTimeRecord' | 'endTimeRecord'

  /** 指定した操作の次の応答として記録を返します。 */
  function arrangeOperationResponse(operation: RecordingOperation, record: TimeRecord) {
    service[operation].mockResolvedValueOnce(record)
  }

  /** 指定した操作の次の要求で例外を発生させます。 */
  function arrangeOperationFailure(operation: RecordingOperation, error: Error) {
    service[operation].mockRejectedValueOnce(error)
  }

  /** 指定した記録操作を保留し、任意の時点で応答できるようにします。 */
  function arrangePendingOperation(operation: RecordingOperation) {
    /** 保留した記録操作の応答。 */
    const response = Promise.withResolvers<TimeRecord>()
    service[operation].mockReturnValueOnce(response.promise)
    return response
  }

  /** 初回一覧応答を指定し、購読者に届く状態を順に記録します。 */
  function arrangeSnapshotSubscription(records: TimeRecord[]) {
    /** 購読者が受け取った状態の履歴。 */
    const snapshots: ReturnType<TimeRecorderViewModel['getSnapshot']>[] = []
    tested.subscribe(() => snapshots.push(tested.getSnapshot()))
    arrangeListResponse(records)
    return snapshots
  }

  /** 二つの独立した通知先を購読し、一方だけ解除できるようにします。 */
  function arrangeTwoSubscribers() {
    /** 途中で購読を解除する通知先。 */
    const 解除する通知先 = vi.fn()
    /** 残りの変更を受け続ける通知先。 */
    const 継続する通知先 = vi.fn()
    /** 最初の購読を解除する関数。 */
    const 解除する = tested.subscribe(解除する通知先)
    tested.subscribe(継続する通知先)
    return { 解除する通知先, 継続する通知先, 解除する }
  }
})
