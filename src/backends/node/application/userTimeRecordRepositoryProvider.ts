import type { User } from 'kizamu-domain-typescript'
import type { TimeRecordRepository } from './timeRecordRepository.js'

/** 利用者ごとの保存先を参照し、開始時だけ作成します。 */
export interface UserTimeRecordRepositoryProvider {
  find(user: User): TimeRecordRepository | undefined
  getOrCreate(user: User): TimeRecordRepository
}
