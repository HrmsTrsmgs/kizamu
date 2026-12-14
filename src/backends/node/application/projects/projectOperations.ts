import { randomUUID } from 'node:crypto'
import { Project } from 'kizamu-domain-typescript'
import type { ProjectRepository } from './projectRepository.js'

/** 一人の利用者のプロジェクト登録と一覧取得を扱います。 */
export class ProjectOperations {
  /**
   * 一人の利用者のプロジェクト登録・取得を行う操作を生成します。
   * @param repository 新規登録と登録済みプロジェクトの取得を扱う、同一利用者の保存先。
   */
  constructor(/** 登録先と一覧の取得先を同じ利用者にそろえる保存先。 */ private readonly repository: ProjectRepository) {}

  /**
   * 指定した名前の新しいプロジェクトを登録します。
   * @param name 登録または入力するプロジェクト名。
   * @returns 新たな識別子を割り当てて保存先へ追加したプロジェクト。
   */
  register(name: string): Project {
    /** 登録時に新しい識別子を発行し、保存先と呼び出し元で共有するプロジェクト。 */
    const project = new Project(name, randomUUID())
    this.repository.add(project)
    return project
  }

  /**
   * この利用者の保存先から現在の一覧を取得します。
   * @returns 保存先に登録されているプロジェクトの一覧。
   */
  getProjects(): readonly Project[] {
    return this.repository.all()
  }

  /**
   * 保存済みプロジェクトの名前を変更します。
   * @param id 名前を変更するプロジェクトの識別子。
   * @param name 変更後の名前。
   * @returns 対象が保存済みで置き換わった場合は true。
   */
  rename(id: string, name: string): boolean {
    return this.repository.replace(new Project(name, id))
  }
}
