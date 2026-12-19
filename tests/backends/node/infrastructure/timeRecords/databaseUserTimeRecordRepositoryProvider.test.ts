import { beforeEach, expect, test } from 'vitest'
import { TimeRecord, TimeRecordAlreadyEndedError, User } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { TimeRecordNotFoundError } from '../../../../../src/backends/node/application/timeRecords/timeRecordRepository.js'
import type { UserTimeRecordRepositoryProvider } from '../../../../../src/backends/node/application/timeRecords/userTimeRecordRepositoryProvider.js'
import { DatabaseTimeRecordRepository } from '../../../../../src/backends/node/infrastructure/timeRecords/databaseTimeRecordRepository.js'
import { DatabaseUserTimeRecordRepositoryProvider } from '../../../../../src/backends/node/infrastructure/timeRecords/databaseUserTimeRecordRepositoryProvider.js'

/** 一つのインメモリSQLiteを使う利用者別の保存先。 */
let tested: UserTimeRecordRepositoryProvider
/** 記録を所有する利用者。 */
let 本人: User
/** 記録を開始する時点。 */
let 開始時刻: Temporal.Instant
/** 開始より後の、記録を終了する時点。 */
let 終了時刻: Temporal.Instant

beforeEach(({ onTestFinished }) => {
  const database = new DatabaseTimeRecordRepository(':memory:')
  onTestFinished(() => database[Symbol.asyncDispose]())
  tested = new DatabaseUserTimeRecordRepositoryProvider(database)
  本人 = new User('first-user')
  開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
  終了時刻 = Temporal.Instant.from('2026-08-01T10:00:00Z')
})

/** 保存先のSQLiteを共有していても、利用者ごとの一覧が分かれることを確かめます。 */
test('同じSQLiteに二人分の記録を保存すると、それぞれの一覧には本人の記録だけが含まれます', async () => {
  const 別の利用者 = new User('second-user')
  const 本人の記録 = TimeRecord.start('first-record', 開始時刻)
  const 別の利用者の記録 = TimeRecord.start('second-record', 開始時刻)

  await tested.for(本人).add(本人の記録)
  await tested.for(別の利用者).add(別の利用者の記録)

  ;(await tested.for(本人).all()).should.toStrictEqual([本人の記録])
  ;(await tested.for(別の利用者).all()).should.toStrictEqual([別の利用者の記録])
})

/** 他の利用者の記録は更新の対象にならず、記録がない場合と同じ失敗になることを確かめます。 */
test('別の利用者が本人の未終了記録を終了しようとするとTimeRecordNotFoundErrorとなり、本人の記録は変わりません', async () => {
  const 別の利用者 = new User('second-user')
  const { 未終了記録: 本人の未終了記録 } = await arrangeUnfinishedRecordForOwner()

  await tested.for(別の利用者).update(本人の未終了記録.id, record => record.end(終了時刻))
    .should.rejects.toThrow(TimeRecordNotFoundError)
  ;(await tested.for(本人).all()).should.toStrictEqual([本人の未終了記録])
})

/** 同じ識別子の利用者から取得した保存先で記録を終了でき、結果が保存されることを確かめます。 */
test('本人が所属のない未終了記録を終了すると更新結果と本人の一覧に終了済みの同じ記録が返ります', async () => {
  const { 本人の保存先, 未終了記録 } =
    await ArrangeFor本人が所属のない未終了記録を終了すると更新結果と本人の一覧に終了済みの同じ記録が返ります()
  const 終了済みの記録 = new TimeRecord(未終了記録.id, 未終了記録.startedAt, 終了時刻)

  ;(await 本人の保存先.update(未終了記録.id, record => record.end(終了時刻))).should.toStrictEqual(終了済みの記録)
  ;(await 本人の保存先.all()).should.toStrictEqual([終了済みの記録])
})

/**
 * 本人の未終了記録を保存し、保存時とは別の利用者インスタンスで本人の保存先を取得します。
 * @returns 本人の保存先と、保存した未終了記録。
 */
async function ArrangeFor本人が所属のない未終了記録を終了すると更新結果と本人の一覧に終了済みの同じ記録が返ります() {
  const { 未終了記録 } = await arrangeUnfinishedRecordForOwner()
  const 本人の保存先 = tested.for(new User(本人.id))
  return { 本人の保存先, 未終了記録 }
}

/** 重なった終了要求が要求順に適用され、後の要求が先の終了時刻を上書きしないことを確かめます。 */
test('本人が同じ未終了記録の終了を、前の要求の完了を待たずに続けて要求すると、先の要求の終了時刻が保存され、後の要求はTimeRecordAlreadyEndedErrorになります', async () => {
  const { 未終了記録, 一つ目の保存先, 二つ目の保存先, 先に要求する終了時刻, 後に要求する終了時刻 } =
    await ArrangeFor本人が同じ未終了記録の終了を前の要求の完了を待たずに続けて要求すると先の要求の終了時刻が保存され後の要求はTimeRecordAlreadyEndedErrorになります()
  const 先の時刻で終了した記録 = new TimeRecord(未終了記録.id, 未終了記録.startedAt, 先に要求する終了時刻)

  const 終了結果 = await Promise.allSettled([
    一つ目の保存先.update(未終了記録.id, record => record.end(先に要求する終了時刻)),
    二つ目の保存先.update(未終了記録.id, record => record.end(後に要求する終了時刻)),
  ])

  終了結果.should.toStrictEqual([
    { status: 'fulfilled', value: 先の時刻で終了した記録 },
    { status: 'rejected', reason: expect.any(TimeRecordAlreadyEndedError) },
  ])
  ;(await tested.for(本人).all()).should.toStrictEqual([先の時刻で終了した記録])
})

/**
 * 本人の未終了記録を保存し、本人の保存先を二つと、互いに異なる二つの終了時刻を用意します。
 * @returns 保存した未終了記録、二つの保存先、先と後に要求する終了時刻。
 */
async function ArrangeFor本人が同じ未終了記録の終了を前の要求の完了を待たずに続けて要求すると先の要求の終了時刻が保存され後の要求はTimeRecordAlreadyEndedErrorになります() {
  const { 未終了記録 } = await arrangeUnfinishedRecordForOwner()
  const 一つ目の保存先 = tested.for(new User(本人.id))
  const 二つ目の保存先 = tested.for(new User(本人.id))
  const 先に要求する終了時刻 = Temporal.Instant.from('2026-08-01T10:00:00Z')
  const 後に要求する終了時刻 = Temporal.Instant.from('2026-08-01T11:00:00Z')
  return { 未終了記録, 一つ目の保存先, 二つ目の保存先, 先に要求する終了時刻, 後に要求する終了時刻 }
}

/**
 * 本人の保存先に、開始時刻から始まる未終了記録を一件保存します。
 * @returns 保存した未終了記録。
 */
async function arrangeUnfinishedRecordForOwner() {
  const 未終了記録 = TimeRecord.start('first-record', 開始時刻)
  await tested.for(本人).add(未終了記録)
  return { 未終了記録 }
}
