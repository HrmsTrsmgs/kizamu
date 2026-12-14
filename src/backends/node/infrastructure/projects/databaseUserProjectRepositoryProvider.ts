import type { User } from 'kizamu-domain-typescript'
import type { ProjectRepository } from '../../application/projects/projectRepository.js'
import type { UserProjectRepositoryProvider } from '../../application/projects/userProjectRepositoryProvider.js'
import type { DatabaseProjectRepository } from './databaseProjectRepository.js'

/** 一つのSQLiteを使う利用者別のプロジェクトの保存先を提供します。 */
export class DatabaseUserProjectRepositoryProvider implements UserProjectRepositoryProvider {
  /** @param database 利用者のプロジェクトを保持する共有の保存先。 */
  constructor(private readonly database: DatabaseProjectRepository) {}

  /** @param user 操作対象の保存先を決める利用者。 */
  for(user: User): ProjectRepository {
    return {
      add: project => this.database.add(project, user),
      all: () => this.database.all(user),
    }
  }
}
