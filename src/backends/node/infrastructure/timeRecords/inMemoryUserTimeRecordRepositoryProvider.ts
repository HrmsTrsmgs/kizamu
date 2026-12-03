import type { User } from 'kizamu-domain-typescript'
import type { TimeRecordRepository } from '../../application/timeRecords/timeRecordRepository.js'
import type { UserTimeRecordRepositoryProvider } from '../../application/timeRecords/userTimeRecordRepositoryProvider.js'
import { InMemoryTimeRecordRepository } from './inMemoryTimeRecordRepository.js'
import { getOrCreateUserRepository } from '../getOrCreateUserRepository.js'

/** 利用者ごとに独立した保存先をメモリに保持します。 */
export class InMemoryUserTimeRecordRepositoryProvider implements UserTimeRecordRepositoryProvider {
  /** 利用者識別子をキーに、プロバイダーが存続する間は同じ保存先を保持します。 */
  private readonly repositories = new Map<string, TimeRecordRepository>()

  /**
   * 識別子が一致する利用者には既存の保存先を、初めての利用者には空の保存先を返します。
   * @param user 操作対象の保存先を決める利用者。
   */
  for(user: User): TimeRecordRepository {
    return getOrCreateUserRepository(this.repositories, user.id, () => new InMemoryTimeRecordRepository())
  }
}
