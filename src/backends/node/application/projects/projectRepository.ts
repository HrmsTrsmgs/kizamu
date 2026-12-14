import type { Project } from 'kizamu-domain-typescript'

/** 一人の利用者のプロジェクトの登録・列挙・置き換えを扱う保存先。 */
export interface ProjectRepository {
  /**
   * この利用者の一覧にプロジェクトを加えます。
   * @param project 保存先に追加するプロジェクト。
   */
  add(project: Project): void
  /**
   * 同じ識別子を持つ保存済みプロジェクトを置き換えます。
   * @param project 既存のプロジェクトと置き換える値。
   * @returns 同じ識別子のプロジェクトが置き換わった場合は true。
   */
  replace(project: Project): boolean
  /**
   * 保存されているプロジェクトを一覧で取得します。
   * @returns 現在保存されているプロジェクトの一覧。
   */
  all(): readonly Project[]
}
