import { describe } from 'vitest'
import { DatabaseTimeRecordRepository } from '../../../../../src/backends/node/infrastructure/timeRecords/databaseTimeRecordRepository.js'
import { timeRecordRepositoryContract } from './timeRecordRepositoryContract.js'

describe('インメモリDBに保存する記録', () => {
  timeRecordRepositoryContract(() => new DatabaseTimeRecordRepository(':memory:'), true)
})
