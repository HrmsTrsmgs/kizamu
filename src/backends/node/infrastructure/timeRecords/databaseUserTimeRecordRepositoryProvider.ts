import type { User } from 'kizamu-domain-typescript'
import type { TimeRecordRepository } from '../../application/timeRecords/timeRecordRepository.js'
import type { UserTimeRecordRepositoryProvider } from '../../application/timeRecords/userTimeRecordRepositoryProvider.js'
import type { DatabaseTimeRecordRepository } from './databaseTimeRecordRepository.js'

/** 一つのSQLiteを使う利用者別の作業記録の保存先を提供します。 */
export class DatabaseUserTimeRecordRepositoryProvider implements UserTimeRecordRepositoryProvider {
  private readonly database: DatabaseTimeRecordRepository
  /** @param database 利用者の作業記録を保持する共有の保存先。 */
  constructor(database: DatabaseTimeRecordRepository) {
    this.database = database
  }

  /** @param user 操作対象の保存先を決める利用者。 */
  for(user: User): TimeRecordRepository {
    return {
      add: record => this.database.add(record, user),
      all: () => this.database.all(user),
      update: (id, update) => this.database.update(id, update, user),
    }
  }
}
