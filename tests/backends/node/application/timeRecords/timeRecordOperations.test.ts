import { beforeEach, describe, test, vi } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordAlreadyEndedError, TimeRecordOperations, TimeRecordOverlapError } from '../../../../../src/backends/node/application/timeRecords/timeRecordOperations.js'
import { TimeRecordNotFoundError } from '../../../../../src/backends/node/application/timeRecords/timeRecordRepository.js'
import { createTimeRecordRepositoryMock } from '../../test/createTimeRecordRepositoryMock.js'

/** 最初の開始要求でテスト時計が返す固定時刻。 */
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
/** 二度目の要求で時計を読み直したことを区別する、30分後の時刻。 */
const 次の開始時刻 = Temporal.Instant.from('2026-08-01T09:30:00Z')
/** 正常な終了と、既に終了した状態の準備に使う時刻。 */
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
/** 既に終了した記録に対し、もう一度終了を要求する時点。 */
const 再終了時刻 = Temporal.Instant.from('2026-08-01T11:00:00Z')
/** 追加・更新・一覧取得の呼び出しを観測し、各テストで保存先の応答を設定する代役。 */
const repository = createTimeRecordRepositoryMock()
/** 操作が時計を読む瞬間に返す時刻。要求と要求の間で変更できます。 */
let now: Temporal.Instant
/** IDの発行順と現在時刻をテストから制御できる記録操作。 */
let tested: TimeRecordOperations
/** 一覧取得の応答に含める最初の記録。 */
let 最初の記録: TimeRecord
/** 最初の記録とは別の記録。 */
let 次の記録: TimeRecord

beforeEach(() => {
  最初の記録 = TimeRecord.start('first', 開始時刻)
  次の記録 = TimeRecord.start('second', 次の開始時刻)
  vi.resetAllMocks()
  /** 開始要求ごとのIDの違いを確認する、テストのたびにリセットする通し番号。 */
  let nextId = 1
  now = 開始時刻
  tested = new TimeRecordOperations(repository, () => 'issued-' + nextId++, () => now)
})

test('開始を要求するたびに発行元の識別子とその時点の現在時刻が返されます', () => {
  /** 時計を進める前に開始し、最初のIDが発行された記録。 */
  const first = tested.start()
  now = 次の開始時刻
  /** 時計を進めた後に開始した記録。IDと開始時刻の両方を最初の記録と区別します。 */
  const second = tested.start()

  first.id.should.equal('issued-1')
  first.startedAt.should.deep.equal(開始時刻)
  second.id.should.equal('issued-2')
  second.startedAt.should.deep.equal(次の開始時刻)
})

test('記録を開始するたびに返した記録を要求順に保存先へ追加します', () => {
  /** 最初の開始要求で返り、保存先に先に追加されたはずの記録。 */
  const first = tested.start()
  /** 二番目の開始要求で返り、追加の二回目の引数になる記録。 */
  const second = tested.start()

  repository.add.mock.calls.should.toStrictEqual([[first], [second]])
})

test('同じ識別子のプロジェクトが記録中なら二件目を開始できません', () => {
  /** 開始要求で指定する現在のプロジェクト。 */
  const 開発 = new Project('開発', 'development')
  arrangeStartWithSavedRecord(new TimeRecord('existing', 開始時刻, null, new Project('開発（旧名）', 開発.id)))

  /** 同じプロジェクトで二件目を開始する要求。 */
  const 開始する = () => tested.start(開発)

  開始する.should.throw(Error)
  repository.add.should.have.callCount(0)
})

test('未指定の記録が進行中でも未指定の別の記録を開始して保存できます', () => {
  /** プロジェクトを指定せず開始し、保存済みの記録。 */
  const 既存の記録 = TimeRecord.start('existing', 開始時刻)
  arrangeStartWithSavedRecord(既存の記録)

  tested.start()

  addedRecordStates().should.toStrictEqual([{ project: undefined, isRecording: true }])
  repository.add.mock.calls.map(([record]) => record.id).should.not.include(既存の記録.id)
})

test('別のプロジェクトが記録中でも指定先の記録を開始できます', () => {
  /** 進行中の記録の所属先。 */
  const 開発 = new Project('開発', 'development')
  /** 進行中の記録とは異なる、今回の開始先。 */
  const 資料作成 = new Project('資料作成', 'documentation')
  arrangeStartWithSavedRecord(new TimeRecord('existing', 開始時刻, null, 開発))

  tested.start(資料作成)

  addedRecordStates().should.toStrictEqual([{ project: 資料作成, isRecording: true }])
})

