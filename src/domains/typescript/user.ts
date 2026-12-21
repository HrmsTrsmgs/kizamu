import { Project } from './project.js'

/** 作業時間を記録する利用者。 */
export class User {
  /** 本人が登録したプロジェクト。 */
  private readonly registeredProjects: Project[] = []

  /**
   * 利用者別のプロジェクトと記録を照合するための利用者を作成します。
   * @param id 同じ利用者を複数の操作にまたがって識別する値。
   */
  constructor(readonly id: string) {}

  /**
   * 本人が登録したプロジェクトの一覧を取得します。
   * @returns 本人のプロジェクト。
   */
  get projects(): readonly Project[] { return this.registeredProjects }

  /**
   * 指定された名前のプロジェクトを本人に登録します。
   * @param name 登録するプロジェクトの名前。
   * @returns 識別子を持つ登録済みプロジェクト。
   */
  registerProject(name: string): Project {
    const project = new Project(name, Math.random().toString(36))
    this.registeredProjects.push(project)
    return project
  }
}
