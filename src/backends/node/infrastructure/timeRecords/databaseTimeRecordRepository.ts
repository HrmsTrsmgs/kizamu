import type { TimeRecord } from 'kizamu-domain-typescript'
import type { TimeRecordRepository } from '../../application/timeRecords/timeRecordRepository.js'

/** 将来のDB保存先の呼び出し契約です。現在は構築時を含め、各操作が未実装エラーを送出します。 */
export class DatabaseTimeRecordRepository implements TimeRecordRepository {
  /**
   * DB保存先を指定するための契約です。現在は接続を開始せず、未実装エラーを送出します。
   * @param _connectionString 記録の保存先データベースへの接続文字列。
   * @throws {Error} 現在は未実装のため、常に送出します。
   */
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  constructor(_connectionString: string) {
    throw new Error('Not implemented')
  }

  /**
   * 作業記録を追加するための契約です。現在は未実装エラーを送出します。
   * @param _record 保存を要求された時間記録。
   * @throws {Error} 現在は未実装のため、保存せずに送出します。
   */
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  add(_record: TimeRecord): void {
    throw new Error('Not implemented')
  }

  /**
   * 識別子で選んだ作業記録に変換を適用する契約です。現在は未実装エラーを送出します。
   * @param _id 更新を要求された記録の識別子。
   * @param _update 保存済みの記録から更新後の記録を作る関数。
   * @returns 契約上は更新後の記録。現在は未実装のため値を返しません。
   * @throws {Error} 現在は未実装のため、更新せずに送出します。
   */
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  update(_id: string, _update: (/** 更新処理に渡す保存済みの時間記録。 */ record: TimeRecord) => TimeRecord): TimeRecord {
    throw new Error('Not implemented')
  }

  /**
   * 保存済みの記録を取得する契約です。現在は未実装エラーを送出します。
   * @returns 契約上は保存済みの記録一覧。現在は未実装のため値を返しません。
   * @throws {Error} 現在は未実装のため、一覧を取得せずに送出します。
   */
  all(): readonly TimeRecord[] {
    throw new Error('Not implemented')
  }
}
