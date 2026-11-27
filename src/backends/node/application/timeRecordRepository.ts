import type { TimeRecord } from 'kizamu-domain-typescript'

/**
 * API呼び出しをまたいで作業記録を保持する保存先です。
 * 取得した記録は保存内容に一致し、保存時と同じインスタンスである必要はありません。
 */
export interface TimeRecordRepository {
  add(record: TimeRecord): void
  /** 指定した記録に変更を適用し、更新後の記録を返します。変更が失敗した場合は保存状態を変えません。 */
  update(id: string, update: (record: TimeRecord) => TimeRecord): TimeRecord
  /** 保存順の取得時点の一覧を返します。 */
  all(): readonly TimeRecord[]
}

/** 指定した作業記録が保存先に存在しないことを示します。 */
export class TimeRecordNotFoundError extends Error {}
