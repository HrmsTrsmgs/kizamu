import { beforeEach, describe, test } from 'vitest'
import { TimeRecord, User } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { TimeRecordNotFoundError } from '../../../../../src/backends/node/application/timeRecords/timeRecordRepository.js'
import { InMemoryUserTimeRecordRepositoryProvider } from '../../../../../src/backends/node/infrastructure/timeRecords/inMemoryUserTimeRecordRepositoryProvider.js'

/** 記録を保存する本人。同じ識別子で作り直した利用者からの取得にも使います。 */
const 利用者 = new User('first-user')
/** 独立した保存先を割り当てる相手。本人の記録が混入していないかを確かめます。 */
const 別の利用者 = new User('second-user')
/** 二人の記録を同じ時刻に開始し、識別子と所有者の違いで見分けます。 */
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
/** 本人の保存先だけで更新できるはずの未終了記録。 */
const 記録 = TimeRecord.start('record', 開始時刻)
/** 各テストで空の状態から利用者別の保存先を割り当てるプロバイダー。 */
let tested: InMemoryUserTimeRecordRepositoryProvider

beforeEach(() => {
  tested = new InMemoryUserTimeRecordRepositoryProvider()
})

test('記録のない利用者の保存先を取得すると空の一覧が得られます', async () => {
  ;(await tested.for(利用者).all()).should.toStrictEqual([])
})

describe('利用者の記録を保存したとき', () => {
  beforeEach(async () => {
    await tested.for(利用者).add(記録)
  })

  test('同じ識別子の利用者の保存先を取得すると、既に保存した記録を取得できます', async () => {
    ;(await tested.for(new User(利用者.id)).all()).should.toStrictEqual([記録])
  })

  test('別の利用者の保存先には、本人の記録が入りません', async () => {
    ;(await tested.for(別の利用者).all()).should.toStrictEqual([])
  })

  test('同じ利用者でも別のプロバイダーの保存先には元の記録が入りません', async () => {
    ;(await new InMemoryUserTimeRecordRepositoryProvider().for(利用者).all()).should.toStrictEqual([])
  })

  describe('別の利用者にも記録があるとき', () => {
    /** 別の利用者も自分の記録を持っている条件を作るための記録。 */
    const 別の利用者の記録 = TimeRecord.start('other-record', 開始時刻)

    beforeEach(async () => {
      await tested.for(別の利用者).add(別の利用者の記録)
    })

    test('それぞれの保存先から本人の記録だけを取得できます', async () => {
      ;(await tested.for(利用者).all()).should.toStrictEqual([記録])
      ;(await tested.for(別の利用者).all()).should.toStrictEqual([別の利用者の記録])
    })

    test('自分の記録を持つ利用者でも他人の記録は更新できず本人の保存先でのみ更新できます', async () => {
      /** 更新を拒否された場合と本人の更新が成功した場合とで共用する終了時刻。 */
      const 終了時刻 = 開始時刻.add({
        /** テストで基準時刻をずらす時間数。 */
        hours: 1
      })
      /** 別の利用者の保存先で本人の記録IDを指定する操作。呼び出し時の例外を確かめます。 */
      const 他人の記録を更新する = () => tested.for(別の利用者).update(記録.id,
        /** @param record 処理の対象となる一件の時間記録。 */
        record => record.end(終了時刻))

      await 他人の記録を更新する().should.rejects.toThrow(TimeRecordNotFoundError)
      ;(await tested.for(別の利用者).all()).should.toStrictEqual([別の利用者の記録])
      ;(await tested.for(利用者).all()).should.toStrictEqual([記録])

      /** 本人の保存先が返した更新結果。一覧に同じ内容が保存されたことを照合します。 */
      const 終了済みの記録 = await tested.for(利用者).update(記録.id,
        /** @param record 処理の対象となる一件の時間記録。 */
        record => record.end(終了時刻))

      ;(await tested.for(利用者).all()).should.toStrictEqual([終了済みの記録])
      終了済みの記録.should.have.property('endedAt').that.deep.equal(終了時刻)
    })
  })
})
