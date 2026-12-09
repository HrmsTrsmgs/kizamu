import type { User } from 'kizamu-domain-typescript'
import type { TimeRecordRepository } from './timeRecordRepository.js'

/** 利用者ごとの保存先を提供します。 */
export interface UserTimeRecordRepositoryProvider {
  /**
   * この利用者に対応する作業記録の保存先を返します。
   * @param user 操作対象の保存先を決める利用者。
   * @returns 指定した利用者の作業記録だけを扱う保存先。
   */
  for(user: User): TimeRecordRepository
}
