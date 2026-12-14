import type { TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordNotFoundError, type TimeRecordRepository } from '../../application/timeRecords/timeRecordRepository.js'

/** 一人分の作業記録をメモリに保持します。 */
export class InMemoryTimeRecordRepository implements TimeRecordRepository {
  /** 追加順に保持している、この保存先の現在の作業記録。 */
  private readonly records: TimeRecord[] = []

  /**
   * 指定された記録を保存します。
   * @param record 処理の対象となる一件の時間記録。
   */
  async add(record: TimeRecord): Promise<void> {
    this.records.push(record)
  }

  /**
   * 該当する記録に変換を適用し、保存した値を返します。
   * @param update 現在の記録を受け取る変換。例外になった場合は保存内容を維持します。
   * @throws TimeRecordNotFoundError 指定された識別子の記録がない場合。
   * @param id 時間記録を特定する識別子。
   * @returns 保存先に反映された更新後の作業記録。
   */
  async update(id: string, update: (/** 更新処理に渡す保存済みの時間記録。 */ record: TimeRecord) => TimeRecord): Promise<TimeRecord> {
    /** 指定した識別子と一致する記録の位置。 */
    const index = this.records.findIndex(
      /** @param record 目的の記録かどうか判定する一覧の一件。 */
      record => record.id === id)
    if (index === -1) throw new TimeRecordNotFoundError()
    this.records[index] = update(this.records[index])
    return this.records[index]
  }

  /**
   * 後続の追加・更新が反映されない、呼び出し時点の記録の配列を返します。
   * @returns 取得時点の作業記録の一覧。
   */
  async all(): Promise<readonly TimeRecord[]> {
    return [...this.records]
  }
}
