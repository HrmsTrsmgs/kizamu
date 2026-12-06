import { beforeEach, describe, test, vi } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordAlreadyEndedError, TimeRecordOperations } from '../../../../../src/backends/node/application/timeRecords/timeRecordOperations.js'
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
const state = createTimeRecordRepositoryMock()
/** 操作が時計を読む瞬間に返す時刻。要求と要求の間で変更できます。 */
let now: Temporal.Instant
/** IDの発行順と現在時刻をテストから制御できる記録操作。 */
let tested: TimeRecordOperations

beforeEach(() => {
  vi.resetAllMocks()
  /** 開始要求ごとのIDの違いを確認する、テストのたびにリセットする通し番号。 */
  let nextId = 1
  now = 開始時刻
  tested = new TimeRecordOperations(state, () => 'issued-' + nextId++, () => now)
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

  state.add.mock.calls.should.toStrictEqual([[first], [second]])
})

// 04-業務-06 Nodeのプロジェクト指定時の二重開始防止は未実装です。このケースのRedに着手するときに解除します。
test.skip('同じ識別子のプロジェクトが記録中なら二件目を開始できません', () => {
  /** 開始要求で指定する現在のプロジェクト。 */
  const 開発 = new Project('開発', 'development')
  arrangeStartWithSavedRecord(new TimeRecord('existing', 開始時刻, null, new Project('開発（旧名）', 開発.id)))

  /** 同じプロジェクトで二件目を開始する要求。 */
  const 開始する = () => tested.start(開発)

  開始する.should.throw(Error)
  state.add.should.have.callCount(0)
})

// 04-業務-07 Nodeの未指定時の二重開始防止は未実装です。このケースのRedに着手するときに解除します。
test.skip('未指定の記録が進行中なら未指定の二件目を開始できません', () => {
  arrangeStartWithSavedRecord(TimeRecord.start('existing', 開始時刻))

  /** 未指定で二件目を開始する要求。 */
  const 開始する = () => tested.start()

  開始する.should.throw(Error)
  state.add.should.have.callCount(0)
})

// 04-業務-08 二重開始防止後も別の対象で開始できることを確認するため、このケースの着手時に解除します。
test.skip('別のプロジェクトが記録中でも指定先の記録を開始できます', () => {
  /** 進行中の記録の所属先。 */
  const 開発 = new Project('開発', 'development')
  /** 進行中の記録とは異なる、今回の開始先。 */
  const 資料作成 = new Project('資料作成', 'documentation')
  arrangeStartWithSavedRecord(new TimeRecord('existing', 開始時刻, null, 開発))

  tested.start(資料作成)

  addedRecordStates().should.toStrictEqual([{ project: 資料作成, isRecording: true }])
})

// 04-業務-09 二重開始防止後も同じプロジェクトで再開できることを確認するため、このケースの着手時に解除します。
test.skip('終了済みの記録があるプロジェクトで再び記録を開始できます', () => {
  /** 終了済みの記録の所属先であり、今回も指定するプロジェクト。 */
  const 開発 = new Project('開発', 'development')
  arrangeStartWithSavedRecord(new TimeRecord('existing', 開始時刻, 終了時刻, 開発))

  tested.start(開発)

  addedRecordStates().should.toStrictEqual([{ project: 開発, isRecording: true }])
})

// 04-業務-10 二重開始防止後も未指定で再開できることを確認するため、このケースの着手時に解除します。
test.skip('未指定の終了済み記録があっても未指定で再び記録を開始できます', () => {
  arrangeStartWithSavedRecord(new TimeRecord('existing', 開始時刻, 終了時刻))

  tested.start()

  addedRecordStates().should.toStrictEqual([{ project: undefined, isRecording: true }])
})

describe('記録中の記録の終了', () => {
  /** 終了の成功を確認するために用意する未終了記録。 */
  const record = TimeRecord.start('record', 開始時刻)

  beforeEach(() => {
    arrangeSavedRecordForEnd(record, 終了時刻)
  })

  test('指定した記録を終了すると、その識別子と開始時刻と今回の終了時刻が返されます', () => {
    tested.end(record.id).should.toStrictEqual(new TimeRecord(record.id, 開始時刻, 終了時刻))
    state.update.mock.calls.map(([id]) => id).should.deep.equal([record.id])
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
  state.all.should.have.callCount(1)
})

test('一覧を取得するたびに保存先のallを呼び出しその回の応答を返します', () => {
  /** 保存先が一回目と二回目のどちらの応答にも含める記録。 */
  const first = TimeRecord.start('first', 開始時刻)
  /** 保存先が二回目の応答にだけ含める記録。 */
  const second = TimeRecord.start('second', 次の開始時刻)
  arrangeSuccessiveRecordLists([first], [first, second])

  tested.getRecords().should.toStrictEqual([first])
  tested.getRecords().should.toStrictEqual([first, second])
  state.all.should.have.callCount(2)
})

/**
 * 保存先へ渡された更新関数を指定の記録に適用し、Domainの終了規則の結果を返すようにします。
 * @param record 保存済みとしてテストの前提にする時間記録。
 * @param endTime 操作が現在時刻として受け取る終了時点。
 * @returns 終了要求で使う保存済みの記録。
 */
function arrangeSavedRecordForEnd(record: TimeRecord, endTime: Temporal.Instant) {
  now = endTime
  state.update.mockImplementation(
    /**
     * @param _ 更新対象の識別子。この代役は用意した記録に更新処理を適用する。
     * @param update 現在の記録を受け取り、同じ識別子で保存する更新後の記録を返す関数。
     */
    (_, update) => update(record))
  return record
}

/** 更新時に指定した障害を発生させ、同一性の照合で使えるように返します。 */
function arrangeUpdateFailure(failure: Error) {
  state.update.mockImplementation(() => { throw failure })
  return failure
}

/** 一覧取得で指定した保存済みの記録を返します。 */
function arrangeListedRecords(records: TimeRecord[]) {
  state.all.mockReturnValue(records)
}

/** 一覧取得のたびに引数の順で異なる応答を返します。 */
function arrangeSuccessiveRecordLists(...lists: TimeRecord[][]) {
  for (const records of lists) state.all.mockReturnValueOnce(records)
}

/** 既存記録を保存済みとし、終了済み記録にも使う基準の終了時刻より後に開始要求を受けます。 */
function arrangeStartWithSavedRecord(record: TimeRecord) {
  arrangeListedRecords([record])
  now = 終了時刻.add({ minutes: 30 })
}

/** 保存先へ追加された記録の所属先と記録中かどうかを、追加された順で取得します。 */
function addedRecordStates() {
  return state.add.mock.calls.map(([record]) => ({
    project: record.project,
    isRecording: record.isRecording,
  }))
}
