import { beforeEach, test } from 'vitest'
import { TimeRecord, User } from 'kizamu-domain-typescript'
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
