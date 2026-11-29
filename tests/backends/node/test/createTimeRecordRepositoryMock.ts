import { vi } from 'vitest'
import type { TimeRecordRepository } from '../../../../src/backends/node/application/timeRecordRepository.js'

/** 保存先への要求と応答を、保存処理を実行せずに検証・設定します。 */
export function createTimeRecordRepositoryMock() {
  return {
    add: vi.fn<TimeRecordRepository['add']>(),
    update: vi.fn<TimeRecordRepository['update']>(),
    all: vi.fn<TimeRecordRepository['all']>(),
  }
}
