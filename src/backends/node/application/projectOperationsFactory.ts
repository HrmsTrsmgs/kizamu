import type { User } from 'kizamu-domain-typescript'
import { ProjectOperations } from './projectOperations.js'
import type { UserProjectRepositoryProvider } from './userProjectRepositoryProvider.js'

/** 指定された利用者の保存先に結び付けたプロジェクト操作を提供します。 */
export class ProjectOperationsFactory {
  /** 利用者から保存先を引くための提供元を受け取ります。 */
  constructor(/** 呼び出しごとに対象利用者の保存先を選ぶための提供元。 */ private readonly repositoryProvider: UserProjectRepositoryProvider) {}

  /**
   * 指定された利用者のプロジェクトだけを登録・取得できる操作を返します。
   * @param user 操作対象の保存先を決める利用者。
   */
  for(user: User): ProjectOperations {
    return new ProjectOperations(this.repositoryProvider.for(user))
  }
}