import { describe, expect, onTestFinished, test } from 'vitest'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord } from 'kizamu-domain-typescript'
import { TimeRecordNotFoundError } from '../../../../../src/backends/node/application/timeRecords/timeRecordRepository.js'
import { DatabaseTimeRecordRepository } from '../../../../../src/backends/node/infrastructure/timeRecords/databaseTimeRecordRepository.js'
import { timeRecordRepositoryContract } from './timeRecordRepositoryContract.js'

describe('インメモリDBに保存する記録', () => {
  timeRecordRepositoryContract(() => new DatabaseTimeRecordRepository(':memory:'))

  // 更新キュー 1: 先行する更新が失敗しても後続を実行するというupdateのJSDocの保証を直接確かめる例の登録で、
  // 今回は有効にするテストを選ばないため。更新キューの失敗時の扱いを変更する前に解除します。
  /** 更新の失敗が、順番を待っている後続の更新を止めないことを確かめます。 */
  test.skip('先行する更新が失敗しても、完了を待たずに要求した後続の更新は実行され、保存されます', async () => {
    const { tested, 未終了記録, 保存していない記録のID, 終了時刻 } =
      await ArrangeFor先行する更新が失敗しても完了を待たずに要求した後続の更新は実行され保存されます()
    const 終了済みの記録 = new TimeRecord(未終了記録.id, 未終了記録.startedAt, 終了時刻)

    const 更新結果 = await Promise.allSettled([
      tested.update(保存していない記録のID, record => record.end(終了時刻)),
      tested.update(未終了記録.id, record => record.end(終了時刻)),
    ])

    更新結果.should.toStrictEqual([
      { status: 'rejected', reason: expect.any(TimeRecordNotFoundError) },
      { status: 'fulfilled', value: 終了済みの記録 },
    ])
    ;(await tested.all()).should.toStrictEqual([終了済みの記録])
  })

  /**
   * 未終了記録を一件保存した保存先を用意します。保存先はテスト終了時に破棄します。
   * @returns 保存先、保存した未終了記録、どの記録にも使っていないID、終了を要求する時刻。
   */
  async function ArrangeFor先行する更新が失敗しても完了を待たずに要求した後続の更新は実行され保存されます() {
    const tested = new DatabaseTimeRecordRepository(':memory:')
    onTestFinished(() => tested[Symbol.asyncDispose]())
    const 未終了記録 = TimeRecord.start('first-record', Temporal.Instant.from('2026-08-01T09:00:00Z'))
    await tested.add(未終了記録)
    const 保存していない記録のID = 'unsaved'
    const 終了時刻 = Temporal.Instant.from('2026-08-01T10:00:00Z')
    return { tested, 未終了記録, 保存していない記録のID, 終了時刻 }
  }
})