test('終了済みの記録があるプロジェクトで再び記録を開始できます', () => {
  /** 終了済みの記録の所属先であり、今回も指定するプロジェクト。 */
  const 開発 = new Project('開発', 'development')
  arrangeStartWithSavedRecord(new TimeRecord('existing', 開始時刻, 終了時刻, 開発))

  tested.start(開発)

  addedRecordStates().should.toStrictEqual([{ project: 開発, isRecording: true }])
})

test('未指定の終了済み記録があっても未指定で再び記録を開始できます', () => {
  arrangeStartWithSavedRecord(new TimeRecord('existing', 開始時刻, 終了時刻))

  tested.start()

  addedRecordStates().should.toStrictEqual([{ project: undefined, isRecording: true }])
})

describe('記録中の記録の終了', () => {
  /** 終了の成功を確認するために用意する未終了記録。 */
  let record: TimeRecord

  beforeEach(() => {
    record = TimeRecord.start('record', 開始時刻)
    arrangeSavedRecordForEnd(record, 終了時刻)
  })

  test('識別子で指定した記録を更新し、その識別子と開始時刻と今回の終了時刻を持つ記録を返します', () => {
    tested.end(record.id).should.toStrictEqual(new TimeRecord(record.id, 開始時刻, 終了時刻))
    repository.update.mock.calls.map(([id]) => id).should.deep.equal([record.id])
  })
})

test('終了済みの記録の終了を要求すると終了済みのエラーが投げられます', () => {
  /** 再終了の要求対象として保存済みの記録。 */
  const record = arrangeSavedRecordForEnd(new TimeRecord('record', 開始時刻, 終了時刻), 再終了時刻)

  /** 既に終了した記録の終了を要求し、操作層が通知する例外を確かめます。 */
  const 終了する = () => tested.end(record.id)

  終了する.should.throw(TimeRecordAlreadyEndedError)
})

test('保存先にない記録の終了を要求すると不在のエラーが投げられます', () => {
  arrangeUpdateFailure(new TimeRecordNotFoundError())

  /** 保存先にないIDで終了を要求し、不在が伝わることを確かめます。 */
  const 終了する = () => tested.end('missing-id')

  終了する.should.throw(TimeRecordNotFoundError)
})

test('終了時に保存先で予期しない障害が起きると元のエラーを呼び出し元に返します', () => {
  /** 保存先が送出したものと同一の例外が伝わるかを照合する基準。 */
  const failure = arrangeUpdateFailure(new Error('storage failure'))

  /** 予期しない保存障害が呼び出し元まで届くかを調べる終了操作。 */
  const 終了する = () => tested.end('record')

  終了する.should.throw(failure)
})

test('本人の所属あり進行中記録の開始時刻を修正すると同じ識別子と所属の記録中の記録を保存します', () => {
  /** 所属ありの進行中記録として保存された修正対象。 */
  const 記録 = ArrangeFor本人の所属あり進行中記録の開始時刻を修正すると同じ識別子と所属の記録中の記録を保存します()
  const 修正後の開始時刻 = 開始時刻.subtract({ minutes: 15 })

  tested.correctStartTime(記録.id, 修正後の開始時刻)

  repository.update.mock.calls.map(([id]) => id).should.toStrictEqual([記録.id])
  repository.update.mock.results.should.toStrictEqual([{
    type: 'return',
    value: new TimeRecord(記録.id, 修正後の開始時刻, null, 記録.project),
  }])
  repository.update.mock.results.map(({ value }) => value.isRecording).should.toStrictEqual([true])
})

/**
 * 所属ありの進行中の記録が更新対象と一覧に同じ内容で保存されている前提を用意します。
 * @returns 開始時刻が既定時刻の保存済み記録。
 */
function ArrangeFor本人の所属あり進行中記録の開始時刻を修正すると同じ識別子と所属の記録中の記録を保存します(): TimeRecord {
  /** 所属ありで記録中の修正対象。 */
  const record = new TimeRecord('record', 開始時刻, null, new Project('開発', 'development'))
  arrangeListedRecordsForUpdate([record], record)
  return record
}

