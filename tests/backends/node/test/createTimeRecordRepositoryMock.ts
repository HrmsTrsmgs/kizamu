import { vi } from 'vitest'
import type { TimeRecordRepository } from '../../../../src/backends/node/application/timeRecords/timeRecordRepository.js'

/** 保存先への要求と応答を、保存処理を実行せずに検証・設定します。 */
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
