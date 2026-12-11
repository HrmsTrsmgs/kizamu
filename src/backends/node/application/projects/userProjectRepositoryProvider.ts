import type { User } from 'kizamu-domain-typescript'
import type { ProjectRepository } from './projectRepository.js'

/** プロジェクトの保存先を利用者ごとに取得する窓口。 */
export interface UserProjectRepositoryProvider {
  /**
   * この利用者に対応するプロジェクト保存先を返します。
   * @param user 操作対象の保存先を決める利用者。
   * @returns 指定した利用者のプロジェクトだけを扱う保存先。
   */
  for(user: User): ProjectRepository
}