import { mkdtempDisposable, stat } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { DatabaseSync } from 'node:sqlite'
import { beforeEach, onTestFinished, test } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord } from 'kizamu-domain-typescript'
import { DatabaseTimeRecordRepository } from '../../../src/backends/node/infrastructure/timeRecords/databaseTimeRecordRepository.js'

/** テストごとに独立したSQLiteファイルの保存先。 */
let 保存先: string

beforeEach(async () => {
  const 一時ディレクトリ = await mkdtempDisposable(join(tmpdir(), 'kizamu-time-records-'))
  onTestFinished(() => 一時ディレクトリ.remove())
  保存先 = join(一時ディレクトリ.path, 'time-records.sqlite')
})

test('SQLiteファイルを開き直すと所属なしの未終了記録を復元できます', async () => {
  const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
  const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')

  {
    await using 書き込み側 = new DatabaseTimeRecordRepository(保存先)
    await 書き込み側.add(TimeRecord.start(記録ID, 開始時刻))
  }

  ;(await stat(保存先)).isFile().should.equal(true)
  await using 読み取り側 = new DatabaseTimeRecordRepository(保存先)
  ;(await 読み取り側.all()).should.toStrictEqual([new TimeRecord(記録ID, 開始時刻, null)])
})

test('旧スキーマのSQLiteファイルにある記録を終了して開き直すと開始時刻と終了時刻を取得できます', async () => {
  const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
  const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00.123456789Z')
  const 終了時刻 = Temporal.Instant.from('2026-08-01T10:00:00.987654321Z')
  Arrange旧スキーマの保存済み記録(保存先, 記録ID, 開始時刻)

  {
    await using 書き込み側 = new DatabaseTimeRecordRepository(保存先)
    await 書き込み側.update(記録ID,
      /** @param record 旧ファイルに保存されていた記録。 */
      record => record.end(終了時刻))
  }

  await using tested = new DatabaseTimeRecordRepository(保存先)
  ;(await tested.all()).should.toStrictEqual([new TimeRecord(記録ID, 開始時刻, 終了時刻)])
})

test('SQLiteが未終了記録の追加を拒否すると呼び出し元に拒否理由が伝わります', async () => {
  const { tested, 未終了記録 } = await ArrangeForSQLiteが未終了記録の追加を拒否すると呼び出し元に拒否理由が伝わります()

  await tested.add(未終了記録).should.rejects.toThrow('記録の追加を拒否しました')
})

/**
 * 保存先を初期化し、記録の追加だけを拒否するトリガーを設定します。
 * @returns 追加を拒否する保存先と未終了記録。
 */
async function ArrangeForSQLiteが未終了記録の追加を拒否すると呼び出し元に拒否理由が伝わります() {
  const tested = new DatabaseTimeRecordRepository(保存先)
  onTestFinished(() => tested[Symbol.asyncDispose]())
  await tested.all()
  using database = new DatabaseSync(保存先)
  database.exec(`
    CREATE TRIGGER reject_record_insert BEFORE INSERT ON "stored_time_record"
    BEGIN
      SELECT RAISE(ABORT, '記録の追加を拒否しました');
    END;
  `)
  return { tested, 未終了記録: TimeRecord.start('first-record', Temporal.Instant.from('2026-08-01T09:00:00Z')) }
}

/**
 * 終了時刻の列がなかった版のSQLiteファイルに記録を一件保存します。
 * @param path SQLiteファイルの保存先。
 * @param id 保存する記録の識別子。
 * @param startedAt 保存する記録の開始時刻。
 */
function Arrange旧スキーマの保存済み記録(path: string, id: string, startedAt: Temporal.Instant) {
  using database = new DatabaseSync(path)
  database.exec('CREATE TABLE "stored_time_record" ("id" text PRIMARY KEY NOT NULL, "startedAt" text NOT NULL)')
  database.prepare('INSERT INTO "stored_time_record" ("id", "startedAt") VALUES (?, ?)')
    .run(id, startedAt.toString())
}
