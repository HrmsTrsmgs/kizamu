import type { User } from 'kizamu-domain-typescript'
import type { TimeRecordRepository } from '../../application/timeRecords/timeRecordRepository.js'
import type { UserTimeRecordRepositoryProvider } from '../../application/timeRecords/userTimeRecordRepositoryProvider.js'
import { InMemoryTimeRecordRepository } from './inMemoryTimeRecordRepository.js'

/** 利用者ごとに独立した保存先をメモリに保持します。 */
export class InMemoryUserTimeRecordRepositoryProvider implements UserTimeRecordRepositoryProvider {
  /** 利用者識別子をキーに、プロバイダーが存続する間は同じ保存先を保持します。 */
  private readonly repositories = new Map<string, TimeRecordRepository>()

  /**
   * 識別子が一致する利用者には既存の保存先を、初めての利用者には空の保存先を返します。
   * @param user 操作対象の保存先を決める利用者。
   */
  for(user: User): TimeRecordRepository {
    /** 既に割り当てた本人の保存先。初回だけ新規のリポジトリを登録します。 */
    let repository = this.repositories.get(user.id)
    if (!repository) {
      repository = new InMemoryTimeRecordRepository()
      this.repositories.set(user.id, repository)
    }
    return repository
  }
}
