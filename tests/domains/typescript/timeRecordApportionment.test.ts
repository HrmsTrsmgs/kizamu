import { Temporal } from 'temporal-polyfill'
import { test } from 'vitest'
import { Project, TimeRecord, TimeRecordApportionment } from 'kizamu-domain-typescript'

/** 同じ日の正時を使って、記録が重なる区間を指定します。 */
function arrange時刻(時: number): Temporal.Instant {
  return Temporal.Instant.from(`2026-08-01T${String(時).padStart(2, '0')}:00:00Z`)
}

test('異なるプロジェクトの記録が部分的に重なると重複区間を均等に按分します', () => {
  /** 設計より先に始まり、10時から11時まで設計と重なる記録です。 */
  const 開発の記録 = new TimeRecord('開発の記録', arrange時刻(9), arrange時刻(11), new Project('開発'))
  /** 開発が終わった後も1時間続く記録です。 */
  const 設計の記録 = new TimeRecord('設計の記録', arrange時刻(10), arrange時刻(12), new Project('設計'))

  /** 各記録と重複区間の取り分を含む作業時間を照合します。 */
  const tested = TimeRecordApportionment.calculate([開発の記録, 設計の記録])

  tested.map(it => it.record).should.have.deep.members([開発の記録, 設計の記録])
  tested.map(it => it.duration.total('minutes')).should.deep.equal([90, 90])
})
