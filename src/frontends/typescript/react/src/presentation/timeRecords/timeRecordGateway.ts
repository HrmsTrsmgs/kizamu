import type { Project, TimeRecord } from 'kizamu-domain-typescript'

/** ログイン中の利用者の作業記録を画面から取得・開始・終了するための窓口。 */
export type TimeRecordGateway = {
  /** 記録の初期一覧を取得します。 */
  getTimeRecords: () => Promise<readonly TimeRecord[]>
  /** 作業記録の開始を要求し、確定した記録を返します。 */
  startTimeRecord: (/** 新しい記録の所属先。 */ project?: Project) => Promise<TimeRecord>
  /** 指定された作業記録を終了し、終了が確定した記録を返します。 */
  endTimeRecord: (/** 終了要求の対象となる時間記録。 */ record: TimeRecord) => Promise<TimeRecord>
}
