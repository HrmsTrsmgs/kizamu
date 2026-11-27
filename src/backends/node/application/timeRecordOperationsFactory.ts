import { TimeRecordOperations, type TimeRecordSources, type TimeRecordRepository } from './timeRecordOperations.js'
import type { User } from 'kizamu-domain-typescript'

/** 認証済みの利用者に、その人の記録操作を提供します。 */
export class TimeRecordOperationsFactory {
  private readonly states = new Map<string, TimeRecordRepository>()

  /** createState は利用者の最初の開始時に独立した空の保存先を用意します。 */
  constructor(private readonly createState: () => TimeRecordRepository, private readonly sources: TimeRecordSources) {}

  for(user: User): TimeRecordOperations {
    return new TimeRecordOperations({
      find: () => this.states.get(user.id),
      getOrCreate: () => this.getOrCreateState(user),
    }, this.sources)
  }

  private getOrCreateState(user: User): TimeRecordRepository {
    let state = this.states.get(user.id)
    if (!state) {
      state = this.createState()
      this.states.set(user.id, state)
    }
    return state
  }
}
