import { beforeEach, describe, test, vi } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { Project, TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordAlreadyEndedError, TimeRecordAlreadyRecordingError, TimeRecordOperations } from '../../../../../src/backends/node/application/timeRecords/timeRecordOperations.js'
import { TimeRecordNotFoundError } from '../../../../../src/backends/node/application/timeRecords/timeRecordRepository.js'
import { InMemoryTimeRecordRepository } from '../../../../../src/backends/node/infrastructure/timeRecords/inMemoryTimeRecordRepository.js'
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
  repository.add.mockResolvedValue(undefined)
  repository.all.mockResolvedValue([])
  /** 開始要求ごとのIDの違いを確認する、テストのたびにリセットする通し番号。 */
  let nextId = 1
  now = 開始時刻
  tested = new TimeRecordOperations(repository, () => 'issued-' + nextId++, () => now)
})

test('開始を要求するたびに発行元の識別子とその時点の現在時刻が返されます', async () => {
  /** 時計を進める前に開始し、最初のIDが発行された記録。 */
  const first = await tested.start()
  now = 次の開始時刻
  /** 時計を進めた後に開始した記録。IDと開始時刻の両方を最初の記録と区別します。 */
  const second = await tested.start()

  first.id.should.equal('issued-1')
  first.startedAt.should.deep.equal(開始時刻)
  second.id.should.equal('issued-2')
  second.startedAt.should.deep.equal(次の開始時刻)
})

test('記録を開始するたびに返した記録を要求順に保存先へ追加します', async () => {
  /** 最初の開始要求で返り、保存先に先に追加されたはずの記録。 */
  const first = await tested.start()
  /** 二番目の開始要求で返り、追加の二回目の引数になる記録。 */
  const second = await tested.start()

  repository.add.mock.calls.should.toStrictEqual([[first], [second]])
})

test('同じ識別子のプロジェクトが記録中なら二件目を開始できません', async () => {
  /** 開始要求で指定する現在のプロジェクト。 */
  const 開発 = new Project('開発', 'development')
  arrangeStartWithSavedRecord(new TimeRecord('existing', 開始時刻, null, new Project('開発（旧名）', 開発.id)))

  /** 同じプロジェクトで二件目を開始する要求。 */
  const 開始する = () => tested.start(開発)

  await 開始する().should.rejects.toThrow(Error)
  repository.add.should.have.callCount(0)
})

test('同じ保存先の同じプロジェクトを同時に開始すると一件だけ保存されます', async () => {
  const 保存先 = new InMemoryTimeRecordRepository()
  const 開発 = new Project('開発', 'development')
  const 一つ目 = new TimeRecordOperations(保存先, () => 'first', () => 開始時刻)
  const 二つ目 = new TimeRecordOperations(保存先, () => 'second', () => 開始時刻)

  const 結果 = await Promise.allSettled([一つ目.start(開発), 二つ目.start(開発)])

  結果.filter(item => item.status === 'fulfilled').should.have.length(1)
  結果.filter(item => item.status === 'rejected').should.have.length(1)
  const 失敗 = 結果.find(item => item.status === 'rejected')
  失敗?.reason.should.be.instanceOf(TimeRecordAlreadyRecordingError)
  ;(await 保存先.all()).should.have.length(1)
})

test('開始の保存が失敗しても同じプロジェクトで待機中の要求を実行できます', async () => {
  const 開発 = new Project('開発', 'development')
  const 障害 = new Error('storage failure')
  repository.add.mockRejectedValueOnce(障害)

  const 結果 = await Promise.allSettled([tested.start(開発), tested.start(開発), tested.start(開発)])

  結果[0].should.toStrictEqual({ status: 'rejected', reason: 障害 })
  結果[1].status.should.equal('fulfilled')
  結果[2].status.should.equal('fulfilled')
})

test('未指定の記録が進行中でも未指定の別の記録を開始して保存できます', async () => {
  /** プロジェクトを指定せず開始し、保存済みの記録。 */
  const 既存の記録 = TimeRecord.start('existing', 開始時刻)
  arrangeStartWithSavedRecord(既存の記録)

  await tested.start()

  addedRecordStates().should.toStrictEqual([{ project: undefined, isRecording: true }])
  repository.add.mock.calls.map(([record]) => record.id).should.not.include(既存の記録.id)
})

test('未指定の記録が進行中でも識別子のないプロジェクトで開始できます', async () => {
  arrangeStartWithSavedRecord(TimeRecord.start('existing', 開始時刻))
  const 未登録 = new Project('未登録')

  await tested.start(未登録)

  addedRecordStates().should.toStrictEqual([{ project: 未登録, isRecording: true }])
})

test('別のプロジェクトが記録中でも指定先の記録を開始できます', async () => {
  /** 進行中の記録の所属先。 */
  const 開発 = new Project('開発', 'development')
  /** 進行中の記録とは異なる、今回の開始先。 */
  const 資料作成 = new Project('資料作成', 'documentation')
  arrangeStartWithSavedRecord(new TimeRecord('existing', 開始時刻, null, 開発))

  await tested.start(資料作成)

  addedRecordStates().should.toStrictEqual([{ project: 資料作成, isRecording: true }])
})

