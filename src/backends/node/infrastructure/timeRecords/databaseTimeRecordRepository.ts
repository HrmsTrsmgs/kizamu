import { DataSource, EntitySchema } from 'typeorm'
import type { TimeRecord, User } from 'kizamu-domain-typescript'
import { TimeRecordNotFoundError, type TimeRecordRepository } from '../../application/timeRecords/timeRecordRepository.js'
import { toStoredTimeRecord, toTimeRecord, type StoredTimeRecord } from './storedTimeRecordMapping.js'

interface StoredUserTimeRecord extends StoredTimeRecord {
  userId: string | null
}

const storedTimeRecordSchema = new EntitySchema<StoredUserTimeRecord>({
  name: 'StoredTimeRecord',
  columns: {
    id: { type: 'text', primary: true },
    startedAt: { type: 'text' },
    endedAt: { type: 'text', nullable: true },
    userId: { type: 'text', nullable: true },
  },
})

/** 作業記録をSQLiteへ保存します。 */
export class DatabaseTimeRecordRepository implements TimeRecordRepository {
  private readonly database: DataSource
  private initialization: Promise<DataSource> | undefined
  /** このインスタンスで受け付けた更新の末尾。失敗した更新があっても後続を止めません。 */
  private updateQueue: Promise<void> = Promise.resolve()

  /**
   * SQLiteデータベースを操作時に初期化します。
   * @param connectionString SQLiteデータベースの保存先。
   */
  constructor(connectionString: string) {
    this.database = new DataSource({
      type: 'better-sqlite3',
      database: connectionString,
      entities: [storedTimeRecordSchema],
      synchronize: true,
    })
  }

  /**
   * 今回保存対象外の情報を捨てず、作業記録を新規保存します。
   * @param record 保存する作業記録。
   * @param user 省略時は利用者を指定せずに保存します。
   */
  async add(record: TimeRecord, user?: User): Promise<void> {
    if (record.project !== undefined) throw new Error('Not implemented')

    const database = await this.initializeDatabase()
    await database.getRepository(storedTimeRecordSchema).insert({ ...toStoredTimeRecord(record), userId: user?.id ?? null })
  }

  /**
   * 識別子で記録を検索し、変更を適用して保存します。
   * 同じインスタンスへの更新は呼び出し順に一件ずつ適用し、先行する更新が失敗しても後続を実行します。
   * @param id 更新を要求された記録の識別子。
   * @param update 対象が存在する場合に適用する更新処理。
   * @param user 指定した場合は本人の記録だけを更新対象として検索します。
   */
  async update(
    id: string,
    update: (/** 更新処理に渡す保存済みの時間記録。 */ record: TimeRecord) => TimeRecord,
    user?: User,
  ): Promise<TimeRecord> {
    const pendingUpdate = this.updateQueue.then(() => this.applyUpdate(id, update, user))
    this.updateQueue = pendingUpdate.then(() => undefined, () => undefined)
    return pendingUpdate
  }

  /**
   * 順番が来た一件の更新を、検索、変更の適用、保存の順に実行し、保存の完了後に解決します。
   * @param id 更新を要求された記録の識別子。
   * @param update 対象が存在する場合に適用する更新処理。
   * @param user 指定した場合は本人の記録だけを検索し、undefinedの場合は利用者を問いません。
   * @returns 更新して保存した記録。
   * @throws {TimeRecordNotFoundError} 対象の記録がない場合。
   * @throws update が投げた例外。保存状態は変えません。
   */
  private async applyUpdate(
    id: string,
    update: Parameters<TimeRecordRepository['update']>[1],
    user: User | undefined,
  ): Promise<TimeRecord> {
    const database = await this.initializeDatabase()
    const record = await database.getRepository(storedTimeRecordSchema).findOneBy(
      user === undefined ? { id } : { id, userId: user.id },
    )
    if (record === null) throw new TimeRecordNotFoundError()
    const updated = update(toTimeRecord(record))
    const { startedAt, endedAt } = toStoredTimeRecord(updated)
    await database.getRepository(storedTimeRecordSchema).update({ id }, { startedAt, endedAt })
    return updated
  }

  /**
   * 保存済みの記録を取得します。
   * @param user 指定した場合は本人の記録を取得し、省略した場合は全件を取得します。
   */
  async all(user?: User): Promise<readonly TimeRecord[]> {
    const database = await this.initializeDatabase()
    const records = await database.getRepository(storedTimeRecordSchema).find(
      user === undefined ? undefined : { where: { userId: user.id } },
    )

    return records.map(toTimeRecord)
  }

  /** このインスタンスのSQLite接続を閉じます。 */
  async [Symbol.asyncDispose](): Promise<void> {
    if (this.database.isInitialized) await this.database.destroy()
  }

  /** 保存操作で初めて接続を初期化し、拒否は呼び出し元へ返します。 */
  private initializeDatabase(): Promise<DataSource> {
    this.initialization ??= this.database.initialize()
    return this.initialization
  }
}
