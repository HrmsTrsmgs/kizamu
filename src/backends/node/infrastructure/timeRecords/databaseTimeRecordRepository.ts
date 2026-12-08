import { Temporal } from 'temporal-polyfill'
import { DataSource, EntitySchema } from 'typeorm'
import { TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordNotFoundError, type TimeRecordRepository } from '../../application/timeRecords/timeRecordRepository.js'

interface StoredTimeRecord {
  id: string
  startedAt: string
  endedAt: string | null
}

const storedTimeRecordSchema = new EntitySchema<StoredTimeRecord>({
  name: 'StoredTimeRecord',
  columns: {
    id: { type: 'text', primary: true },
    startedAt: { type: 'text' },
    endedAt: { type: 'text', nullable: true },
  },
})

/** 作業記録をSQLiteへ保存します。 */
export class DatabaseTimeRecordRepository implements TimeRecordRepository {
  private readonly database: DataSource
  private initialization: Promise<DataSource> | undefined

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

  /** 今回保存対象外の情報を捨てず、作業記録を新規保存します。 */
  async add(record: TimeRecord): Promise<void> {
    if (record.project !== undefined) throw new Error('Not implemented')

    const database = await this.initializeDatabase()
    await database.getRepository(storedTimeRecordSchema).insert({
      id: record.id,
      startedAt: record.startedAt.toString(),
      endedAt: record.endedAt?.toString() ?? null,
    })
  }

  /**
   * 識別子で記録を検索し、変更を適用して保存します。
   * @param id 更新を要求された記録の識別子。
   * @param update 対象が存在する場合に適用する更新処理。
   */
  async update(id: string, update: (/** 更新処理に渡す保存済みの時間記録。 */ record: TimeRecord) => TimeRecord): Promise<TimeRecord> {
    const database = await this.initializeDatabase()
    const record = await database.getRepository(storedTimeRecordSchema).findOneBy({ id })
    if (record === null) throw new TimeRecordNotFoundError()

    const updated = update(new TimeRecord(record.id, Temporal.Instant.from(record.startedAt),
      record.endedAt === null ? null : Temporal.Instant.from(record.endedAt)))
    await database.getRepository(storedTimeRecordSchema).update({ id }, {
      startedAt: updated.startedAt.toString(),
      endedAt: updated.endedAt?.toString() ?? null,
    })
    return updated
  }

  /** 保存済みの記録を取得します。 */
  async all(): Promise<readonly TimeRecord[]> {
    const database = await this.initializeDatabase()
    const records = await database.getRepository(storedTimeRecordSchema).find()

    return records.map(record => new TimeRecord(
      record.id,
      Temporal.Instant.from(record.startedAt),
      record.endedAt === null ? null : Temporal.Instant.from(record.endedAt),
    ))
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
