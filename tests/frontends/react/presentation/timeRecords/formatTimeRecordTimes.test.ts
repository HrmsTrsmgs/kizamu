// @vitest-environment node
import { TimeRecord } from 'kizamu-domain-typescript'
import { describe, it } from 'vitest'
import { formatTimeRecordTimes } from '../../../../../src/frontends/react/src/presentation/timeRecords/formatTimeRecordTimes'
import { Temporal } from 'temporal-polyfill'

const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
const 記録 = TimeRecord.start('記録', 開始時刻)
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
const 開始から2時間15分後 = Temporal.Instant.from('2026-08-01T11:15:00Z')

describe('formatTimeRecordTimes', () => {
  it('開始と終了の日時点を日本時間の分単位に整形します', () => {
    const tested = formatTimeRecordTimes(記録.end(終了時刻), 開始から2時間15分後)

    tested.startedAtText.should.equal('2026/08/01 18:00')
    tested.should.have.property('endedAtText', '2026/08/01 19:30')
  })

  it.each([
    { endedAt: 終了時刻, expected: '1時間30分' },
    { endedAt: 開始から2時間15分後, expected: '2時間15分' },
  ])('終了済みの記録には、開始から終了までの $expected を表示します', ({ endedAt, expected }) => {
    formatTimeRecordTimes(記録.end(endedAt), 開始時刻).durationText.should.equal(expected)
  })

  it.each([
    { asOf: 終了時刻, expected: '1時間30分' },
    { asOf: 終了時刻.add({ seconds: 59 }), expected: '1時間30分' },
    { asOf: 終了時刻.add({ minutes: 1 }), expected: '1時間31分' },
    { asOf: 開始から2時間15分後, expected: '2時間15分' },
    { asOf: 開始時刻.add({ hours: 26, minutes: 15 }), expected: '26時間15分' },
  ])('記録中は開始から表示時点までの $expected を表示します', ({ asOf, expected }) => {
    formatTimeRecordTimes(記録, asOf).durationText.should.equal(expected)
  })

  it('記録中は表示用の終了時刻が未設定です', () => {
    formatTimeRecordTimes(記録, 終了時刻).should.have.property('endedAtText', null)
  })
})
