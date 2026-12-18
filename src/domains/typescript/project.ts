/** 作業記録の所属先。名前だけで作成した段階では識別子を持ちません。 */
export class Project {
  /**
   * 登録前のプロジェクトを作成するか、保存済みのプロジェクトを復元します。
   * @param name タブや登録一覧に表示する名前。
   * @param id 保存済みのプロジェクトを特定する識別子。登録前は省略します。
   */
  constructor(readonly name: string, readonly id?: string) {}

  /** このプロジェクトがアーカイブ済みかどうか。 */
  #archived = false

  /**
   * このプロジェクトがアーカイブ済みかどうかを確認します。
   * @returns アーカイブ済みなら true。
   */
  get isArchived(): boolean {
    return this.#archived
  }

  /**
   * 保存済みのプロジェクトをアーカイブします。
   * @returns 元の識別子と名前を保持したアーカイブ済みのプロジェクト。
   */
  archive(): Project {
    /** 元の識別子と名前を保持するアーカイブ対象のプロジェクト。 */
    const project = new Project(this.name, this.id)
    project.#archived = true
    return project
  }
}