describe('完了記録の時刻修正', () => {
  /** 完了記録の所属先。 */
  let 開発: Project
  /** 時刻修正の対象となる保存済みの完了記録。 */
  let 完了記録: TimeRecord

  beforeEach(() => {
    開発 = new Project('開発', 'development')
    完了記録 = new TimeRecord('completed', 開始時刻, 終了時刻, 開発)
    arrangeListedRecordsForUpdate([完了記録], 完了記録)
  })

  test('完了記録の時刻を修正すると同じ識別子と所属で指定した開始時刻と終了時刻を保存します', () => {
    const 修正後の開始時刻 = 開始時刻.subtract({ minutes: 15 })
    const 修正後の終了時刻 = 終了時刻.add({ minutes: 20 })

    tested.correctTimes(完了記録.id, 修正後の開始時刻, 修正後の終了時刻)

    repository.update.mock.results.should.toStrictEqual([{
      type: 'return',
      value: new TimeRecord(完了記録.id, 修正後の開始時刻, 修正後の終了時刻, 開発),
    }])
    repository.add.should.have.callCount(0)
  })
})

test('本人の保存先にない記録の時刻修正を要求すると不在のエラーが投げられます', () => {
  arrangeUpdateFailure(new TimeRecordNotFoundError())

  const 時刻を修正する = () => tested.correctTimes('missing-id', 開始時刻, 終了時刻)

  時刻を修正する.should.throw(TimeRecordNotFoundError)
})

