import { beforeEach, test, vi } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord, User } from 'kizamu-domain-typescript'
import { TimeRecordOperationsFactory } from '../../../../src/backends/node/application/timeRecordOperationsFactory.js'
import type { UserTimeRecordRepositoryProvider } from '../../../../src/backends/node/application/userTimeRecordRepositoryProvider.js'
import { createTimeRecordRepositoryMock } from '../test/createTimeRecordRepositoryMock.js'

const 操作時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
const repositories = { for: vi.fn<UserTimeRecordRepositoryProvider['for']>() }
let tested: TimeRecordOperationsFactory

beforeEach(() => {
  repositories.for.mockReset()
  tested = new TimeRecordOperationsFactory(repositories, () => 'issued-id', () => 操作時刻)
})

test('利用者を指定するとその利用者の保存先を使う記録操作が得られます', () => {
  const 本人 = new User('first-user')
  const 別の利用者 = new User('second-user')
  const 本人の記録 = TimeRecord.start('first', 操作時刻)
  const 別の利用者の記録 = TimeRecord.start('second', 操作時刻)
  repositories.for.mockReturnValueOnce(一覧を返す保存先を用意する(本人の記録))
    .mockReturnValueOnce(一覧を返す保存先を用意する(別の利用者の記録))

  tested.for(本人).getRecords().should.toStrictEqual([本人の記録])
  tested.for(別の利用者).getRecords().should.toStrictEqual([別の利用者の記録])
  repositories.for.mock.calls.should.toStrictEqual([[本人], [別の利用者]])
})

test('提供された記録操作はFactoryに指定した識別子の発行元と時計を使います', () => {
  repositories.for.mockReturnValue(createTimeRecordRepositoryMock())

  tested.for(new User('first-user')).start().should.toStrictEqual(TimeRecord.start('issued-id', 操作時刻))
})

function 一覧を返す保存先を用意する(record: TimeRecord) {
  const repository = createTimeRecordRepositoryMock()
  repository.all.mockReturnValue([record])
  return repository
}
