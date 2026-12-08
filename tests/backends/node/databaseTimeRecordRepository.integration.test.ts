import { mkdtempDisposable, stat } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { test } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord } from 'kizamu-domain-typescript'
import { DatabaseTimeRecordRepository } from '../../../src/backends/node/infrastructure/timeRecords/databaseTimeRecordRepository.js'

test('SQLiteファイルを開き直すと所属なしの未終了記録を復元できます', async () => {
  await using 一時ディレクトリ = await ArrangeForSQLiteファイルを開き直すと所属なしの未終了記録を復元できます()
  const 保存先 = join(一時ディレクトリ.path, 'time-records.sqlite')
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

function ArrangeForSQLiteファイルを開き直すと所属なしの未終了記録を復元できます() {
  return mkdtempDisposable(join(tmpdir(), 'kizamu-time-records-'))
}