describe('別の記録が保存されている場合の時刻修正', () => {
  /** 先の完了記録の所属先。 */
  let 開発: Project
  /** 先の完了記録の終了時刻。 */
  let 先の終了時刻: Temporal.Instant
  /** 09:00から10:00までの完了記録。 */
  let 先の完了記録: TimeRecord
  /** 10:30から11:00までの完了記録。 */
  let 後の完了記録: TimeRecord

  beforeEach(() => {
    開発 = new Project('開発', 'development')
    先の終了時刻 = 開始時刻.add({ hours: 1 })
    先の完了記録 = new TimeRecord('first', 開始時刻, 先の終了時刻, 開発)
    後の完了記録 = new TimeRecord('next', 終了時刻, 再終了時刻, 開発)
  })

  describe('先の完了記録を修正する場合', () => {
    beforeEach(() => {
      arrangeListedRecordsForUpdate([先の完了記録, 後の完了記録], 先の完了記録)
    })

    test('時刻修正で同じプロジェクトの別の完了記録と一部重なると重複を通知し元の記録を変更しません', () => {
      /** 後の記録と15分重なる終了時刻。 */
      const 修正後の終了時刻 = 後の完了記録.startedAt.add({ minutes: 15 })

      /** 重複する期間への修正操作。 */
      const 時刻を修正する = () => tested.correctTimes(先の完了記録.id, 開始時刻, 修正後の終了時刻)

      時刻を修正する.should.throw(TimeRecordOverlapError)
      repository.update.should.have.returnedTimes(0)
    })

    test('修正後の終了時刻が同じプロジェクトの後の完了記録の開始と等しい場合は修正を保存します', () => {
      tested.correctTimes(先の完了記録.id, 開始時刻, 後の完了記録.startedAt)

      repository.update.mock.results.should.toStrictEqual([{
        type: 'return',
        value: new TimeRecord(先の完了記録.id, 開始時刻, 後の完了記録.startedAt, 開発),
      }])
    })

    test('修正後の終了時刻が同じプロジェクトの別の完了記録の開始より前なら修正を保存します', () => {
      /** 後の記録の開始より15分前に修正する終了時刻。 */
      const 修正後の終了時刻 = 後の完了記録.startedAt.subtract({ minutes: 15 })

      tested.correctTimes(先の完了記録.id, 開始時刻, 修正後の終了時刻)

      repository.update.mock.results.should.toStrictEqual([{
        type: 'return',
        value: new TimeRecord(先の完了記録.id, 開始時刻, 修正後の終了時刻, 開発),
      }])
    })

  })

  test('時刻修正で未所属の別の完了記録と一部重なると重複を通知し元の記録を変更しません', () => {
    const { 先の未所属記録, 後の未所属記録 } = ArrangeFor時刻修正で未所属の別の完了記録と一部重なると重複を通知し元の記録を変更しません()
    /** 後の記録と15分重なる終了時刻。 */
    const 修正後の終了時刻 = 後の未所属記録.startedAt.add({ minutes: 15 })

    /** 重複する期間への修正操作。 */
    const 時刻を修正する = () => tested.correctTimes(先の未所属記録.id, 開始時刻, 修正後の終了時刻)

    時刻を修正する.should.throw(TimeRecordOverlapError)
    repository.update.should.have.returnedTimes(0)
  })

  /**
   * 未所属の完了記録を保存済みとして開始順に一覧へ用意し、先の記録を更新対象にします。
   * @returns 修正対象の先の記録と、後に始まる記録。
   */
  function ArrangeFor時刻修正で未所属の別の完了記録と一部重なると重複を通知し元の記録を変更しません() {
    /** 修正対象の未所属の完了記録。 */
    const 先の未所属記録 = new TimeRecord('first', 開始時刻, 開始時刻.add({ hours: 1 }))
    /** 修正対象より後に始まる未所属の完了記録。 */
    const 後の未所属記録 = new TimeRecord('next', 終了時刻, 再終了時刻)
    arrangeListedRecordsForUpdate([先の未所属記録, 後の未所属記録], 先の未所属記録)
    return { 先の未所属記録, 後の未所属記録 }
  }

  test('後の完了記録の開始時刻を同じプロジェクトの先の完了記録と重なるように修正すると重複を通知し保存しません', () => {
    arrangeLaterRecordForUpdate()
    /** 先の記録と15分重なる開始時刻。 */
    const 修正後の開始時刻 = 開始時刻.add({ minutes: 45 })

    /** 後の記録の開始時刻を修正する操作。 */
    const 時刻を修正する = () => tested.correctTimes(後の完了記録.id, 修正後の開始時刻, 再終了時刻)

    時刻を修正する.should.throw(TimeRecordOverlapError)
    repository.update.should.have.returnedTimes(0)
  })

  test('進行中記録の開始時刻を同じプロジェクトの先の完了記録と重なるよう修正すると重複を通知し保存しません', () => {
    /** 先の完了記録より後に開始した、修正対象の進行中記録。 */
    const 修正対象 = ArrangeFor進行中記録の開始時刻を同じプロジェクトの先の完了記録と重なるよう修正すると重複を通知し保存しません()
    /** 先の完了記録と15分重なる開始時刻。 */
    const 修正後の開始時刻 = 先の終了時刻.subtract({ minutes: 15 })

    /** 進行中記録の開始時刻を修正する操作。 */
    const 開始時刻を修正する = () => tested.correctStartTime(修正対象.id, 修正後の開始時刻)

    開始時刻を修正する.should.throw(TimeRecordOverlapError)
    repository.update.should.have.returnedTimes(0)
  })

  /**
   * 先の完了記録と同じプロジェクトの進行中記録を保存済みにし、現在時刻を11時にします。
   * @returns 修正対象の進行中記録。
   */
  function ArrangeFor進行中記録の開始時刻を同じプロジェクトの先の完了記録と重なるよう修正すると重複を通知し保存しません() {
    return arrangeOngoingRecordForCorrection(開発)
  }

  // 033-進行中記録開始時刻修正-01 同じ所属で重ならない修正の仕様を先に登録します。この一件を対象にするテスト準備で解除します。
  test.skip('進行中記録の修正後の開始時刻が同じプロジェクトの完了記録の終了より後なら修正を保存します', () => {
    /** 同じプロジェクトの先の完了記録がある、修正対象の進行中記録。 */
    const 修正対象 = arrangeOngoingRecordForCorrection(開発)
    /** 先の完了記録の終了から15分後に修正する開始時刻。 */
    const 修正後の開始時刻 = 先の終了時刻.add({ minutes: 15 })

    tested.correctStartTime(修正対象.id, 修正後の開始時刻)

    repository.update.mock.results.should.toStrictEqual([{
      type: 'return',
      value: new TimeRecord(修正対象.id, 修正後の開始時刻, null, 開発),
    }])
  })

  // 033-進行中記録開始時刻修正-02 別の所属と重なる修正の仕様を先に登録します。この一件を対象にするテスト準備で解除します。
  test.skip('進行中記録の開始時刻を異なるプロジェクトの完了記録と重なるよう修正しても修正を保存します', () => {
    /** 完了記録の開発プロジェクトとは異なる進行中記録の所属先。 */
    const 資料作成 = new Project('資料作成', 'documentation')
    /** 資料作成プロジェクトの進行中記録。 */
    const 修正対象 = arrangeOngoingRecordForCorrection(資料作成)
    /** 開発の完了記録と15分重なる開始時刻。 */
    const 修正後の開始時刻 = 先の終了時刻.subtract({ minutes: 15 })

    tested.correctStartTime(修正対象.id, 修正後の開始時刻)

    repository.update.mock.results.should.toStrictEqual([{
      type: 'return',
      value: new TimeRecord(修正対象.id, 修正後の開始時刻, null, 資料作成),
    }])
  })

  test('完了記録の終了時刻を同じプロジェクトの進行中の記録と重なるように修正すると重複を通知し保存しません', () => {
    ArrangeFor完了記録の終了時刻を同じプロジェクトの進行中の記録と重なるように修正すると重複を通知し保存しません()
    /** 進行中の記録と30分重なる終了時刻。 */
    const 修正後の終了時刻 = 開始時刻.add({ hours: 3, minutes: 30 })

    /** 完了記録の終了時刻を修正する操作。 */
    const 時刻を修正する = () => tested.correctTimes(先の完了記録.id, 開始時刻, 修正後の終了時刻)

    時刻を修正する.should.throw(TimeRecordOverlapError)
    repository.update.should.have.returnedTimes(0)
  })

  /** 完了記録と同じプロジェクトの12時開始の進行中記録を一覧に用意し、完了記録を更新対象として現在時刻を13時にします。 */
  function ArrangeFor完了記録の終了時刻を同じプロジェクトの進行中の記録と重なるように修正すると重複を通知し保存しません() {
    now = 開始時刻.add({ hours: 4 })
    arrangeListedRecordsForUpdate([先の完了記録, new TimeRecord('ongoing', 開始時刻.add({ hours: 3 }), null, 開発)], 先の完了記録)
  }

  test('修正後の開始時刻が同じプロジェクトの先の完了記録の終了と等しい場合は修正を保存します', () => {
    arrangeLaterRecordForUpdate()
    tested.correctTimes(後の完了記録.id, 先の終了時刻, 再終了時刻)

    repository.update.mock.results.should.toStrictEqual([{
      type: 'return',
      value: new TimeRecord(後の完了記録.id, 先の終了時刻, 再終了時刻, 開発),
    }])
  })

  test('修正後の開始時刻が同じプロジェクトの別の完了記録の終了より後なら修正を保存します', () => {
    arrangeLaterRecordForUpdate()
    /** 先の記録の終了より後に修正する開始時刻。 */
    const 修正後の開始時刻 = 後の完了記録.startedAt.subtract({ minutes: 15 })

    tested.correctTimes(後の完了記録.id, 修正後の開始時刻, 再終了時刻)

    repository.update.mock.results.should.toStrictEqual([{
      type: 'return',
      value: new TimeRecord(後の完了記録.id, 修正後の開始時刻, 再終了時刻, 開発),
    }])
  })

  test('修正後の期間が異なるプロジェクトの完了記録と一部重なっても修正を保存します', () => {
    /** 修正対象とは異なるプロジェクトの完了記録。 */
    const 資料作成の完了記録 = ArrangeFor修正後の期間が異なるプロジェクトの完了記録と一部重なっても修正を保存します()
    /** 異なるプロジェクトの記録と15分重なる終了時刻。 */
    const 修正後の終了時刻 = 資料作成の完了記録.startedAt.add({ minutes: 15 })

    tested.correctTimes(先の完了記録.id, 開始時刻, 修正後の終了時刻)

    repository.update.mock.results.should.toStrictEqual([{
      type: 'return',
      value: new TimeRecord(先の完了記録.id, 開始時刻, 修正後の終了時刻, 開発),
    }])
  })

  /**
   * 異なるプロジェクトの完了記録を先の完了記録とともに保存済みにし、先の記録を更新対象にします。
   * @returns 後に始まる異なるプロジェクトの完了記録。
   */
  function ArrangeFor修正後の期間が異なるプロジェクトの完了記録と一部重なっても修正を保存します() {
    /** 修正対象とは異なるプロジェクトの完了記録。 */
    const 資料作成の完了記録 = new TimeRecord('next', 終了時刻, 再終了時刻, new Project('資料作成', 'documentation'))
    arrangeListedRecordsForUpdate([先の完了記録, 資料作成の完了記録], 先の完了記録)
    return 資料作成の完了記録
  }

  /**
   * 先の完了記録と10時30分開始の進行中記録を保存済みにし、現在時刻を11時にします。
   * @param project 進行中記録の所属先。
   * @returns 更新対象として保存済みにした進行中記録。
   */
  function arrangeOngoingRecordForCorrection(project: Project): TimeRecord {
    /** 10時30分から進行中の修正対象。 */
    const 修正対象 = arrangeLaterRecordForUpdate(new TimeRecord('ongoing', 終了時刻, null, project))
    now = 再終了時刻
    return 修正対象
  }

  /**
   * 先の完了記録と指定された後の記録を保存済みとして開始順に一覧へ用意し、後の記録を更新対象にします。
   * @param record 更新対象の後の記録。省略時は既定の後の完了記録。
   * @returns 更新対象として保存済みにした記録。
   */
  function arrangeLaterRecordForUpdate(record = 後の完了記録): TimeRecord {
    arrangeListedRecordsForUpdate([先の完了記録, record], record)
    return record
  }
})

