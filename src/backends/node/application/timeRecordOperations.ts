import { TimeRecord, type User } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'
import { TimeRecordNotFoundError } from './timeRecordRepository.js'
import type { UserTimeRecordRepositoryProvider } from './userTimeRecordRepositoryProvider.js'

export type TimeRecordIdProvider = () => string
export type TimeProvider = () => Temporal.Instant

/** 指定した利用者本人の作業記録を操作します。 */
export class TimeRecordOperations {
  constructor(
    private readonly user: User,
    private readonly repositoryProvider: UserTimeRecordRepositoryProvider,
    private readonly idProvider: TimeRecordIdProvider,
    private readonly timeProvider: TimeProvider,
  ) {}

  start(): TimeRecord {
    const repository = this.repositoryProvider.getOrCreate(this.user)
    const record = TimeRecord.start(this.idProvider(), this.timeProvider())
    repository.add(record)
    return record
  }

  /** 指定した記録を終了します。保存先に存在しない場合は TimeRecordNotFoundError を投げます。 */
  end(id: string): TimeRecord {
    const repository = this.repositoryProvider.find(this.user)
    if (!repository) throw new TimeRecordNotFoundError()
    const record = repository.find(id)
    if (!record) throw new TimeRecordNotFoundError()
    const ended = record.end(this.timeProvider())
    repository.replace(ended)
    return ended
  }

  getRecords(): readonly TimeRecord[] {
    return this.repositoryProvider.find(this.user)?.all() ?? []
  }
}
