import { DataSource, type EntitySchema } from 'typeorm'

/** 操作で初めて接続を初期化する、better-sqlite3のSQLiteデータベースです。 */
export class LazySqliteDataSource {
  private readonly database: DataSource
  private initialization: Promise<DataSource> | undefined

  /**
   * 接続は作らず、取得されたときに初期化します。
   * @param connectionString SQLiteデータベースの保存先。
   * @param entities データベースに同期するエンティティ。
   */
  constructor(connectionString: string, entities: EntitySchema[]) {
    this.database = new DataSource({
      type: 'better-sqlite3',
      database: connectionString,
      entities,
      synchronize: true,
    })
  }

  /** 初期化済みの接続を返します。初めての呼び出しで初期化し、拒否は呼び出し元へ返します。 */
  get(): Promise<DataSource> {
    this.initialization ??= this.database.initialize()
    return this.initialization
  }

  /** 初期化済みの接続を閉じます。未初期化の場合は何もしません。 */
  async [Symbol.asyncDispose](): Promise<void> {
    if (this.database.isInitialized) await this.database.destroy()
  }
}
