import type { Project, User } from 'kizamu-domain-typescript'
import type { ProjectRepository } from '../../application/projects/projectRepository.js'
import type { UserProjectRepositoryProvider } from '../../application/projects/userProjectRepositoryProvider.js'

/** プロバイダーの存続中、同じ利用者識別子に同じプロジェクト保存先を割り当てます。 */
export class InMemoryUserProjectRepositoryProvider implements UserProjectRepositoryProvider {
  /** 利用者インスタンスを作り直しても同じ一覧を参照できるよう、識別子で保存先を引きます。 */
  private readonly repositories = new Map<string, ProjectRepository>()

  /**
   * 本人用の保存先を返します。初回の取得では空の一覧から開始します。
   * @param user 保存先を選ぶための利用者。
   */
  for(user: User): ProjectRepository {
    /** 以前割り当てた保存先。見つからないときにだけ、この利用者の一覧を用意します。 */
    let repository = this.repositories.get(user.id)
    if (!repository) {
      /** 一人の利用者が登録した順に蓄えるプロジェクト。取得時には配列のコピーを返します。 */
      const projects: Project[] = []
      repository = {
        add:
          /** @param project 保存先に追加するプロジェクト。 */
          (project) => { projects.push(project) },
        all: () => [...projects],
      }
      this.repositories.set(user.id, repository)
    }
    return repository
  }
}
