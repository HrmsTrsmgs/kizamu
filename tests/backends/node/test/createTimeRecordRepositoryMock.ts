import { vi } from 'vitest'
import type { TimeRecordRepository } from '../../../../src/backends/node/application/timeRecords/timeRecordRepository.js'

/**
 * 記録を実際には保存せず、保存先への要求を観測し応答を設定できる代役を用意します。
 * @returns 追加・更新・一覧取得の要求と応答を設定できる保存先の代役。
 */
export function createTimeRecordRepositoryMock() {
  return {
    /** 保存先への追加要求を記録する代役。 */
    add: vi.fn<TimeRecordRepository['add']>().mockResolvedValue(undefined),
    /** 保存済み記録の更新要求を記録する代役。 */
    update: vi.fn<TimeRecordRepository['update']>(),
    /** 保存先から返す一覧を用意する代役。 */
    all: vi.fn<TimeRecordRepository['all']>(),
  }
}
