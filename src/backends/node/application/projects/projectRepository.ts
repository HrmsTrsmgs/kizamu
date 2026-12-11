import type { Project } from 'kizamu-domain-typescript'

/** 一人の利用者のプロジェクトを登録・列挙する保存先。 */
export interface ProjectRepository {
  /**
   * この利用者の一覧にプロジェクトを加えます。
   * @param project 保存先に追加するプロジェクト。
   */
  add(project: Project): Promise<void>
  /** 保存されているプロジェクトを一覧で取得します。 */
  all(): Promise<readonly Project[]>
}
