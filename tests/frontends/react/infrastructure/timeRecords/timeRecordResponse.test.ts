// @vitest-environment node
import { describe, it } from 'vitest'
import { readTimeRecordListResponse, readTimeRecordResponse } from '../../../../../src/frontends/react/src/infrastructure/timeRecords/timeRecordResponse'
import { timestamp } from '../../test/timeRecords'

const 開始時刻 = '2026-08-01T09:00:00Z'
const 記録中の応答 = { id: '記録', startedAt: 開始時刻, endedAt: null }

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

  it('記録のJSONで終了時刻が文字列を含む配列の場合はエラーになります', () => {
    const read = () => readTimeRecordResponse({ ...記録中の応答, endedAt: [開始時刻] })

    read.should.throw()
  })

  describe('時差と小数秒を含む開始時刻', () => {
    const 開始時刻の別表記 = '2026-08-01T18:00:00.0000000+09:00'
    const tested = readTimeRecordResponse({ ...記録中の応答, startedAt: 開始時刻の別表記 })

    it('開始時刻の元のISO表記を保持します', () => {
      tested.isoText.startedAt.should.equal(開始時刻の別表記)
    })

    it('時差付きの開始時刻をUTC表記と同じ日時点として復元します', () => {
      tested.record.startedAt.epochNanoseconds.should.equal(timestamp(開始時刻).instant.epochNanoseconds)
    })
  })
})

describe('readTimeRecordListResponse', () => {
  it('一覧のJSONに不正な記録が含まれると一覧全体がエラーになります', () => {
    const read = () => readTimeRecordListResponse([記録中の応答, { id: '開始時刻のない記録' }])

    read.should.throw()
  })
})
