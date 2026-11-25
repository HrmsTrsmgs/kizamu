import { act, renderHook } from '@testing-library/react'
import { afterEach, beforeEach, describe, it, vi } from 'vitest'
import { useTimeRecordTimes } from '../../../../../src/frontends/react/src/presentation/timeRecords/useTimeRecordTimes'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import { timestamp } from '../../test/timeRecords'

const 開始時刻 = timestamp('2026-08-01T09:00:00Z')
const 終了時刻 = timestamp('2026-08-01T10:30:00Z')
const 記録 = TimeRecord.start('記録', 開始時刻.instant)
const 開始から1時間31分後の1秒前 = '2026-08-01T10:30:59Z'

describe('useTimeRecordTimes', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    vi.setSystemTime(終了時刻.isoText)
  })
  afterEach(() => {
    vi.restoreAllMocks()
    vi.useRealTimers()
  })

  it('終了済みの記録を表示するときは現在時刻を取得しません', () => {
    const clock = vi.spyOn(Temporal.Now, 'instant')

    renderHook(() => useTimeRecordTimes(記録.end(終了時刻.instant)))

    clock.should.have.callCount(0)
  })

  describe('記録中の時刻を表示したとき', () => {
    let tested: ReturnType<typeof 記録中の時刻を表示する>

    beforeEach(() => {
      tested = 記録中の時刻を表示する()
    })

    it('終了済みの記録の作業時間は時計が進んでも変わりません', async () => {
      tested.rerender(記録.end(終了時刻.instant))

      await act(() => vi.advanceTimersByTimeAsync(60_000))

      tested.result.current.durationText.should.equal('1時間30分')
    })

    it('記録が終了したら時刻の更新タイマーを解除します', async () => {
      tested.rerender(記録.end(終了時刻.instant))
      await act(() => vi.advanceTimersByTimeAsync(60_000))

      vi.getTimerCount().should.equal(0)
    })

    it('記録画面から離れると、作業時間の更新タイマーを解除します', () => {
      vi.getTimerCount().should.equal(1)

      tested.unmount()

      vi.getTimerCount().should.equal(0)
    })
  })

  it('開始からの経過時間が次の分に達した時点で、作業時間の表示が1分増えます', async () => {
    vi.setSystemTime(開始から1時間31分後の1秒前)
    const { result: tested } = renderHook(() => useTimeRecordTimes(記録))
    tested.current.durationText.should.equal('1時間30分')

    await act(() => vi.advanceTimersByTimeAsync(1_000))

    tested.current.durationText.should.equal('1時間31分')
  })
})

function 記録中の時刻を表示する() {
  return renderHook(useTimeRecordTimes, { initialProps: 記録 })
}
