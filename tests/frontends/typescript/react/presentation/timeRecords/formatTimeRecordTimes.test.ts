// @vitest-environment node
import { TimeRecord } from 'kizamu-domain-typescript'
import { describe, it } from 'vitest'
import { formatApportionedPercentage, formatTimeRecordTimes } from '../../../../../../src/frontends/typescript/react/src/presentation/timeRecords/formatTimeRecordTimes'
import { Temporal } from 'temporal-polyfill'

/** 日本時間への換算と経過時間の両方に使うUTCの開始時刻。 */
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
/** 同じ開始時刻から記録中と終了済みの両方の表示を作るための記録。 */
const 記録 = TimeRecord.start('記録', 開始時刻)
/** 開始から90分経過した時点。終了時刻または表示基準として使います。 */
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
/** 時分の表示が2時間15分になる、開始日内のもう一つの基準時刻。 */
const 開始から2時間15分後 = Temporal.Instant.from('2026-08-01T11:15:00Z')

describe('formatTimeRecordTimes', () => {
  it('開始と終了の日時点を日本時間の分単位に整形します', () => {
    /** 終了済みの記録に終了後の基準時刻を渡したときの表示用日時。 */
    const tested = formatTimeRecordTimes(記録.end(終了時刻), 開始から2時間15分後)

    tested.startedAtText.should.equal('2026/08/01 18:00')
    tested.should.have.property('endedAtText', '2026/08/01 19:30')
  })

  it.each([
    {
      /** この記録の終了時刻。記録中は null。 */
      endedAt: 終了時刻,
      /** 表示に期待する時間・分の経過時間。 */
      expected: '1時間30分'
    },
    { endedAt: 開始から2時間15分後, expected: '2時間15分' },
  ])('終了済みの記録には、開始から終了までの $expected を表示します', ({ endedAt, expected }) => {
    formatTimeRecordTimes(記録.end(endedAt), 開始時刻).durationText.should.equal(expected)
  })

  it.each([
    {
      /** 記録中の経過時間を求める基準時刻。 */
      asOf: 終了時刻,
      /** 表示に期待する時間・分の経過時間。 */
      expected: '1時間30分'
    },
    { asOf: 終了時刻.add({
      /** 分の境界を検証するための秒数。 */
      seconds: 59
    }), expected: '1時間30分' },
    { asOf: 終了時刻.add({
      /** テストで基準時刻をずらす分数。 */
      minutes: 1
    }), expected: '1時間31分' },
    { asOf: 開始から2時間15分後, expected: '2時間15分' },
    { asOf: 開始時刻.add({
      /** テストで基準時刻をずらす時間数。 */
      hours: 26,
      /** テストで基準時刻をずらす分数。 */
      minutes: 15
    }), expected: '26時間15分' },
  ])('記録中は開始から表示時点までの $expected を表示します', ({ asOf, expected }) => {
    formatTimeRecordTimes(記録, asOf).durationText.should.equal(expected)
  })

  it('記録中は表示用の終了時刻が未設定です', () => {
    formatTimeRecordTimes(記録, 終了時刻).should.have.property('endedAtText', null)
  })
})

describe('formatApportionedPercentage', () => {
  it.each([
    [1, '100%'],
    [2, '50%'],
    [3, '33%'],
    [6, '17%'],
  ] as const)('並行数が%iの場合は%sと表示します', (concurrentCount, expected) => {
    formatApportionedPercentage(concurrentCount).should.equal(expected)
  })

  // 実質時間 13-5: 並行数8の12.5%を四捨五入して13%と表示する契約です。
  // 実質時間13の残りの割合表示の例を扱うときに解除する。
  it.skip('並行数が8の場合は13%と表示します', () => {
    formatApportionedPercentage(8).should.equal('13%')
  })
})
