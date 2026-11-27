import { TimeRecord } from 'kizamu-domain-typescript'
import type { Temporal } from 'temporal-polyfill'

/**
 * API呼び出しをまたいで作業記録を保持する保存先です。
 * 取得した記録は保存内容に一致し、保存時と同じインスタンスである必要はありません。
 */
export interface TimeRecordRepository {
  add(record: TimeRecord): void
  find(id: string): TimeRecord | undefined
  replace(record: TimeRecord): void
  all(): readonly TimeRecord[]
}

/** 一人の利用者の保存先を参照し、開始時だけ作成します。 */
export interface UserTimeRecordStore {
  find(): TimeRecordRepository | undefined
  getOrCreate(): TimeRecordRepository
}

export interface TimeRecordSources {
  newId(): string
  now(): Temporal.Instant
}

/** 指定した作業記録が保存先に存在しないことを示します。 */
export class TimeRecordNotFoundError extends Error {}

export class TimeRecordOperations {
  constructor(private readonly store: UserTimeRecordStore, private readonly sources: TimeRecordSources) {}

  start(): TimeRecord {
    const state = this.store.getOrCreate()
    const record = TimeRecord.start(this.sources.newId(), this.sources.now())
    state.add(record)
    return record
  }

  /** 指定した記録を終了します。保存先に存在しない場合は TimeRecordNotFoundError を投げます。 */
  end(id: string): TimeRecord {
    const state = this.store.find()
    if (!state) throw new TimeRecordNotFoundError()
    const record = state.find(id)
    if (!record) throw new TimeRecordNotFoundError()
    const ended = record.end(this.sources.now())
    state.replace(ended)
    return ended
  }

  getRecords(): readonly TimeRecord[] {
    return this.store.find()?.all() ?? []
  }
}
