import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { test } from 'vitest'
import { toTimeRecordResponse } from '../../../../../src/backends/node/api/timeRecords/timeRecordResponse.js'

/** UTCへの換算と小数点以下3桁への変換を同時に確認する、オフセット付きの開始時刻。 */
const 開始時刻 = Temporal.Instant.from('2026-08-01T18:00:00.1234+09:00')
/** 終了済みの応答にミリ秒未満の桁が含まれないことを確かめる時刻。 */
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00.5678Z')

test.each([
  {
    /** テスト結果に表示する条件または操作の名前。 */
    name: '記録中',
    /** この記録の終了時刻。記録中は null。 */
    endedAt: null,
    /** JSON に出力される終了時刻。記録中なら null。 */
    endedAtJson: null
  },
  {
    /** テスト結果に表示する条件または操作の名前。 */
    name: '終了済み',
    /** この記録の終了時刻。記録中は null。 */
    endedAt: 終了時刻,
    /** JSON に出力される終了時刻。記録中なら null。 */
    endedAtJson: '2026-08-01T10:30:00.567Z'
  },
])('$nameの作業記録を識別子とミリ秒3桁の時刻を持つ応答に変換します', ({ endedAt, endedAtJson }) => {
  /** ケースごとの終了時刻を持つ記録。未終了の場合はJSONのnullと照合します。 */
  const record = new TimeRecord('record', 開始時刻, endedAt)

  toTimeRecordResponse(record).should.deep.equal({
    /** 時間記録の識別子。 */
    id: 'record',
    /** この記録の開始時刻を表す応答項目。 */
    startedAt: '2026-08-01T09:00:00.123Z',
    /** この記録の終了時刻。記録中は null。 */
    endedAt: endedAtJson,
  })
})