test('終了済みの記録があるプロジェクトで再び記録を開始できます', async () => {
  /** 終了済みの記録の所属先であり、今回も指定するプロジェクト。 */
  const 開発 = new Project('開発', 'development')
  arrangeStartWithSavedRecord(new TimeRecord('existing', 開始時刻, 終了時刻, 開発))

  await tested.start(開発)

  addedRecordStates().should.toStrictEqual([{ project: 開発, isRecording: true }])
})

test('未指定の終了済み記録があっても未指定で再び記録を開始できます', async () => {
  arrangeStartWithSavedRecord(new TimeRecord('existing', 開始時刻, 終了時刻))

  await tested.start()

  addedRecordStates().should.toStrictEqual([{ project: undefined, isRecording: true }])
})

describe('記録中の記録の終了', () => {
  /** 終了の成功を確認するために用意する未終了記録。 */
  let record: TimeRecord

  beforeEach(() => {
    record = TimeRecord.start('record', 開始時刻)
    arrangeSavedRecordForEnd(record, 終了時刻)
  })

  test('指定した記録を終了すると、その識別子と開始時刻と今回の終了時刻が返されます', async () => {
    ;(await tested.end(record.id)).should.toStrictEqual(new TimeRecord(record.id, 開始時刻, 終了時刻))
    repository.update.mock.calls.map(([id]) => id).should.deep.equal([record.id])
  })
})

test('終了済みの記録の終了を要求すると終了済みのエラーが投げられます', async () => {
  /** 再終了の要求対象として保存済みの記録。 */
  const record = arrangeSavedRecordForEnd(new TimeRecord('record', 開始時刻, 終了時刻), 再終了時刻)

  /** 既に終了した記録の終了を要求し、操作層が通知する例外を確かめます。 */
  const 終了する = () => tested.end(record.id)

  await 終了する().should.rejects.toThrow(TimeRecordAlreadyEndedError)
})

test('保存先にない記録の終了を要求すると不在のエラーが投げられます', async () => {
  arrangeUpdateFailure(new TimeRecordNotFoundError())

  /** 保存先にないIDで終了を要求し、不在が伝わることを確かめます。 */
  const 終了する = () => tested.end('missing-id')

  await 終了する().should.rejects.toThrow(TimeRecordNotFoundError)
})

test('終了時に保存先で予期しない障害が起きると元のエラーを呼び出し元に返します', async () => {
  /** 保存先が送出したものと同一の例外が伝わるかを照合する基準。 */
  const failure = arrangeUpdateFailure(new Error('storage failure'))

  /** 予期しない保存障害が呼び出し元まで届くかを調べる終了操作。 */
  const 終了する = () => tested.end('record')

  await 終了する().should.rejects.toBe(failure)
})

test.each([
  { name: '空の一覧', records: [] },
  {
    /** テスト結果に表示する条件または操作の名前。 */
    name: '記録中と終了済みの記録を含む一覧',
    /** この時点の記録一覧。 */
    records: [
      TimeRecord.start('first', 次の開始時刻),
      new TimeRecord('second', 開始時刻, 終了時刻),
    ],
  },
])('保存先が$nameを返すと同じ内容の一覧を取得できます', async ({ records }) => {
  arrangeListedRecords(records)

  ;(await tested.getRecords()).should.have.deep.members(records)
  repository.all.should.have.callCount(1)
})

test('一覧を取得するたびに保存先のallを呼び出しその回の応答を返します', async () => {
  arrangeSuccessiveRecordLists([最初の記録], [最初の記録, 次の記録])

  ;(await tested.getRecords()).should.toStrictEqual([最初の記録])
  ;(await tested.getRecords()).should.have.deep.members([最初の記録, 次の記録])
  repository.all.should.have.callCount(2)
})

/**
 * 指定の記録を更新対象とし、指定時刻での終了結果が記録本来の規則に従う条件を用意します。
 * @param record 保存済みとしてテストの前提にする時間記録。
 * @param endTime 操作が現在時刻として受け取る終了時点。
 * @returns 終了要求で使う保存済みの記録。
 */
function arrangeSavedRecordForEnd(record: TimeRecord, endTime: Temporal.Instant) {
  now = endTime
  repository.update.mockImplementation(
    /**
     * @param _ 更新対象の識別子。この代役は用意した記録に更新処理を適用する。
     * @param update 現在の記録を受け取り、同じ識別子で保存する更新後の記録を返す関数。
     */
    async (_, update) => update(record))
  return record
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
  repository.all.mockResolvedValue(records)
}

/**
 * 一覧取得の結果が要求ごとに指定順で変化する前提を用意します。
 * @param lists 各回の一覧取得で返す記録の配列。指定順で一回ずつ使います。
 */
function arrangeSuccessiveRecordLists(...lists: TimeRecord[][]) {
  for (const records of lists) repository.all.mockResolvedValueOnce(records)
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
