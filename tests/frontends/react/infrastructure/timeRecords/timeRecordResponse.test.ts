// @vitest-environment node
import { TimeRecord } from 'kizamu-domain-typescript'
import { describe, it } from 'vitest'
import { readTimeRecordListResponse, readTimeRecordResponse } from '../../../../../src/frontends/react/src/infrastructure/timeRecords/timeRecordResponse'
import { Temporal } from 'temporal-polyfill'

const 開始時刻 = '2026-08-01T09:00:00Z'
const 終了時刻 = '2026-08-01T10:30:00Z'
const 記録中の応答 = { id: '記録', startedAt: 開始時刻, endedAt: null }
const 終了済みの応答 = { id: '終了済みの記録', startedAt: 開始時刻, endedAt: 終了時刻 }
const 記録中の記録 = new TimeRecord('記録', Temporal.Instant.from(開始時刻), null)
const 終了済みの記録 = new TimeRecord('終了済みの記録', Temporal.Instant.from(開始時刻), Temporal.Instant.from(終了時刻))

describe('readTimeRecordResponse', () => {
  it.each([
    ['文字列', '記録'],
    ['null', null],
  ])('記録のJSONが%sの場合はエラーになります', (_, body) => {
    const read = () => readTimeRecordResponse(body)

    read.should.throw()
  })

  it.each([
    ['欠落している', {}],
    ['nullである', { id: null }],
    ['数値である', { id: 1 }],
  ])('記録のJSONで識別子が%s場合はエラーになります', (_, 識別子) => {
    const read = () => readTimeRecordResponse({ startedAt: 開始時刻, endedAt: null, ...識別子 })

    read.should.throw()
  })

  it.each([
    ['欠落している', {}],
    ['nullである', { startedAt: null }],
    ['ISO文字列を1件含む配列である', { startedAt: [開始時刻] }],
    ['日時を表さない文字列である', { startedAt: 'invalid' }],
  ])('記録のJSONで開始時刻が%s場合はエラーになります', (_, 開始時刻の項目) => {
    const read = () => readTimeRecordResponse({ id: '記録', endedAt: null, ...開始時刻の項目 })

    read.should.throw()
  })

  it.each([
    ['欠落している', {}],
    ['文字列を含む配列である', { endedAt: [開始時刻] }],
    ['日時を表さない文字列である', { endedAt: 'invalid' }],
  ])('記録のJSONで終了時刻が%s場合はエラーになります', (_, 終了時刻の項目) => {
    const read = () => readTimeRecordResponse({ id: '記録', startedAt: 開始時刻, ...終了時刻の項目 })

    read.should.throw()
  })

  it.each([
    { response: 記録中の応答, expected: 記録中の記録 },
    { response: 終了済みの応答, expected: 終了済みの記録 },
  ])('記録のJSONを識別子と時刻を持つTimeRecordに復元します（$response.endedAt）', ({ response, expected }) => {
    readTimeRecordResponse(response).should.toStrictEqual(expected)
  })

  it('時差と小数秒を含む開始時刻をUTC表記と同じ日時点のTimeRecordに変換します', () => {
    readTimeRecordResponse({
      ...記録中の応答,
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
    const read = () => readTimeRecordListResponse(記録中の応答)

    read.should.throw()
  })

  it.each([
    { name: '開始時刻のない記録', record: { id: '開始時刻のない記録' } },
    { name: '終了時刻のない記録', record: { id: '終了時刻のない記録', startedAt: 開始時刻 } },
  ])('一覧のJSONに$nameが含まれると一覧全体がエラーになります', ({ record }) => {
    const read = () => readTimeRecordListResponse([記録中の応答, record])

    read.should.throw()
  })
})
