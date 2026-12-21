import { beforeEach, describe, test } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord, TimeRecordAlreadyEndedError } from 'kizamu-domain-typescript'
import { TimeRecordNotFoundError, type TimeRecordRepository } from '../../../../../src/backends/node/application/timeRecords/timeRecordRepository.js'

/**
 * 空の一覧、追加した記録の取得、更新の成功・失敗、取得済み一覧の独立性という保存先共通の契約を登録します。
 * @param createRepository 各テストに空の保存先を用意する関数。
 */
export function timeRecordRepositoryContract(createRepository: () => TimeRecordRepository) {
  /** 最初の記録を開始する時点。 */
  const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
  /** 次の記録を開始する時点。 */
  const 次の開始時刻 = Temporal.Instant.from('2026-08-01T09:30:00Z')
  /** 正常な更新と終了済みの記録の復元に使う終了時刻。 */
  const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
  /** 各ケースの直前に作る、実装ごとの空の保存先。 */
  let tested: TimeRecordRepository
  /** 早い時刻に開始した記録。識別子を指定する更新の対象にします。 */
  let 最初の記録: TimeRecord
  /** 遅い時刻に開始した別の記録。他の記録の更新からの独立性を確かめます。 */
  let 次の記録: TimeRecord

  beforeEach(() => {
    tested = createRepository()
    最初の記録 = TimeRecord.start('first', 開始時刻)
    次の記録 = TimeRecord.start('second', 次の開始時刻)
  })

  test('作業記録を追加していない場合は空の一覧を取得できます', async () => {
    ;(await tested.all()).should.toStrictEqual([])
  })

  test('空の保存先で記録を更新するとTimeRecordNotFoundErrorが投げられます', async () => {
    /** 空の保存先で更新を試し、見つからなかったときの例外を観測する操作。 */
    const 更新する = () => tested.update(最初の記録.id,
      /** @param record 処理の対象となる一件の時間記録。 */
      record => record.end(終了時刻))

    await 更新する().should.rejects.toThrow(TimeRecordNotFoundError)
    ;(await tested.all()).should.toStrictEqual([])
  })

  test('作業記録を一件追加すると一覧にはその記録だけが含まれます', async () => {
    await tested.add(最初の記録)

    ;(await tested.all()).should.toStrictEqual([最初の記録])
  })

  test('終了済みの作業記録を追加すると終了時刻を含む記録を取得できます', async () => {
    const 終了した記録 = 最初の記録.end(終了時刻)

    await tested.add(終了した記録)

    ;(await tested.all()).should.toStrictEqual([終了した記録])
  })

  test('作業記録を二件追加すると一覧にはその二件だけが含まれます', async () => {
    await tested.add(次の記録)
    await tested.add(最初の記録)

    ;(await tested.all()).should.have.deep.members([最初の記録, 次の記録])
  })

  test('一覧の取得後に記録を追加・更新しても取得済みの一覧は取得時点の内容を保ちます', async () => {
    await arrangeSavedRecords(最初の記録)
    /** 後から記録を追加・更新しても、取得時点の内容が保たれるかを確かめる一覧。 */
    const 一覧 = await tested.all()

    await tested.add(次の記録)
    /** 更新後の新しい一覧に含まれるはずの内容。 */
    const 終了した記録 = 最初の記録.end(終了時刻)
    await tested.update(最初の記録.id,
      /** @param record 処理の対象となる一件の時間記録。 */
      (record) => record.end(終了時刻))

    一覧.should.toStrictEqual([最初の記録])
    ;(await tested.all()).should.have.deep.members([終了した記録, 次の記録])
  })

  test('更新処理が失敗しても保存済みの記録は変わりません', async () => {
    /** 更新関数内の再終了を失敗させるため、最初から終了時刻を持たせた記録。 */
    const 終了済みの記録 = new TimeRecord(最初の記録.id, 開始時刻, 終了時刻)
    await arrangeSavedRecords(最初の記録, 次の記録)
    await tested.update(最初の記録.id,
      /** @param record 終了済みにする記録。 */
      record => record.end(終了時刻))

    /** 終了済みの記録を再度終了し、変換の例外が保存内容に影響しないことを確かめる操作。 */
    const 更新する = () => tested.update(終了済みの記録.id,
      /** @param record 処理の対象となる一件の時間記録。 */
      record => record.end(終了時刻.add({
        /** テストで基準時刻をずらす分数。 */
        minutes: 30
      })))

    await 更新する().should.rejects.toThrow(TimeRecordAlreadyEndedError)
    ;(await tested.all()).should.have.deep.members([終了済みの記録, 次の記録])
  })

  test('開始時刻を更新すると再取得した記録にも変更が反映されます', async () => {
    await arrangeSavedRecords(最初の記録)

    await tested.update(最初の記録.id,
      /** @param record 変更する記録。 */
      record => new TimeRecord(record.id, 次の開始時刻, record.endedAt, record.project))

    ;(await tested.all()).should.toStrictEqual([
      new TimeRecord(最初の記録.id, 次の開始時刻, null),
    ])
  })

  describe('二件の記録が保存済みのとき', () => {
    beforeEach(async () => {
      await arrangeSavedRecords(最初の記録, 次の記録)
    })

    test('指定した記録を更新すると更新後の記録が返り一覧にはその記録だけ変更が反映されます', async () => {
      /** 更新結果と、一覧に含まれる内容の両方を照合する期待値。 */
      const 終了した記録 = 最初の記録.end(終了時刻)

      ;(await tested.update(最初の記録.id,
        /** @param record 処理の対象となる一件の時間記録。 */
        record => record.end(終了時刻))).should.toStrictEqual(終了した記録)

      ;(await tested.all()).should.have.deep.members([終了した記録, 次の記録])
    })

    test('未保存の記録を更新するとTimeRecordNotFoundErrorが投げられ、保存済みの記録は変わりません', async () => {
      /** 他の記録が存在する保存先で、未登録の識別子を指定する更新操作。 */
      const 更新する = () => tested.update('unsaved',
        /** @param record 処理の対象となる一件の時間記録。 */
        (record) => record.end(終了時刻))
      await 更新する().should.rejects.toThrow(TimeRecordNotFoundError)
      ;(await tested.all()).should.have.deep.members([最初の記録, 次の記録])
    })
  })

  /**
   * 記録を引数の順で保存しておきます。
   * @param records 共通の保存先契約の前提として追加する記録。
   */
  async function arrangeSavedRecords(...records: TimeRecord[]) {
    for (const record of records) await tested.add(record)
  }
}
