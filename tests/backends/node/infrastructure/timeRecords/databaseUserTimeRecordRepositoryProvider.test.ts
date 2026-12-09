import { beforeEach, expect, test } from 'vitest'
import { TimeRecord, TimeRecordAlreadyEndedError, User } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { TimeRecordNotFoundError } from '../../../../../src/backends/node/application/timeRecords/timeRecordRepository.js'
import type { UserTimeRecordRepositoryProvider } from '../../../../../src/backends/node/application/timeRecords/userTimeRecordRepositoryProvider.js'
import { DatabaseTimeRecordRepository } from '../../../../../src/backends/node/infrastructure/timeRecords/databaseTimeRecordRepository.js'
import { DatabaseUserTimeRecordRepositoryProvider } from '../../../../../src/backends/node/infrastructure/timeRecords/databaseUserTimeRecordRepositoryProvider.js'

/** 一つのインメモリSQLiteを使う利用者別の保存先。 */
let tested: UserTimeRecordRepositoryProvider
let 本人: User
let 開始時刻: Temporal.Instant
let 終了時刻: Temporal.Instant
let 別の終了時刻: Temporal.Instant

beforeEach(({ onTestFinished }) => {
  const database = new DatabaseTimeRecordRepository(':memory:')
  onTestFinished(() => database[Symbol.asyncDispose]())
  tested = new DatabaseUserTimeRecordRepositoryProvider(database)
  本人 = new User('first-user')
  開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
  終了時刻 = Temporal.Instant.from('2026-08-01T10:00:00Z')
  別の終了時刻 = Temporal.Instant.from('2026-08-01T11:00:00Z')
})

test('同じSQLiteに二人分の記録を保存すると、それぞれの一覧には本人の記録だけが含まれます', async () => {
  const 別の利用者 = new User('second-user')
  const 本人の記録 = TimeRecord.start('first-record', 開始時刻)
  const 別の利用者の記録 = TimeRecord.start('second-record', 開始時刻)

  await tested.for(本人).add(本人の記録)
  await tested.for(別の利用者).add(別の利用者の記録)

  ;(await tested.for(本人).all()).should.toStrictEqual([本人の記録])
  ;(await tested.for(別の利用者).all()).should.toStrictEqual([別の利用者の記録])
})

test('別の利用者が本人の未終了記録を終了しようとするとTimeRecordNotFoundErrorとなり、本人の記録は変わりません', async () => {
  const 別の利用者 = new User('second-user')
  const { 未終了記録: 本人の未終了記録 } = await arrangeUnfinishedRecordForOwner()

  await tested.for(別の利用者).update(本人の未終了記録.id, record => record.end(終了時刻))
    .should.rejects.toThrow(TimeRecordNotFoundError)
  ;(await tested.for(本人).all()).should.toStrictEqual([本人の未終了記録])
})

test('本人が所属のない未終了記録を終了すると更新結果と本人の一覧に終了済みの同じ記録が返ります', async () => {
  const { 本人の保存先, 未終了記録 } =
    await ArrangeFor本人が所属のない未終了記録を終了すると更新結果と本人の一覧に終了済みの同じ記録が返ります()
  const 終了済みの記録 = new TimeRecord(未終了記録.id, 未終了記録.startedAt, 終了時刻)

  ;(await 本人の保存先.update(未終了記録.id, record => record.end(終了時刻))).should.toStrictEqual(終了済みの記録)
  ;(await 本人の保存先.all()).should.toStrictEqual([終了済みの記録])
})

async function ArrangeFor本人が所属のない未終了記録を終了すると更新結果と本人の一覧に終了済みの同じ記録が返ります() {
  const { 未終了記録 } = await arrangeUnfinishedRecordForOwner()
  const 本人の保存先 = tested.for(new User(本人.id))
  return { 本人の保存先, 未終了記録 }
}

test('同じ未終了記録を本人が並行して終了すると、一方だけが成功し、その終了時刻が保存されます', async () => {
  const { 未終了記録, 一つ目の保存先, 二つ目の保存先 } =
    await ArrangeFor同じ未終了記録を本人が並行して終了すると一方だけが成功しその終了時刻が保存されます()

  const 終了結果 = await Promise.allSettled([
    { 保存先: 一つ目の保存先, 終了時刻 },
    { 保存先: 二つ目の保存先, 終了時刻: 別の終了時刻 },
  ].map(async ({ 保存先, 終了時刻 }) => {
    await 保存先.update(未終了記録.id, record => record.end(終了時刻))
    return 終了時刻
  }))

  終了結果.filter(結果 => 結果.status === 'rejected').should.toStrictEqual([
    { status: 'rejected', reason: expect.any(TimeRecordAlreadyEndedError) },
  ])
  const 成功した終了時刻 = 終了結果.filter(結果 => 結果.status === 'fulfilled').map(結果 => 結果.value)
  成功した終了時刻.should.have.length(1)
  ;(await tested.for(new User(本人.id)).all()).should.toStrictEqual([
    new TimeRecord(未終了記録.id, 未終了記録.startedAt, 成功した終了時刻[0]),
  ])
})

async function ArrangeFor同じ未終了記録を本人が並行して終了すると一方だけが成功しその終了時刻が保存されます() {
  const { 未終了記録 } = await arrangeUnfinishedRecordForOwner()
  const 一つ目の保存先 = tested.for(new User(本人.id))
  const 二つ目の保存先 = tested.for(new User(本人.id))
  return { 未終了記録, 一つ目の保存先, 二つ目の保存先 }
}
async function arrangeUnfinishedRecordForOwner() {
  const 未終了記録 = TimeRecord.start('first-record', 開始時刻)
  await tested.for(本人).add(未終了記録)
  return { 未終了記録 }
}
