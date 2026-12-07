import type { TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordNotFoundError, type TimeRecordRepository } from '../../application/timeRecords/timeRecordRepository.js'

/** 追加順を保って一人分の作業記録をメモリに保持します。 */
export class InMemoryTimeRecordRepository implements TimeRecordRepository {
  /** 一覧として公開する配列とは別に保持し、更新時は対象の位置だけを置き換えます。 */
  private readonly records: TimeRecord[] = []

  /**
   * 指定された記録を一覧の末尾に追加します。
   * @param record 処理の対象となる一件の時間記録。
   */
  async add(record: TimeRecord): Promise<void> {
    this.records.push(record)
  }

  /**
   * 該当する記録に変換を適用し、同じ位置に保存した値を返します。
   * @param update 現在の記録を受け取る変換。例外になった場合は保存内容を維持します。
   * @throws TimeRecordNotFoundError 指定された識別子の記録がない場合。
   * @param id 時間記録を特定する識別子。
   */
  async update(id: string, update: (/** 更新処理に渡す保存済みの時間記録。 */ record: TimeRecord) => TimeRecord): Promise<TimeRecord> {
    /** 更新対象の位置。追加順を保つため、見つけた位置に更新結果を戻します。 */
    const index = this.records.findIndex(
      /** @param record 目的の記録かどうか判定する一覧の一件。 */
      record => record.id === id)
    if (index === -1) throw new TimeRecordNotFoundError()
    this.records[index] = update(this.records[index])
    return this.records[index]
  }

  /** 後続の追加・更新が反映されない、呼び出し時点の記録の配列を追加順に返します。 */
  async all(): Promise<readonly TimeRecord[]> {
    return [...this.records]
  }
}