test.each([
  { name: '空の一覧', records: [] },
  {
    /** テスト結果に表示する条件または操作の名前。 */
    name: '保存順で記録中と終了済みの記録を含む一覧',
    /** この時点の記録一覧。 */
    records: [
      TimeRecord.start('first', 次の開始時刻),
      new TimeRecord('second', 開始時刻, 終了時刻),
    ],
  },
])('保存先が$nameを返すとそのまま記録一覧として取得できます', ({ records }) => {
  arrangeListedRecords(records)

  tested.getRecords().should.toStrictEqual(records)
  repository.all.should.have.callCount(1)
})

test('一覧を取得するたびに保存先のallを呼び出しその回の応答を返します', () => {
  arrangeSuccessiveRecordLists([最初の記録], [最初の記録, 次の記録])

  tested.getRecords().should.toStrictEqual([最初の記録])
  tested.getRecords().should.toStrictEqual([最初の記録, 次の記録])
  repository.all.should.have.callCount(2)
})

/**
 * 一覧取得の結果が要求ごとに指定順で変化する前提を用意します。
 * @param lists 各回の一覧取得で返す記録の配列。指定順で一回ずつ使います。
 */
function arrangeSuccessiveRecordLists(...lists: TimeRecord[][]) {
  for (const records of lists) repository.all.mockReturnValueOnce(records)
}

