import type { TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordNotFoundError } from '../../application/timeRecordOperations.js'
import type { TimeRecordRepository } from '../../application/timeRecordOperations.js'

export class InMemoryTimeRecordRepository implements TimeRecordRepository {
  private readonly records: TimeRecord[] = []

  add(record: TimeRecord): void {
    this.records.push(record)
  }

  find(id: string): TimeRecord | undefined {
    const index = this.findIndex(id)
    return index === -1 ? undefined : this.records[index]
  }

  replace(record: TimeRecord): void {
    const index = this.findIndex(record.id)
    if (index === -1) throw new TimeRecordNotFoundError()
    this.records[index] = record
  }

  private findIndex(id: string): number {
    return this.records.findIndex((record) => record.id === id)
  }

  all(): readonly TimeRecord[] {
    return this.records
  }
}
