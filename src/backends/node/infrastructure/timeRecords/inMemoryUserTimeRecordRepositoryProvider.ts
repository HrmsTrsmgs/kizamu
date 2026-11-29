import type { User } from 'kizamu-domain-typescript'
import type { TimeRecordRepository } from '../../application/timeRecordRepository.js'
import type { UserTimeRecordRepositoryProvider } from '../../application/userTimeRecordRepositoryProvider.js'
import { InMemoryTimeRecordRepository } from './inMemoryTimeRecordRepository.js'

/** 利用者ごとに独立した保存先をメモリに保持します。 */
export class InMemoryUserTimeRecordRepositoryProvider implements UserTimeRecordRepositoryProvider {
  private readonly repositories = new Map<string, TimeRecordRepository>()

  for(user: User): TimeRecordRepository {
    let repository = this.repositories.get(user.id)
    if (!repository) {
      repository = new InMemoryTimeRecordRepository()
      this.repositories.set(user.id, repository)
    }
    return repository
  }
}
