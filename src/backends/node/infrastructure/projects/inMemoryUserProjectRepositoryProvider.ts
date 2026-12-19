import type { Project, User } from 'kizamu-domain-typescript'
import type { ProjectRepository } from '../../application/projects/projectRepository.js'
import type { UserProjectRepositoryProvider } from '../../application/projects/userProjectRepositoryProvider.js'
import { getOrCreateUserRepository } from '../getOrCreateUserRepository.js'

/** プロバイダーの存続中、同じ利用者識別子に同じプロジェクト保存先を割り当てます。 */
export class InMemoryUserProjectRepositoryProvider implements UserProjectRepositoryProvider {
  /** このプロバイダーの存続中に各利用者に割り当てられた保存先。 */
  private readonly repositories = new Map<string, ProjectRepository>()

  /**
   * 本人用の保存先を返します。初回の取得では空の一覧から開始します。
   * @param user 保存先を選ぶための利用者。
   * @returns この利用者に割り当てられたメモリ上のプロジェクト保存先。
   */
  for(user: User): ProjectRepository {
    return getOrCreateUserRepository(this.repositories, user.id, createProjectRepository)
  }
}

/**
 * 一人分のプロジェクトを登録順に保持する独立した保存先を生成します。
 * @returns 他の保存先とは独立し、初期状態では空のプロジェクト一覧を保持する保存先。
 */
function createProjectRepository(): ProjectRepository {
  /** この保存先が登録順で保持するプロジェクト。 */
  const projects: Project[] = []
  return {
    /**
     * この保存先のプロジェクト一覧の末尾に一件を登録します。
     * @param project この保存先の一覧に追加するプロジェクト。
     */
    add:
      (project) => { projects.push(project) },
    /**
     * 同じ識別子のプロジェクトを登録位置で置き換えます。
     * @param project 保存済みプロジェクトの置き換え後の値。
     * @returns 置き換えた場合は true。
     */
    replace: (project) => {
      /** 置き換え対象のプロジェクトの保存位置。 */
      const index = projects.findIndex(saved => saved.id === project.id)
      if (index < 0) return false
      projects[index] = project
      return true
    },
    /**
     * 呼び出し時点のプロジェクト一覧を取得します。
     * @returns 取得時点のプロジェクトを登録順に並べた一覧。後から追加したプロジェクトは反映されません。
     */
    all: () => [...projects],
  }
}
