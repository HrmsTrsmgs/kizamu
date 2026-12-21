import { Temporal } from 'temporal-polyfill'
import type { Project } from './project.js'
import type { TimeRecord } from './timeRecord.js'

/**
 * 作業記録を期間とプロジェクトで探すための条件です。指定していない項目では絞り込みません。
 * 条件を加える操作は新しい検索条件を返します。非 null のプロジェクトを指定すると識別子が同じ記録だけに一致し、所属のない記録には一致しません。
 * null を指定すると、所属のない記録だけに一致し、プロジェクトに属する記録には一致しません。
 */
export class TimeRecordSearchCriteria {
  /** 期間の始まり。指定していない場合は undefined です。 */
  private periodStart?: Temporal.Instant

  /** 期間の終わり。指定していない場合は undefined です。 */
  private periodEnd?: Temporal.Instant

  /** 所属の条件として指定された値。指定していない場合は undefined、null を指定した場合は null です。 */
  private project?: Project | null

  /**
   * 指定した時刻以降に開始した記録だけに絞る条件を加えます。
   * @param instant 期間の始まり。ちょうどこの時刻に開始した記録を含みます。
   * @returns この条件を加えた新しい検索条件。
   */
  startedFrom(instant: Temporal.Instant): TimeRecordSearchCriteria {
    /** 期間の始まりを加え、期間の終わりと所属の条件を引き継いだ新しい検索条件です。 */
    const criteria = new TimeRecordSearchCriteria()
    criteria.periodStart = instant
    criteria.periodEnd = this.periodEnd
    criteria.project = this.project
    return criteria
  }

  /**
   * 指定した時刻より前に開始した記録だけに絞る条件を加えます。
   * @param instant 期間の終わり。ちょうどこの時刻に開始した記録は含みません。
   * @returns この条件を加えた新しい検索条件。
   */
  startedBefore(instant: Temporal.Instant): TimeRecordSearchCriteria {
    /** 期間の始まりと所属の条件を引き継ぎ、期間の終わりを加えた新しい検索条件です。 */
    const criteria = new TimeRecordSearchCriteria()
    criteria.periodStart = this.periodStart
    criteria.periodEnd = instant
    criteria.project = this.project
    return criteria
  }

  /**
   * 指定した所属の記録だけに絞る条件を加えます。
   * @param project 記録の所属先。識別子で照合します。null は所属のない記録だけに一致する条件を表します。
   * @returns この条件を加えた新しい検索条件。
   */
  belongingTo(project: Project | null): TimeRecordSearchCriteria {
    /** 期間の始まりと終わりを引き継ぎ、所属の条件を加えた新しい検索条件です。 */
    const criteria = new TimeRecordSearchCriteria()
    criteria.periodStart = this.periodStart
    criteria.periodEnd = this.periodEnd
    criteria.project = project
    return criteria
  }

  /**
   * 記録が指定済みの条件をすべて満たすかどうかを調べます。
   * @param record 条件と照合する作業記録。
   * @returns すべての条件を満たす場合に true。
   */
  matches(record: TimeRecord): boolean {
    return (this.periodStart === undefined || Temporal.Instant.compare(record.startedAt, this.periodStart) >= 0)
      && (this.periodEnd === undefined || Temporal.Instant.compare(record.startedAt, this.periodEnd) < 0)
      && (this.project === undefined
        || (this.project === null
          ? record.project === undefined
          : record.project !== undefined && record.project.id === this.project.id))
  }
}
