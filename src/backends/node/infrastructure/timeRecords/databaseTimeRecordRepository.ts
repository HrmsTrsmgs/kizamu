import { Temporal } from 'temporal-polyfill'
import { DataSource, EntitySchema } from 'typeorm'
import { TimeRecord } from 'kizamu-domain-typescript'
import type { TimeRecordRepository } from '../../application/timeRecords/timeRecordRepository.js'

interface StoredTimeRecord {
  id: string
  startedAt: string
}

const storedTimeRecordSchema = new EntitySchema<StoredTimeRecord>({
  name: 'StoredTimeRecord',
  columns: {
    id: { type: 'text', primary: true },
    startedAt: { type: 'text' },
  },
})

/** 作業記録をSQLiteへ保存します。 */
export class DatabaseTimeRecordRepository implements TimeRecordRepository {
  private readonly database: DataSource
  private initialization: Promise<DataSource> | undefined

  /**
   * メモリ上のSQLiteデータベースを操作時に初期化します。
   * @param connectionString 今回サポートする ':memory:' の保存先。
   */
  constructor(connectionString: string) {
    if (connectionString !== ':memory:') throw new Error('Not implemented')

    this.database = new DataSource({
      type: 'better-sqlite3',
      database: connectionString,
      entities: [storedTimeRecordSchema],
      synchronize: true,
    })
  }

  /** 今回保存対象外の情報を捨てず、作業記録を新規保存します。 */
  async add(record: TimeRecord): Promise<void> {
    if (record.endedAt !== null || record.project !== undefined) throw new Error('Not implemented')

    const database = await this.initializeDatabase()
    await database.getRepository(storedTimeRecordSchema).insert({
      id: record.id,
      startedAt: record.startedAt.toString(),
    })
  }

  /**
   * 識別子で選んだ作業記録に変換を適用する契約です。現在は未実装エラーを送出します。
   * @param _id 更新を要求された記録の識別子。
   * @param _update 保存済みの記録から更新後の記録を作る関数。
   */
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  update(_id: string, _update: (/** 更新処理に渡す保存済みの時間記録。 */ record: TimeRecord) => TimeRecord): TimeRecord {
    throw new Error('Not implemented')
  }

  /** 保存済みの記録を取得します。 */
  async all(): Promise<readonly TimeRecord[]> {
    const database = await this.initializeDatabase()
    const records = await database.getRepository(storedTimeRecordSchema).find()

    return records.map(record => new TimeRecord(
      record.id,
      Temporal.Instant.from(record.startedAt),
      null,
    ))
  }

  /** 保存操作で初めて接続を初期化し、拒否は呼び出し元へ返します。 */
  private initializeDatabase(): Promise<DataSource> {
    this.initialization ??= this.database.initialize()
    return this.initialization
  }
}
