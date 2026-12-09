import type { User } from 'kizamu-domain-typescript'
import type { TimeRecordRepository } from '../../application/timeRecords/timeRecordRepository.js'
import type { UserTimeRecordRepositoryProvider } from '../../application/timeRecords/userTimeRecordRepositoryProvider.js'
import { InMemoryTimeRecordRepository } from './inMemoryTimeRecordRepository.js'
import { getOrCreateUserRepository } from '../getOrCreateUserRepository.js'

/** 利用者ごとに独立した保存先をメモリに保持します。 */
export class InMemoryUserTimeRecordRepositoryProvider implements UserTimeRecordRepositoryProvider {
  /** このプロバイダーの存続中に各利用者に割り当てられた保存先。 */
  private readonly repositories = new Map<string, TimeRecordRepository>()

  /**
   * 識別子が一致する利用者には既存の保存先を、初めての利用者には空の保存先を返します。
   * @param user 操作対象の保存先を決める利用者。
   * @returns この利用者に割り当てられたメモリ上の作業記録保存先。
   */
  for(user: User): TimeRecordRepository {
    return getOrCreateUserRepository(this.repositories, user.id, () => new InMemoryTimeRecordRepository())
  }
}
