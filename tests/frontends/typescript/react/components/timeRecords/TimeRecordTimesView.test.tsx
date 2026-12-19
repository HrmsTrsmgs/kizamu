import { render, screen } from '@testing-library/react'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { beforeEach, describe, it, vi } from 'vitest'
import { should } from '../../../../../should.mjs'
import TimeRecordTimesView from '../../../../../../src/frontends/typescript/react/src/components/timeRecords/TimeRecordTimesView'
import { useTimeRecordTimes } from '../../../../../../src/frontends/typescript/react/src/presentation/timeRecords/useTimeRecordTimes'

vi.mock('../../../../../../src/frontends/typescript/react/src/presentation/timeRecords/useTimeRecordTimes')

describe('TimeRecordTimesView', () => {
  /** UTC への変換を確かめるための日本時間の開始日時。 */
  const 開始時刻 = '2026-08-01T18:00:00+09:00'
  /** 開始と区別して datetime 属性を検証する日本時間の終了日時。 */
  const 終了時刻 = '2026-08-01T19:30:00+09:00'
  /** 終了時刻の代わりに記録中と表示する例。 */
  let 記録中の記録: TimeRecord
  /** 開始・終了両方の時刻要素を表示する例。 */
  let 終了済み記録: TimeRecord

  beforeEach(() => {
    記録中の記録 = TimeRecord.start('記録', Temporal.Instant.from(開始時刻))
    終了済み記録 = 記録中の記録.end(Temporal.Instant.from(終了時刻))
    vi.clearAllMocks()
    vi.mocked(useTimeRecordTimes).mockReturnValue({
      startedAtText: '開始時刻の表示',
      endedAtText: '終了時刻の表示',
      durationText: '作業時間の表示',
    })
  })

  describe('ラベル付きで終了済みの記録を表示したとき', () => {
    beforeEach(() => {
      render(<TimeRecordTimesView record={終了済み記録} labelled />)
    })

    it('開始と終了の日時を対応するdatetime属性に設定します', () => {
      screen.getByLabelText('開始時刻').should.toHaveAttribute('datetime', '2026-08-01T09:00:00.000Z')
      screen.getByLabelText('終了時刻').should.toHaveAttribute('datetime', '2026-08-01T10:30:00.000Z')
    })

    it('時刻を整形するフックへ渡した記録を引き渡します', () => {
      vi.mocked(useTimeRecordTimes).should.have.been.calledOnceWith(終了済み記録)
    })

    it('実質時間がなければ時間の欄の見出しは作業時間のままです', () => {
      screen.getByText('作業時間', { exact: true }).should.toBeInTheDocument()
      should.not.exist(screen.queryByText('実時間', { exact: true }))
    })

    // 実質時間・部品契約 2: Blazorの実質時間がnullなら実質時間の欄を表示しない契約に対応します。
    // Reactの実質時間を渡さない表示の契約を確認する工程で解除する。
    it.skip('実質時間がなければ実質時間の欄を表示しません', () => {
      should.not.exist(screen.queryByText('実質時間', { exact: true }))
    })

    it('整形済み時刻を開始・終了・作業時間に表示します', () => {
      screen.getByLabelText('開始時刻').should.toHaveTextContent('開始時刻の表示')
      screen.getByLabelText('終了時刻').should.toHaveTextContent('終了時刻の表示')
      screen.getByText('作業時間の表示').should.toBeInTheDocument()
    })
  })

  it('操作欄以外では開始・終了時刻にアクセシブルな名前を付けません', () => {
    /** アクセシブル名を省略した一覧表示の時刻要素を調べる描画先。 */
    const { container } = render(<TimeRecordTimesView record={終了済み記録} />)

    Array.from(container.querySelectorAll('time'),
      /** @param time アクセシブルな名前を確認する time 要素。 */
      time => time.getAttribute('aria-label')).should.deep.equal([null, null])
  })

  it('記録中は開始時刻だけを日時要素で表示し終了時刻の代わりに「記録中」と表示します', () => {
    /** 記録中に存在する時刻要素の数を調べる描画先。 */
    const { container } = render(<TimeRecordTimesView record={記録中の記録} labelled />)

    screen.getByLabelText('開始時刻').should.toBeInTheDocument()
    Array.from(container.querySelectorAll('time')).should.have.length(1)
    screen.getByText('記録中', { selector: '.recording-label' }).should.toBeInTheDocument()
  })
})
