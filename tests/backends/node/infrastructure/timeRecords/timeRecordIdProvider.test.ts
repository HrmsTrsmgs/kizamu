import { test } from 'vitest'
import { timeRecordIdProvider as tested } from '../../../../../src/backends/node/infrastructure/timeRecords/timeRecordIdProvider.js'
import { uuidV4Pattern } from '../../test/uuidPatterns.js'

test('新しい記録の識別子にはバージョン4のUUIDを生成します', () => {
  tested().should.match(uuidV4Pattern)
})

test('記録の識別子を二度発行すると異なる識別子が得られます', () => {
  /** 同じ発行処理をもう一度呼んだときの識別子と比較する値。 */
  const 最初のID = tested()

  tested().should.not.equal(最初のID)
})
