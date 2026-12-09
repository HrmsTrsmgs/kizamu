/** 作業記録の所属先。名前だけで作成した段階では識別子を持ちません。 */
export class Project {
  /**
   * 登録前のプロジェクトを作成するか、保存済みのプロジェクトを復元します。
   * @param name タブや登録一覧に表示する名前。
   * @param id 保存済みのプロジェクトを特定する識別子。登録前は省略します。
   */
  constructor(readonly name: string, readonly id?: string) {}
}
