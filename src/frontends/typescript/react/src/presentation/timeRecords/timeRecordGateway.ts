import type { Project, TimeRecord } from 'kizamu-domain-typescript'

/**
 * ログイン中の利用者の作業記録を画面から取得・開始・終了・削除・復元するための窓口。
 * 各操作は、再認証が必要になった場合は AuthenticationRequiredError で、それ以外の失敗は通常の例外で Promise が拒否されます。
 */
export type TimeRecordGateway = {
  /**
   * 記録の初期一覧を取得します。
   * @returns ログイン中の利用者の作業記録一覧を返す Promise。
   */
  getTimeRecords: () => Promise<readonly TimeRecord[]>
  /**
   * 作業記録の開始を要求します。
   * @param project 新しい記録の所属先。未指定で開始する場合は省略します。
   * @returns 開始時刻が確定した進行中の記録を返す Promise。
   */
  startTimeRecord: (project?: Project) => Promise<TimeRecord>
  /**
   * 指定された作業記録の終了を要求します。
   * @param record 終了要求の対象となる、画面で保持している作業記録。
   * @returns 終了時刻が確定した同じ識別子の作業記録を返す Promise。
   */
  endTimeRecord: (record: TimeRecord) => Promise<TimeRecord>
  /**
   * 指定された作業記録の削除を要求します。進行中の記録も指定できます。
   * @param record 削除要求の対象となる、画面で保持している作業記録。
   * @returns 削除が確定した時点で解決する Promise。
   */
  deleteTimeRecord: (record: TimeRecord) => Promise<void>
  /**
   * 直近に削除した作業記録を、削除前の内容のまま元に戻すよう要求します。
   * @param record 復元要求の対象となる、直近に削除した作業記録。
   * @returns 復元が確定した時点で解決する Promise。
   */
  restoreTimeRecord: (record: TimeRecord) => Promise<void>
}