/**
 * 指定の記録を更新対象とし、指定時刻での終了結果が記録本来の規則に従う条件を用意します。
 * @param record 保存済みとしてテストの前提にする時間記録。
 * @param endTime 操作が現在時刻として受け取る終了時点。
 * @returns 終了要求で使う保存済みの記録。
 */
function arrangeSavedRecordForEnd(record: TimeRecord, endTime: Temporal.Instant) {
  now = endTime
  arrangeSavedRecordForUpdate(record)
  return record
}

/**
 * 保存済みの記録をその識別子で更新できる前提を用意します。
 * @param record 保存済みとしてテストの前提にする時間記録。
 */
function arrangeSavedRecordForUpdate(record: TimeRecord) {
  repository.update.mockImplementation((id, update) => {
    if (id !== record.id) throw new TimeRecordNotFoundError()
    return update(record)
  })
}

/**
 * 保存済み記録の更新が指定した例外で失敗する状態を用意します。
 * @param failure 保存先から送出させる例外。
 * @returns 同一性を照合するための指定した例外。
 */
function arrangeUpdateFailure(failure: Error) {
  repository.update.mockImplementation(() => { throw failure })
  return failure
}

/**
 * 指定した記録が保存済み一覧として取得できる前提を用意します。
 * @param records 保存先の一覧応答に含める記録。
 */
function arrangeListedRecords(records: TimeRecord[]) {
  repository.all.mockReturnValue(records)
}

/**
 * 一覧に保存済みの記録を用意し、そのうち指定した記録を更新対象にします。
 * @param records 保存先の一覧応答に含める記録。
 * @param record 更新対象の保存済み記録。
 */
function arrangeListedRecordsForUpdate(records: TimeRecord[], record: TimeRecord) {
  arrangeListedRecords(records)
  arrangeSavedRecordForUpdate(record)
}

/**
 * 指定の記録が保存済みで、基準の終了時刻より30分後に新しい記録の開始を試せる前提を用意します。
 * @param record 開始要求の時点で保存済みとして扱う記録。
 */
function arrangeStartWithSavedRecord(record: TimeRecord) {
  arrangeListedRecords([record])
  now = 終了時刻.add({ minutes: 30 })
}

/**
 * 保存先へ追加された記録の所属先と記録中かどうかを、追加された順で取得します。
 * @returns 追加要求ごとの所属先と記録中の状態を要求順に並べた配列。
 */
function addedRecordStates() {
  return repository.add.mock.calls.map(([record]) => ({
    project: record.project,
    isRecording: record.isRecording,
  }))
}
