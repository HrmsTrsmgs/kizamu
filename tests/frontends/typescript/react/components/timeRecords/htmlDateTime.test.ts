// @vitest-environment node
import { describe, it } from 'vitest'
import { formatHtmlDateTime } from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/htmlDateTime'
import { Temporal } from 'temporal-polyfill'

describe('formatHtmlDateTime', () => {
  it.each([
    {
      /** HTML の日時属性への変換に使う ISO 8601 形式の入力。 */
      isoText: '2026-08-01T23:59:59.9999999Z',
      /** datetime 属性に期待するミリ秒精度の UTC 表記。 */
      expected: '2026-08-01T23:59:59.999Z'
    },
    { isoText: '2026-08-02T00:00:59.9999999Z', expected: '2026-08-02T00:00:59.999Z' },
  ])('$isoText をHTML形式にすると、秒や日付を繰り上げずに小数秒を3桁で切り捨てます', ({ isoText, expected }) => {
    formatHtmlDateTime(Temporal.Instant.from(isoText)).should.equal(expected)
  })
})
