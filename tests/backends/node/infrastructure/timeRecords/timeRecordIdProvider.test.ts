import { test } from 'vitest'
import { timeRecordIdProvider as tested } from '../../../../../src/backends/node/infrastructure/timeRecords/timeRecordIdProvider.js'

test('新しい記録の識別子にはバージョン4のUUIDを生成します', () => {
  tested().should.match(/^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i)
})
