import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, test } from 'vitest'
import { Project, TimeRecord, TimeRecordApportionment } from 'kizamu-domain-typescript'

describe('TimeRecordApportionment', () => {
  /** 設計より先に始まり、10時から11時まで設計と重なる記録です。 */
  let 開発の記録: TimeRecord
  /** 開発が終わった後も1時間続く記録です。 */
  let 設計の記録: TimeRecord

  beforeEach(() => {
    開発の記録 = arrange記録('開発', arrange時刻(9), arrange時刻(11))
    設計の記録 = arrange記録('設計', arrange時刻(10), arrange時刻(12))
  })

  test('異なるプロジェクトの記録が部分的に重なると重複区間を均等に按分します', () => {
    /** 各記録と重複区間の取り分を含む作業時間を照合します。 */
    const tested = TimeRecordApportionment.calculate([開発の記録, 設計の記録])

    tested.map(it => it.record).should.have.deep.members([開発の記録, 設計の記録])
    tested.map(it => it.duration.total('minutes')).should.deep.equal([90, 90])
  })

  test('部分的に重なる三件の記録をまとめて計算すると各区間を重なった記録で均等に按分します', () => {
    /** 開発と設計の両方に重なる30分間の記録です。 */
    const 確認の記録 = arrange記録('確認', arrange時刻(10, 15), arrange時刻(10, 45))

    /** 元の記録ごとに、各区間の取り分を合計した計上時間を照合します。 */
    const tested = TimeRecordApportionment.calculate([開発の記録, 設計の記録, 確認の記録])

    tested.map(it => [it.record, it.duration.total('minutes')]).should.have.deep.members([
      [開発の記録, 85],
      [設計の記録, 85],
      [確認の記録, 10],
    ])
  })

  test('重なり方が途中で変わる記録の時間帯ごとの並行数を時系列で取得できます', () => {
    const tested = TimeRecordApportionment.calculate([開発の記録, 設計の記録])

    tested.filter(it => it.record === 開発の記録)
      .map(it => it.periods).should.deep.equal([[
        { startedAt: arrange時刻(9), endedAt: arrange時刻(10), concurrentCount: 1 },
        { startedAt: arrange時刻(10), endedAt: arrange時刻(11), concurrentCount: 2 },
      ]])
    tested.filter(it => it.record === 設計の記録)
      .map(it => it.periods).should.deep.equal([[
        { startedAt: arrange時刻(10), endedAt: arrange時刻(11), concurrentCount: 2 },
        { startedAt: arrange時刻(11), endedAt: arrange時刻(12), concurrentCount: 1 },
      ]])
  })

  test('三件の記録が重なる時間帯の並行数は3になります', () => {
    const 確認の記録 = arrange記録('確認', arrange時刻(10, 15), arrange時刻(10, 45))

    const tested = TimeRecordApportionment.calculate([開発の記録, 設計の記録, 確認の記録])

    tested.filter(it => it.record === 確認の記録)
      .map(it => it.periods).should.deep.equal([[
        { startedAt: arrange時刻(10, 15), endedAt: arrange時刻(10, 45), concurrentCount: 3 },
      ]])
  })

  test('単独の記録は記録全体を並行数1の一つの時間帯として取得できます', () => {
    const tested = TimeRecordApportionment.calculate([開発の記録])

    tested.map(it => it.periods).should.deep.equal([[
      { startedAt: arrange時刻(9), endedAt: arrange時刻(11), concurrentCount: 1 },
    ]])
  })

  test('時間の重ならない二件の記録を按分すると空き時間を除いて各記録に自分の時間を計上します', () => {
    const 記録A = arrange記録('A', arrange時刻(9), arrange時刻(10))
    const 記録B = arrange記録('B', arrange時刻(11), arrange時刻(12))

    const tested = TimeRecordApportionment.calculate([記録A, 記録B])

    tested.should.have.lengthOf(2)
    tested.filter(it => it.record === 記録A)
      .map(it => it.duration.total('minutes')).should.deep.equal([60])
    tested.filter(it => it.record === 記録B)
      .map(it => it.duration.total('minutes')).should.deep.equal([60])
  })

  test.skip('均等按分 1: 異なるプロジェクトの二件が完全に重なると各記録に半分ずつ計上します（独立したサイクルで確認するため保留。完全に重なる記録の計算に着手するときに解除）', () => {
    /** 9時から10時までの一件目の記録です。 */
    const 記録A = arrange記録('A', arrange時刻(9), arrange時刻(10))
    /** 一件目と同じ時間帯の別プロジェクトの記録です。 */
    const 記録B = arrange記録('B', arrange時刻(9), arrange時刻(10))

    /** 元の記録と各記録の按分結果を照合します。 */
    const tested = TimeRecordApportionment.calculate([記録A, 記録B])

    tested.should.have.lengthOf(2)
    tested.filter(it => it.record === 記録A).map(it => it.duration.total('minutes')).should.deep.equal([30])
    tested.filter(it => it.record === 記録B).map(it => it.duration.total('minutes')).should.deep.equal([30])
  })

  test.skip('均等按分 2: 二件の一方が他方に含まれると重なる区間だけを均等に按分します（独立したサイクルで確認するため保留。一方が他方に含まれる記録の計算に着手するときに解除）', () => {
    /** 9時から12時までの記録です。 */
    const 外側の記録 = arrange記録('A', arrange時刻(9), arrange時刻(12))
    /** 外側の記録に含まれる10時から11時までの記録です。 */
    const 内側の記録 = arrange記録('B', arrange時刻(10), arrange時刻(11))

    /** 元の記録と各記録の按分結果を照合します。 */
    const tested = TimeRecordApportionment.calculate([外側の記録, 内側の記録])

    tested.should.have.lengthOf(2)
    tested.filter(it => it.record === 外側の記録).map(it => it.duration.total('minutes')).should.deep.equal([150])
    tested.filter(it => it.record === 内側の記録).map(it => it.duration.total('minutes')).should.deep.equal([30])
  })

  test.skip('均等按分 3: 部分的に重なる記録の入力順を入れ替えても各記録の時間帯を取得できます（独立したサイクルで確認するため保留。入力順を入れ替えた記録と結果の対応の確認に着手するときに解除）', () => {
    /** 元の記録と各記録の按分結果を照合します。 */
    const tested = TimeRecordApportionment.calculate([設計の記録, 開発の記録])

    tested.filter(it => it.record === 開発の記録).map(it => it.periods).should.deep.equal([[
      { startedAt: arrange時刻(9), endedAt: arrange時刻(10), concurrentCount: 1 },
      { startedAt: arrange時刻(10), endedAt: arrange時刻(11), concurrentCount: 2 },
    ]])
    tested.filter(it => it.record === 設計の記録).map(it => it.periods).should.deep.equal([[
      { startedAt: arrange時刻(10), endedAt: arrange時刻(11), concurrentCount: 2 },
      { startedAt: arrange時刻(11), endedAt: arrange時刻(12), concurrentCount: 1 },
    ]])
  })
})

/** 指定時刻に行ったプロジェクトの作業記録を用意します。 */
function arrange記録(プロジェクト名: string, 開始: Temporal.Instant, 終了: Temporal.Instant): TimeRecord {
  return new TimeRecord(`${プロジェクト名}の記録`, 開始, 終了, new Project(プロジェクト名))
}

/** 同じ日の時刻を使って、記録が重なる区間を指定します。 */
function arrange時刻(時: number, 分 = 0): Temporal.Instant {
  return Temporal.Instant.from(`2026-08-01T${String(時).padStart(2, '0')}:${String(分).padStart(2, '0')}:00Z`)
}
