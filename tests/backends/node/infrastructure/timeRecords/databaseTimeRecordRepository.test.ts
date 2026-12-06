import { describe } from 'vitest'
import { DatabaseTimeRecordRepository } from '../../../../../src/backends/node/infrastructure/timeRecords/databaseTimeRecordRepository.js'
import { timeRecordRepositoryContract } from './timeRecordRepositoryContract.js'

// SQLite保存契約 1: インメモリSQLiteの保存実装に着手するときに解除する。
describe.skip('インメモリDBに保存する記録', () => {
  timeRecordRepositoryContract(() => new DatabaseTimeRecordRepository(':memory:'))
})
