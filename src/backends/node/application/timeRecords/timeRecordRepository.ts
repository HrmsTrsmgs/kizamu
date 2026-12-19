import type { TimeRecord } from 'kizamu-domain-typescript'

/**
 * API呼び出しをまたいで作業記録を保持する保存先です。
 * 取得した記録は保存内容に一致し、保存時と同じインスタンスである必要はありません。
 */
export interface TimeRecordRepository {
  /**
   * 新しい作業記録を保存します。
   * @param record 追加する記録。後から同じ識別子で更新できます。
   */
  add(record: TimeRecord): Promise<void>
  /**
   * 指定した記録に変更を適用し、更新後の記録を返します。変更が失敗した場合は保存状態を変えません。
   * @param id 時間記録を特定する識別子。
   * @param update 保存済みの記録を受け取り、同じ識別子の更新後の記録を返す関数。
   * @returns 保存先へ反映した更新後の作業記録。
   * @throws {TimeRecordNotFoundError} 指定した識別子がこの保存先に存在しない場合。
   */
  update(id: string, update: (/** 更新処理に渡す保存済みの時間記録。 */ record: TimeRecord) => TimeRecord): Promise<TimeRecord>
  /**
   * 取得時点の一覧を返します。順序は未定義です。
   * @returns 取得時点の保存内容を反映した作業記録の配列。
   */
  all(): Promise<readonly TimeRecord[]>
}

/** 指定した作業記録が保存先に存在しないことを示します。 */
export class TimeRecordNotFoundError extends Error {}
