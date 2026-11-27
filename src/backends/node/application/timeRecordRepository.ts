import type { TimeRecord } from 'kizamu-domain-typescript'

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

/** 指定した作業記録が保存先に存在しないことを示します。 */
export class TimeRecordNotFoundError extends Error {}
