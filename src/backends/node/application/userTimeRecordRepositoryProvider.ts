import type { User } from 'kizamu-domain-typescript'
import type { TimeRecordRepository } from './timeRecordRepository.js'

/** 利用者ごとの保存先を提供します。 */
export interface UserTimeRecordRepositoryProvider {
  for(user: User): TimeRecordRepository
}
