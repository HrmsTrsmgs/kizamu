import { beforeEach, test, vi } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord, User } from 'kizamu-domain-typescript'
import { TimeRecordOperationsFactory } from '../../../../../src/backends/node/application/timeRecords/timeRecordOperationsFactory.js'
import type { UserTimeRecordRepositoryProvider } from '../../../../../src/backends/node/application/timeRecords/userTimeRecordRepositoryProvider.js'
import { createTimeRecordRepositoryMock } from '../../test/createTimeRecordRepositoryMock.js'

/** ファクトリーが生成した操作に同じ時計が渡されたかを確かめる固定時刻。 */
const 操作時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
/** 利用者が指定された順序と、各人の保存先の使い分けを観測する代役。 */
const repositories = {
  /** 指定の利用者に対応する保存先を返す代役。 */
  for: vi.fn<UserTimeRecordRepositoryProvider['for']>()
}
/** 保存先の提供元と既知のID・時計を関連付けた記録操作ファクトリー。 */
let tested: TimeRecordOperationsFactory

beforeEach(() => {
  repositories.for.mockReset()
  tested = new TimeRecordOperationsFactory(repositories, () => 'issued-id', () => 操作時刻)
})

test('利用者を指定するとその利用者の保存先を使う記録操作が得られます', () => {
  /** 最初の保存先に結び付ける利用者。 */
  const 本人 = new User('first-user')
  /** 二番目に操作を作成し、別の保存先へ接続する利用者。 */
  const 別の利用者 = new User('second-user')
  /** 最初の保存先の一覧にだけ含まれる記録。 */
  const 本人の記録 = TimeRecord.start('first', 操作時刻)
  /** 二人目の操作が正しい保存先に接続したことを区別する記録。 */
  const 別の利用者の記録 = TimeRecord.start('second', 操作時刻)
  利用者ごとの保存先を設定する([本人, 本人の記録], [別の利用者, 別の利用者の記録])

  tested.for(本人).getRecords().should.toStrictEqual([本人の記録])
  tested.for(別の利用者).getRecords().should.toStrictEqual([別の利用者の記録])
  repositories.for.mock.calls.should.toStrictEqual([[本人], [別の利用者]])
})

test('提供された記録操作はFactoryに指定した識別子の発行元と時計を使います', () => {
  repositories.for.mockReturnValue(createTimeRecordRepositoryMock())

  tested.for(new User('first-user')).start().should.toStrictEqual(TimeRecord.start('issued-id', 操作時刻))
})

/**
 * 提供元から利用者ごとに渡す、一件の記録を一覧として返す保存先を作ります。
 * @param record 保存済みとしてテストの前提にする時間記録。
 */
function 一覧を返す保存先を用意する(record: TimeRecord) {
  /** 他の利用者と独立に一覧応答を設定する保存先。 */
  const repository = createTimeRecordRepositoryMock()
  repository.all.mockReturnValue([record])
  return repository
}

/**
 * 利用者とその利用者だけに保存された記録を対応づけます。
 * @param entries 利用者と保存済み記録の組み合わせ。
 */
function 利用者ごとの保存先を設定する(...entries: [User, TimeRecord][]) {
  /** 利用者の識別子ごとに用意した独立の保存先。 */
  const byUser = new Map(entries.map(([user, record]) => [user.id, 一覧を返す保存先を用意する(record)]))
  repositories.for.mockImplementation(/** @param user 本人用の保存先を取得する利用者。 */ user => {
    /** 操作の対象となる利用者の保存先。 */
    const repository = byUser.get(user.id)
    if (!repository) throw new Error('Unexpected user in repository factory test')
    return repository
  })
}
