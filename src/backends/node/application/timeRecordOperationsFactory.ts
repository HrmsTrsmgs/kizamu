import { TimeRecordOperations, type TimeRecordIdAndTimeProvider, type TimeRecordRepository } from './timeRecordOperations.js'
import type { User } from 'kizamu-domain-typescript'

/** 認証済みの利用者に、その人の記録操作を提供します。 */
export class TimeRecordOperationsFactory {
  private readonly repositories = new Map<string, TimeRecordRepository>()

  /** createRepository は利用者の最初の開始時に独立した空の保存先を用意します。 */
  constructor(
    private readonly createRepository: () => TimeRecordRepository,
    private readonly idAndTimeProvider: TimeRecordIdAndTimeProvider,
  ) {}

  for(user: User): TimeRecordOperations {
    return new TimeRecordOperations({
      find: () => this.repositories.get(user.id),
      getOrCreate: () => this.getOrCreateRepository(user),
    }, this.idAndTimeProvider)
  }

  private getOrCreateRepository(user: User): TimeRecordRepository {
    let repository = this.repositories.get(user.id)
    if (!repository) {
      repository = this.createRepository()
      this.repositories.set(user.id, repository)
    }
    return repository
  }
}
