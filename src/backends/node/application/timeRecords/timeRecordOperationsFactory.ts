import type { User } from 'kizamu-domain-typescript'
import { TimeRecordOperations, type TimeRecordIdProvider, type TimeProvider } from './timeRecordOperations.js'
import type { UserTimeRecordRepositoryProvider } from './userTimeRecordRepositoryProvider.js'

/** 認証済みの利用者に、その人の記録操作を提供します。 */
export class TimeRecordOperationsFactory {
  /**
   * 利用者ごとの作業記録操作を提供するファクトリーを生成します。
   * @param repositoryProvider 認証した利用者に対応する作業記録保存先の提供元。
   * @param idProvider 作業開始時に新しい記録の識別子を発行する関数。
   * @param timeProvider 開始・終了の操作時点を確定する時計。
   */
  constructor(
    /** 認証された利用者に対応する作業記録保存先の提供元。 */
    private readonly repositoryProvider: UserTimeRecordRepositoryProvider,
    /** 作成する各操作で使う記録 ID の発行元。 */
    private readonly idProvider: TimeRecordIdProvider,
    /** 作成する各操作で使う開始・終了時刻の取得元。 */
    private readonly timeProvider: TimeProvider,
  ) {}

  /**
   * 指定した利用者の保存先に限定した記録操作を返します。
   * @param user 操作対象の保存先を決める利用者。
   * @returns 指定した利用者の作業記録保存先を操作するインスタンス。
   */
  for(user: User): TimeRecordOperations {
    return new TimeRecordOperations(this.repositoryProvider.for(user), this.idProvider, this.timeProvider)
  }
}
