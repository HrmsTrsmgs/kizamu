import { TimeRecord, TimeRecordAlreadyEndedError as DomainTimeRecordAlreadyEndedError } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'
import type { TimeRecordRepository } from './timeRecordRepository.js'

export type TimeRecordIdProvider = () => string
export type TimeProvider = () => Temporal.Instant

/** 指定した利用者本人の作業記録を操作します。 */
export class TimeRecordOperations {
  constructor(
    private readonly repository: TimeRecordRepository,
    private readonly idProvider: TimeRecordIdProvider,
    private readonly timeProvider: TimeProvider,
  ) {}

  start(): TimeRecord {
    const record = TimeRecord.start(this.idProvider(), this.timeProvider())
    this.repository.add(record)
    return record
  }

  /** 指定した記録を終了します。対象が存在しない場合や終了済みの場合はエラーを投げます。 */
  end(id: string): TimeRecord {
    try {
      return this.repository.update(id, (record) => record.end(this.timeProvider()))
    } catch (error) {
      if (error instanceof DomainTimeRecordAlreadyEndedError) throw new TimeRecordAlreadyEndedError()
      throw error
    }
  }

  getRecords(): readonly TimeRecord[] {
    return this.repository.all()
  }
}

/** 指定した作業記録がすでに終了していることを示します。 */
export class TimeRecordAlreadyEndedError extends Error {}
