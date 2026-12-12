import type { Temporal } from 'temporal-polyfill'
import type { Project } from './project.js'
import type { TimeRecord } from './timeRecord.js'

/**
 * 作業記録を期間とプロジェクトで探すための条件です。指定していない項目では絞り込みません。
 * 条件を加える操作は新しい検索条件を返します。現在は各操作が未実装エラーを送出します。
 */
export class TimeRecordSearchCriteria {
  /**
   * 指定した時刻以降に開始した記録だけに絞る条件を加えます。現在は未実装エラーを送出します。
   * @param _instant 期間の始まり。ちょうどこの時刻に開始した記録を含みます。
   * @returns 契約上は、この条件を加えた新しい検索条件。
   * @throws {Error} 現在は未実装のため、常に送出します。
   */
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  startedFrom(_instant: Temporal.Instant): TimeRecordSearchCriteria {
    throw new Error('Not implemented')
  }

  /**
   * 指定した時刻より前に開始した記録だけに絞る条件を加えます。現在は未実装エラーを送出します。
   * @param _instant 期間の終わり。ちょうどこの時刻に開始した記録は含みません。
   * @returns 契約上は、この条件を加えた新しい検索条件。
   * @throws {Error} 現在は未実装のため、常に送出します。
   */
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  startedBefore(_instant: Temporal.Instant): TimeRecordSearchCriteria {
    throw new Error('Not implemented')
  }

  /**
   * 指定した所属の記録だけに絞る条件を加えます。現在は未実装エラーを送出します。
   * @param _project 記録の所属先。識別子で照合します。null は所属のない記録を表します。
   * @returns 契約上は、この条件を加えた新しい検索条件。
   * @throws {Error} 現在は未実装のため、常に送出します。
   */
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  belongingTo(_project: Project | null): TimeRecordSearchCriteria {
    throw new Error('Not implemented')
  }

  /**
   * 記録が指定済みの条件をすべて満たすかどうかを調べます。現在は未実装エラーを送出します。
   * @param _record 条件と照合する作業記録。
   * @returns 契約上は、すべての条件を満たす場合に true。
   * @throws {Error} 現在は未実装のため、常に送出します。
   */
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  matches(_record: TimeRecord): boolean {
    throw new Error('Not implemented')
  }
}
