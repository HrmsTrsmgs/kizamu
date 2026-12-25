/** 作業記録の所属先。名前だけで作成した段階では識別子を持ちません。 */
export class Project {
  /**
   * 登録前のプロジェクトを作成するか、保存済みのプロジェクトを復元します。
   * @param name タブや登録一覧に表示する名前。
   * @param id 保存済みのプロジェクトを特定する識別子。登録前は省略します。
   */
  constructor(readonly name: string, readonly id?: string) {}

  /**
   * 指定したプロジェクトと同じプロジェクトかどうかを、保存済みの識別子で判定します。
   * 識別子のないプロジェクト同士は、同じインスタンスの場合だけ同じとみなします。
   * @param other 比較するプロジェクト。読み込み直して別のインスタンスになったものも指定できます。
   * @returns 同じプロジェクトの場合は true。
   */
  isSameAs(other: Project): boolean {
    if (this.id === undefined) {
      return this === other
    }
    return this.id === other.id
  }
}
