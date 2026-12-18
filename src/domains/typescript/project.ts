/** 作業記録の所属先。名前だけで作成した段階では識別子を持ちません。 */
export class Project {
  /**
   * 登録前のプロジェクトを作成するか、保存済みのプロジェクトを復元します。
   * @param name タブや登録一覧に表示する名前。
   * @param id 保存済みのプロジェクトを特定する識別子。登録前は省略します。
   */
  constructor(readonly name: string, readonly id?: string) {}

  /**
   * このプロジェクトがアーカイブ済みかどうかを確認します。
   * @returns アーカイブ済みなら true。
   * @throws {Error} アーカイブ状態の照会は未実装です。
   */
  get isArchived(): boolean {
    throw new Error('Not implemented')
  }

  /**
   * 保存済みのプロジェクトをアーカイブします。
   * @returns 元の識別子と名前を保持したアーカイブ済みのプロジェクト。
   * @throws {Error} アーカイブは未実装です。
   */
  archive(): Project {
    throw new Error('Not implemented')
  }
}
