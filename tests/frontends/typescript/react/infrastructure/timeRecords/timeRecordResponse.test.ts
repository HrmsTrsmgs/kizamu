// @vitest-environment node
import { TimeRecord } from 'kizamu-domain-typescript'
import { describe, it } from 'vitest'
import { readTimeRecordListResponse, readTimeRecordResponse } from '../../../../../../src/frontends/typescript/react/src/infrastructure/timeRecords/timeRecordResponse'
import { Temporal } from 'temporal-polyfill'

/** 開始時刻の JSON 表現と復元後の日時点の共通基準。 */
const 開始時刻 = '2026-08-01T09:00:00Z'
/** 終了済み応答と、その復元結果に使用する終了日時。 */
const 終了時刻 = '2026-08-01T10:30:00Z'
/** 終了時刻が null の一件分の正常な JSON。 */
const 記録中の応答 = {
  /** 時間記録の識別子。 */
  id: '記録',
  /** この記録の開始時刻を表す応答項目。 */
  startedAt: 開始時刻,
  /** この記録の終了時刻。記録中は null。 */
  endedAt: null
}
/** 進行中の応答と一緒に一覧の順序を検証する、終了済みの JSON。 */
const 終了済みの応答 = {
  /** 時間記録の識別子。 */
  id: '終了済みの記録',
  /** この記録の開始時刻を表す応答項目。 */
  startedAt: 開始時刻,
  /** この記録の終了時刻。記録中は null。 */
  endedAt: 終了時刻
}
/** 開始時刻だけが確定している場合の復元結果の期待値。 */
const 記録中の記録 = new TimeRecord('記録', Temporal.Instant.from(開始時刻), null)
/** 開始と終了の両日時点を持つ復元結果の期待値。 */
const 終了済みの記録 = new TimeRecord('終了済みの記録', Temporal.Instant.from(開始時刻), Temporal.Instant.from(終了時刻))

