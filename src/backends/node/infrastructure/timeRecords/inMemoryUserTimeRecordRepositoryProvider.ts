import type { User } from 'kizamu-domain-typescript'
import type { TimeRecordRepository } from '../../application/timeRecordRepository.js'
import type { UserTimeRecordRepositoryProvider } from '../../application/userTimeRecordRepositoryProvider.js'

/** 記録を開始した利用者ごとに、独立した保存先をメモリに保持します。 */
export class InMemoryUserTimeRecordRepositoryProvider implements UserTimeRecordRepositoryProvider {
  private readonly repositories = new Map<string, TimeRecordRepository>()

  /** createRepository は利用者の最初の開始時に独立した空の保存先を用意します。 */
  constructor(private readonly createRepository: () => TimeRecordRepository) {}

  find(user: User): TimeRecordRepository | undefined {
    return this.repositories.get(user.id)
  }

  getOrCreate(user: User): TimeRecordRepository {
    let repository = this.repositories.get(user.id)
    if (!repository) {
      repository = this.createRepository()
      this.repositories.set(user.id, repository)
    }
    return repository
  }
}
