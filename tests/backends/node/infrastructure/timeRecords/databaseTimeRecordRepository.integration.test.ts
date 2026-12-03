import { describe } from 'vitest'
import { DatabaseTimeRecordRepository } from '../../../../../src/backends/node/infrastructure/timeRecords/databaseTimeRecordRepository.js'
import { timeRecordRepositoryContract } from './timeRecordRepositoryContract.js'

// DB保存契約 1: 保存先の接続方法とテスト領域の隔離・破棄を整え、DB実装のRedに着手するときに解除する。
describe.skip('DBに保存する記録', () => {
  timeRecordRepositoryContract(() => new DatabaseTimeRecordRepository('test-storage'))
})
