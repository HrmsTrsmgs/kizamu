import { render, screen } from '@testing-library/react'
import { beforeEach, describe, it } from 'vitest'
import TimeRecordTimesView from '../../../../../src/frontends/react/src/components/timeRecords/TimeRecordTimesView'
import { Temporal } from 'temporal-polyfill'
import { TimeRecord } from 'kizamu-domain-typescript'

describe('TimeRecordTimesView', () => {
  const 開始時刻 = '2026-08-01T18:00:00.0000000+09:00'
  const 終了時刻 = '2026-08-01T19:30:00.0000000+09:00'
  const 記録中の記録 = TimeRecord.start('記録', Temporal.Instant.from(開始時刻))
  const 終了済み記録 = 記録中の記録.end(Temporal.Instant.from(終了時刻))

  describe('時差付きの開始・終了時刻がある記録', () => {
    beforeEach(() => {
      render(<TimeRecordTimesView record={終了済み記録} labelled />)
    })

    it.each([
      { label: '開始時刻', originalIsoText: 開始時刻, expectedHtmlDateTime: '2026-08-01T09:00:00.000Z' },
      { label: '終了時刻', originalIsoText: 終了時刻, expectedHtmlDateTime: '2026-08-01T10:30:00.000Z' },
    ])('$label のdatetime属性に元の日時点をHTMLの日時形式で設定します', ({ label, originalIsoText, expectedHtmlDateTime }) => {
      const timeElement = screen.getByLabelText<HTMLTimeElement>(label)
      timeElement.should.toHaveAttribute('datetime', expectedHtmlDateTime)
      Temporal.Instant.from(timeElement.dateTime).epochNanoseconds.should.equal(
        Temporal.Instant.from(originalIsoText).epochNanoseconds,
      )
    })

    it('開始と終了を日本時間の分単位で表示します', () => {
      screen.getByLabelText('開始時刻').should.toHaveTextContent('2026/08/01 18:00')
      screen.getByLabelText('終了時刻').should.toHaveTextContent('2026/08/01 19:30')
    })

    it('開始から終了までの作業時間を表示します', () => {
      screen.getByText('1時間30分').should.toBeInTheDocument()
    })
  })

  it('操作欄以外では開始・終了時刻にアクセシブルな名前を付けません', () => {
    const { container } = render(<TimeRecordTimesView record={終了済み記録} />)

    Array.from(container.querySelectorAll('time'), time => time.getAttribute('aria-label')).should.deep.equal([null, null])
  })

  it('記録中は開始時刻だけを日時要素で表示し、終了時刻の代わりに「記録中」と表示します', () => {
    const { container } = render(<TimeRecordTimesView record={記録中の記録} labelled />)

    screen.getByLabelText('開始時刻').should.toBeInTheDocument()
    Array.from(container.querySelectorAll('time')).should.have.length(1)
    screen.getByText('記録中', { selector: '.recording-label' }).should.toBeInTheDocument()
  })
})
