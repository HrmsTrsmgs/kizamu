/** 作業時間を記録する利用者。 */
export class User {
  /**
   * 利用者別のプロジェクトと記録を照合するための利用者を作成します。
   * @param id 同じ利用者を複数の操作にまたがって識別する値。
   */
  constructor(readonly id: string) {}
}
