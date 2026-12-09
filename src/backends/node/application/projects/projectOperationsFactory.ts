import type { User } from 'kizamu-domain-typescript'
import { ProjectOperations } from './projectOperations.js'
import type { UserProjectRepositoryProvider } from './userProjectRepositoryProvider.js'

/** 指定された利用者の保存先に結び付けたプロジェクト操作を提供します。 */
export class ProjectOperationsFactory {
  /**
   * 利用者ごとのプロジェクト操作を提供するファクトリーを生成します。
   * @param repositoryProvider 利用者ごとに対応するプロジェクト保存先を取得する提供元。
   */
  constructor(/** 呼び出しごとに対象利用者の保存先を選ぶための提供元。 */ private readonly repositoryProvider: UserProjectRepositoryProvider) {}

  /**
   * 指定された利用者のプロジェクトだけを登録・取得できる操作を返します。
   * @param user 操作対象の保存先を決める利用者。
   * @returns 指定した利用者のプロジェクト保存先を操作するインスタンス。
   */
  for(user: User): ProjectOperations {
    return new ProjectOperations(this.repositoryProvider.for(user))
  }
}