describe('readTimeRecordResponse', () => {
  it.each([
    ['文字列', '記録'],
    ['null', null],
  ])('記録のJSONが%sの場合はエラーになります', (
    /** テスト名に表示するケースの説明。 */
    _,
    /** 応答の形式を検査する前の JSON 値。 */
    body
  ) => {
    /** オブジェクト以外の値の読み取りを例外の検証まで遅延させます。 */
    const read = () => readTimeRecordResponse(body)

    read.should.throw()
  })

  it.each([
    ['欠落している', {}],
    ['nullである', {
      /** 識別子の形式を拒否することを確かめるテスト値。 */
      id: null
    }],
    ['数値である', {
      /** 識別子の形式を拒否することを確かめるテスト値。 */
      id: 1
    }],
  ])('記録のJSONで識別子が%s場合はエラーになります', (
    /** テスト名に表示するケースの説明。 */
    _,
    /** 不正な記録識別子として JSON に与える値。 */
    識別子
  ) => {
    /** 不正な識別子を含む応答を読み取る操作。 */
    const read = () => readTimeRecordResponse({
      /** この記録の開始時刻を表す応答項目。 */
      startedAt: 開始時刻,
      /** この記録の終了時刻。記録中は null。 */
      endedAt: null,
      ...識別子
    })

    read.should.throw()
  })

  it.each([
    ['欠落している', {}],
    ['nullである', {
      /** 開始時刻の形式を受理できない場合のテスト値。 */
      startedAt: null
    }],
    ['ISO文字列を1件含む配列である', {
      /** 開始時刻の形式を受理できない場合のテスト値。 */
      startedAt: [開始時刻]
    }],
    ['日時を表さない文字列である', {
      /** 開始時刻の形式を受理できない場合のテスト値。 */
      startedAt: 'invalid'
    }],
  ])('記録のJSONで開始時刻が%s場合はエラーになります', (
    /** テスト名に表示するケースの説明。 */
    _,
    /** 開始時刻の欠落または不正値を表す JSON の項目。 */
    開始時刻の項目
  ) => {
    /** 開始時刻の欠落・不正な型や内容を含む応答の読み取り。 */
    const read = () => readTimeRecordResponse({
      /** 時間記録の識別子。 */
      id: '記録',
      /** この記録の終了時刻。記録中は null。 */
      endedAt: null,
      ...開始時刻の項目
    })

    read.should.throw()
  })

  it.each([
    ['欠落している', {}],
    ['文字列を含む配列である', {
      /** 終了時刻の形式を受理できない場合のテスト値。 */
      endedAt: [開始時刻]
    }],
    ['日時を表さない文字列である', {
      /** 終了時刻の形式を受理できない場合のテスト値。 */
      endedAt: 'invalid'
    }],
  ])('記録のJSONで終了時刻が%s場合はエラーになります', (
    /** テスト名に表示するケースの説明。 */
    _,
    /** 終了時刻の欠落または不正値を表す JSON の項目。 */
    終了時刻の項目
  ) => {
    /** 終了時刻の欠落・不正な型や内容を含む応答の読み取り。 */
    const read = () => readTimeRecordResponse({
      /** 時間記録の識別子。 */
      id: '記録',
      /** この記録の開始時刻を表す応答項目。 */
      startedAt: 開始時刻,
      ...終了時刻の項目
    })

    read.should.throw()
  })

  it.each([
    {
      /** ケースでサービスから返す時間記録の応答。 */
      response: 記録中の応答,
      /** JSON の読み取りによって復元される時間記録。 */
      expected: 記録中の記録
    },
    {
      /** ケースでサービスから返す時間記録の応答。 */
      response: 終了済みの応答,
      /** JSON の読み取りによって復元される時間記録。 */
      expected: 終了済みの記録
    },
  ])('記録のJSONを識別子と時刻を持つTimeRecordに復元します（$response.endedAt）', ({ response, expected }) => {
    readTimeRecordResponse(response).should.toStrictEqual(expected)
  })

  it('時差と小数秒を含む開始時刻をUTC表記と同じ日時点のTimeRecordに変換します', () => {
    readTimeRecordResponse({
      ...記録中の応答,
      /** この記録の開始時刻を表す応答項目。 */
      startedAt: '2026-08-01T18:00:00.0000000+09:00',
    }).should.toStrictEqual(TimeRecord.start('記録', Temporal.Instant.from(開始時刻)))
  })
})

describe('readTimeRecordListResponse', () => {
  it('記録中と終了済みの記録のJSONを応答順でTimeRecordの一覧に復元します', () => {
    readTimeRecordListResponse([記録中の応答, 終了済みの応答])
      .should.toStrictEqual([記録中の記録, 終了済みの記録])
  })

  it('空のJSON配列を空の記録一覧に変換します', () => {
    readTimeRecordListResponse([]).should.toStrictEqual([])
  })

  it('一覧のJSONが配列でなくオブジェクトならエラーになります', () => {
    /** 配列を要求する操作に一件分のオブジェクトを渡す読み取り。 */
    const read = () => readTimeRecordListResponse(記録中の応答)

    read.should.throw()
  })

  it.each([
    {
      /** テスト結果に表示する条件または操作の名前。 */
      name: '開始時刻のない記録',
      /** 必須の時刻項目を欠く記録として応答に含める値。 */
      record: {
        /** 時間記録の識別子。 */
        id: '開始時刻のない記録'
      }
    },
    {
      /** テスト結果に表示する条件または操作の名前。 */
      name: '終了時刻のない記録',
      /** 必須の時刻項目を欠く記録として応答に含める値。 */
      record: {
        /** 時間記録の識別子。 */
        id: '終了時刻のない記録',
        /** この記録の開始時刻を表す応答項目。 */
        startedAt: 開始時刻
      }
    },
  ])('一覧のJSONに$nameが含まれると一覧全体がエラーになります', ({ record }) => {
    /** 一覧に不正な要素が混じった場合の一括読み取り。 */
    const read = () => readTimeRecordListResponse([記録中の応答, record])

    read.should.throw()
  })
})
