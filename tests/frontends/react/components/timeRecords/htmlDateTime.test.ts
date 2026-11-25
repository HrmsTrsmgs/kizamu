// @vitest-environment node
import { describe, it } from 'vitest'
import { formatHtmlDateTime } from '../../../../../src/frontends/react/src/components/timeRecords/htmlDateTime'
import { timestamp } from '../../test/timeRecords'

describe('formatHtmlDateTime', () => {
  it.each([
    { isoText: '2026-08-01T23:59:59.9999999Z', expected: '2026-08-01T23:59:59.999Z' },
    { isoText: '2026-08-02T00:00:59.9999999Z', expected: '2026-08-02T00:00:59.999Z' },
  ])('$isoText をHTML形式にすると、秒や日付を繰り上げずに小数秒を3桁で切り捨てます', ({ isoText, expected }) => {
    formatHtmlDateTime(timestamp(isoText).instant).should.equal(expected)
  })
})
