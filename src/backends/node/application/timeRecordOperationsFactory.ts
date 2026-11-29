import type { User } from 'kizamu-domain-typescript'
import { TimeRecordOperations, type TimeRecordIdProvider, type TimeProvider } from './timeRecordOperations.js'
import type { UserTimeRecordRepositoryProvider } from './userTimeRecordRepositoryProvider.js'

/** 認証済みの利用者に、その人の記録操作を提供します。 */
export class TimeRecordOperationsFactory {
  constructor(
    private readonly repositoryProvider: UserTimeRecordRepositoryProvider,
    private readonly idProvider: TimeRecordIdProvider,
    private readonly timeProvider: TimeProvider,
  ) {}

  for(user: User): TimeRecordOperations {
    return new TimeRecordOperations(this.repositoryProvider.for(user), this.idProvider, this.timeProvider)
  }
}
