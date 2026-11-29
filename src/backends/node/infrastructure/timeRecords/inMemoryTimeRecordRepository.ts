import type { TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordNotFoundError, type TimeRecordRepository } from '../../application/timeRecordRepository.js'

export class InMemoryTimeRecordRepository implements TimeRecordRepository {
  private readonly records: TimeRecord[] = []

  add(record: TimeRecord): void {
    this.records.push(record)
  }

  update(id: string, update: (record: TimeRecord) => TimeRecord): TimeRecord {
    const index = this.records.findIndex(record => record.id === id)
    if (index === -1) throw new TimeRecordNotFoundError()
    this.records[index] = update(this.records[index])
    return this.records[index]
  }

  all(): readonly TimeRecord[] {
    return [...this.records]
  }
}
