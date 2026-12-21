import { EntitySchema } from 'typeorm'
import { Project, type User } from 'kizamu-domain-typescript'
import { LazySqliteDataSource } from '../sqlite/lazySqliteDataSource.js'

/** SQLiteに保存するプロジェクトの行です。 */
interface StoredProject {
  id: string
  name: string
  userId: string
}

const storedProjectSchema = new EntitySchema<StoredProject>({
  name: 'StoredProject',
  columns: {
    id: { type: 'text', primary: true },
    name: { type: 'text' },
    userId: { type: 'text' },
  },
})

/** プロジェクトをSQLiteへ保存します。 */
export class DatabaseProjectRepository {
  private readonly database: LazySqliteDataSource

  /**
   * SQLiteデータベースを操作時に初期化します。
   * @param connectionString SQLiteデータベースの保存先。
   */
  constructor(connectionString: string) {
    this.database = new LazySqliteDataSource(connectionString, [storedProjectSchema])
  }

  /**
   * 利用者のプロジェクトを新規保存します。
   * @param project 識別子を持つ保存対象のプロジェクト。
   * @param user プロジェクトの所有者。
   * @throws {Error} プロジェクトが識別子を持たない場合。
   */
  async add(project: Project, user: User): Promise<void> {
    if (project.id === undefined) throw new Error('識別子のないプロジェクトは保存できません。')

    const database = await this.database.get()
    await database.getRepository(storedProjectSchema).insert({ id: project.id, name: project.name, userId: user.id })
  }

  /**
   * 利用者のプロジェクトを取得します。順序は保証しません。
   * @param user 一覧の所有者。
   */
  async all(user: User): Promise<readonly Project[]> {
    const database = await this.database.get()
    const projects = await database.getRepository(storedProjectSchema).find({ where: { userId: user.id } })
    return projects.map(({ name, id }) => new Project(name, id))
  }

  /** このインスタンスのSQLite接続を閉じます。 */
  [Symbol.asyncDispose](): Promise<void> {
    return this.database[Symbol.asyncDispose]()
  }
}
