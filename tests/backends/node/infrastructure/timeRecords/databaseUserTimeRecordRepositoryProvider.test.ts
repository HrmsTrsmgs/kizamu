import { beforeEach, expect, test } from 'vitest'
import { TimeRecord, TimeRecordAlreadyEndedError, User } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { TimeRecordNotFoundError } from '../../../../../src/backends/node/application/timeRecords/timeRecordRepository.js'
import type { UserTimeRecordRepositoryProvider } from '../../../../../src/backends/node/application/timeRecords/userTimeRecordRepositoryProvider.js'
import { DatabaseTimeRecordRepository } from '../../../../../src/backends/node/infrastructure/timeRecords/databaseTimeRecordRepository.js'
import { DatabaseUserTimeRecordRepositoryProvider } from '../../../../../src/backends/node/infrastructure/timeRecords/databaseUserTimeRecordRepositoryProvider.js'

/** 一つのインメモリSQLiteを使う利用者別の保存先。 */
let tested: UserTimeRecordRepositoryProvider

beforeEach(({ onTestFinished }) => {
  const database = new DatabaseTimeRecordRepository(':memory:')
  onTestFinished(() => database[Symbol.asyncDispose]())
  tested = new DatabaseUserTimeRecordRepositoryProvider(database)
})

test('同じSQLiteに二人分の記録を保存すると、それぞれの一覧には本人の記録だけが含まれます', async () => {
  const 本人 = new User('first-user')
  const 別の利用者 = new User('second-user')
  const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
  const 本人の記録 = TimeRecord.start('first-record', 開始時刻)
  const 別の利用者の記録 = TimeRecord.start('second-record', 開始時刻)

  await tested.for(本人).add(本人の記録)
  await tested.for(別の利用者).add(別の利用者の記録)

  ;(await tested.for(本人).all()).should.toStrictEqual([本人の記録])
  ;(await tested.for(別の利用者).all()).should.toStrictEqual([別の利用者の記録])
})

test('別の利用者が本人の未終了記録を終了しようとするとTimeRecordNotFoundErrorとなり、本人の記録は変わりません', async () => {
  const 本人 = new User('first-user')
  const 別の利用者 = new User('second-user')
  const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
  const 終了時刻 = Temporal.Instant.from('2026-08-01T10:00:00Z')
  const 本人の未終了記録 = TimeRecord.start('first-record', 開始時刻)
  await tested.for(本人).add(本人の未終了記録)

  await tested.for(別の利用者).update(本人の未終了記録.id, record => record.end(終了時刻))
    .should.rejects.toThrow(TimeRecordNotFoundError)
  ;(await tested.for(本人).all()).should.toStrictEqual([本人の未終了記録])
})

// Nodeの利用者別更新 1: 本人の記録を終了する更新が未実装のため。実装に着手するときに解除します。
test.skip('本人が所属のない未終了記録を終了すると、更新結果と本人の一覧に終了済みの同じ記録が返ります', async () => {
  const { 本人ID, 未終了記録 } = await arrangeUnfinishedRecordForOwner()
  const 本人の保存先 = tested.for(new User(本人ID))
  const 終了時刻 = Temporal.Instant.from('2026-08-01T10:00:00Z')
  const 終了済みの記録 = new TimeRecord(未終了記録.id, 未終了記録.startedAt, 終了時刻)

  ;(await 本人の保存先.update(未終了記録.id, record => record.end(終了時刻))).should.toStrictEqual(終了済みの記録)
  ;(await 本人の保存先.all()).should.toStrictEqual([終了済みの記録])
})

// Nodeの利用者別更新 2: 本人の終了更新を実装した後、同じ記録の終了が競合する処理に着手するときに解除します。
test.skip('同じ未終了記録を本人が並行して終了すると、一方だけが成功し、その終了時刻が保存されます', async () => {
  const { 本人ID, 未終了記録 } = await arrangeUnfinishedRecordForOwner()
  const 終了時刻の候補 = [
    Temporal.Instant.from('2026-08-01T10:00:00Z'),
    Temporal.Instant.from('2026-08-01T11:00:00Z'),
  ]

  const 終了結果 = await Promise.allSettled(終了時刻の候補.map(async 終了時刻 => {
    await tested.for(new User(本人ID)).update(未終了記録.id, record => record.end(終了時刻))
    return 終了時刻
  }))

  終了結果.filter(結果 => 結果.status === 'rejected').should.toStrictEqual([
    { status: 'rejected', reason: expect.any(TimeRecordAlreadyEndedError) },
  ])
  const 成功した終了時刻 = 終了結果.filter(結果 => 結果.status === 'fulfilled').map(結果 => 結果.value)
  ;(await tested.for(new User(本人ID)).all()).should.toStrictEqual(
    成功した終了時刻.map(終了時刻 => new TimeRecord(未終了記録.id, 未終了記録.startedAt, 終了時刻)),
  )
})

async function arrangeUnfinishedRecordForOwner() {
  const 本人ID = 'first-user'
  const 未終了記録 = TimeRecord.start('first-record', Temporal.Instant.from('2026-08-01T09:00:00Z'))
  await tested.for(new User(本人ID)).add(未終了記録)
  return { 本人ID, 未終了記録 }
}
