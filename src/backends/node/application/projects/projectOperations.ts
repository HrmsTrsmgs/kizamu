import { randomUUID } from 'node:crypto'
import { Project } from 'kizamu-domain-typescript'
import type { ProjectRepository } from './projectRepository.js'

/** 一人の利用者のプロジェクト登録と一覧取得を扱います。 */
export class ProjectOperations {
  /** 操作対象となる利用者の保存先を受け取ります。 */
  constructor(/** 登録先と一覧の取得先を同じ利用者にそろえる保存先。 */ private readonly repository: ProjectRepository) {}

  /**
   * 指定した名前のプロジェクトを追加し、保存先へ渡したプロジェクトを返します。
   * @param name 登録または入力するプロジェクト名。
   */
  async register(name: string): Promise<Project> {
    /** 登録時に新しい識別子を発行し、保存先と呼び出し元で共有するプロジェクト。 */
    const project = new Project(name, randomUUID())
    await this.repository.add(project)
    return project
  }

  /** この利用者の保存先から現在の一覧を取得します。 */
  getProjects(): Promise<readonly Project[]> {
    return this.repository.all()
  }
}
