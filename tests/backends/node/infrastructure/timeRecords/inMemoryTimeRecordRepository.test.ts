import { describe } from 'vitest'
import { InMemoryTimeRecordRepository } from '../../../../../src/backends/node/infrastructure/timeRecords/inMemoryTimeRecordRepository.js'
import { timeRecordRepositoryContract } from './timeRecordRepositoryContract.js'

describe('メモリ上の記録', () => {
  timeRecordRepositoryContract(() => new InMemoryTimeRecordRepository())
})
