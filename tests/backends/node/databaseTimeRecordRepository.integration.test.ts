import { test } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord } from 'kizamu-domain-typescript'
import { DatabaseTimeRecordRepository } from '../../../src/backends/node/infrastructure/timeRecords/databaseTimeRecordRepository.js'

// 保存先の接続方法とテスト領域の隔離・破棄を整え、DB実装のRedに着手するときに解除する。
test.skip('未終了の記録を保存すると同じ保存先を使う別のインスタンスから復元できます', async () => {
  /** 書き込み用と復元用のインスタンスへ渡す、共通の保存先。 */
  const 保存先 = 'test-storage'
  /** 別のインスタンスから同じ未終了記録を復元できたか照合する識別子。 */
  const 記録ID = '019cde5b-4c00-7000-8000-000000000001'
  /** 再接続後も保持されることを確認する、未終了記録の開始時刻。 */
  const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
  /** 未終了の記録を保存する最初のインスタンス。 */
  const 書き込み側 = new DatabaseTimeRecordRepository(保存先)
  await 書き込み側.add(new TimeRecord(記録ID, 開始時刻, null))

  /** 同じ保存先で新しく作り、最初のインスタンスの状態に頼らず一覧を読む側。 */
  const 読み取り側 = new DatabaseTimeRecordRepository(保存先)
  ;(await 読み取り側.all()).should.toStrictEqual([new TimeRecord(記録ID, 開始時刻, null)])
})
