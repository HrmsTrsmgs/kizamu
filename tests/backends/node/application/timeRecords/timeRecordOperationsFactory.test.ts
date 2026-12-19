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
/** 操作を行う本人。 */
let 本人: User

beforeEach(() => {
  本人 = new User('first-user')
  repositories.for.mockReset()
  repositories.for.mockReturnValue(createTimeRecordRepositoryMock())
  tested = new TimeRecordOperationsFactory(repositories, () => 'issued-id', () => 操作時刻)
})

test('利用者を指定するとその利用者の保存先を使う記録操作が得られます', async () => {
  /** 本人とは異なる保存先を利用する利用者。 */
  const 別の利用者 = new User('second-user')
  /** 本人の保存先のみに含まれる記録。 */
  const 本人の記録 = TimeRecord.start('first', 操作時刻)
  /** 別の利用者の保存先のみに含まれる記録。 */
  const 別の利用者の記録 = TimeRecord.start('second', 操作時刻)
  arrangeIndependentRepositories(本人の記録, 別の利用者, 別の利用者の記録)

  ;(await tested.for(本人).getRecords()).should.toStrictEqual([本人の記録])
  ;(await tested.for(別の利用者).getRecords()).should.toStrictEqual([別の利用者の記録])
  repositories.for.mock.calls.should.toStrictEqual([[本人], [別の利用者]])
})

/**
 * 異なる二人の利用者に、それぞれ一件の固有の記録を持つ保存先を割り当てます。
 * @param 本人の記録 既定の利用者の保存先に返す記録。
 * @param 別の利用者 既定の利用者とは異なる保存先を取得する利用者。
 * @param 別の利用者の記録 別の利用者の保存先だけに含める記録。
 */
function arrangeIndependentRepositories(本人の記録: TimeRecord, 別の利用者: User, 別の利用者の記録: TimeRecord) {
  /** 利用者の識別子ごとに用意した独立の保存先。 */
  const byUser = new Map([
    [本人.id, arrangeRepositoryWithRecord(本人の記録)],
    [別の利用者.id, arrangeRepositoryWithRecord(別の利用者の記録)],
  ])
  repositories.for.mockImplementation(/** @param user 本人用の保存先を取得する利用者。 */ user => {
    /** 操作の対象となる利用者の保存先。 */
    const repository = byUser.get(user.id)
    if (!repository) throw new Error('Unexpected user in repository factory test')
    return repository
  })
}

test('提供された記録操作はFactoryに指定した識別子の発行元と時計を使います', async () => {
  ;(await tested.for(本人).start()).should.toStrictEqual(TimeRecord.start('issued-id', 操作時刻))
})

/**
 * 指定した一件が取得可能な、利用者別の保存先として使う代役を用意します。
 * @param record 保存済みとしてテストの前提にする時間記録。
 * @returns 指定した一件を一覧として返す新しい保存先の代役。
 */
function arrangeRepositoryWithRecord(record: TimeRecord) {
  /** 他の利用者と独立に一覧応答を設定する保存先。 */
  const repository = createTimeRecordRepositoryMock()
  repository.all.mockResolvedValue([record])
  return repository
}
