import type { Project } from 'kizamu-domain-typescript'

/** 一人の利用者のプロジェクトを登録・列挙する保存先。 */
export interface ProjectRepository {
  /**
   * この利用者の一覧にプロジェクトを加えます。
   * @param project 保存先に追加するプロジェクト。
   */
  add(project: Project): void
  /**
   * 同じ識別子の保存済みプロジェクトを置き換えます。
   * @param project 置き換え後のプロジェクト。
   * @returns 保存済みのプロジェクトを置き換えた場合は true。
   */
  replace(project: Project): boolean
  /**
   * 保存されているプロジェクトを一覧で取得します。
   * @returns 現在保存されているプロジェクトの一覧。
   */
  all(): readonly Project[]
}
