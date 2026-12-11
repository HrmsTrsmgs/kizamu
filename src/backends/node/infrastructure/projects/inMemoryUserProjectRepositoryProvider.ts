import type { Project, User } from 'kizamu-domain-typescript'
import type { ProjectRepository } from '../../application/projects/projectRepository.js'
import type { UserProjectRepositoryProvider } from '../../application/projects/userProjectRepositoryProvider.js'
import { getOrCreateUserRepository } from '../getOrCreateUserRepository.js'

/** プロバイダーの存続中、同じ利用者識別子に同じプロジェクト保存先を割り当てます。 */
export class InMemoryUserProjectRepositoryProvider implements UserProjectRepositoryProvider {
  /** 利用者インスタンスを作り直しても同じ一覧を参照できるよう、識別子で保存先を引きます。 */
  private readonly repositories = new Map<string, ProjectRepository>()

  /**
   * 本人用の保存先を返します。初回の取得では空の一覧から開始します。
   * @param user 保存先を選ぶための利用者。
   */
  for(user: User): ProjectRepository {
    return getOrCreateUserRepository(this.repositories, user.id, createProjectRepository)
  }
}

/** 一人分の登録順のプロジェクト一覧を保持し、取得時には配列のコピーを返す保存先を生成します。 */
function createProjectRepository(): ProjectRepository {
  /** この保存先が登録順で保持するプロジェクト。 */
  const projects: Project[] = []
  return {
    add:
      /** @param project 保存先に追加するプロジェクト。 */
      async (project) => { projects.push(project) },
    all: async () => [...projects],
  }
}
