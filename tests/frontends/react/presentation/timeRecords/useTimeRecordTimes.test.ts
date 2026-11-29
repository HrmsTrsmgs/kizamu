import { act, renderHook } from '@testing-library/react'
import { afterEach, beforeEach, describe, it, vi } from 'vitest'
import { useTimeRecordTimes } from '../../../../../src/frontends/react/src/presentation/timeRecords/useTimeRecordTimes'
import { formatTimeRecordTimes } from '../../../../../src/frontends/react/src/presentation/timeRecords/formatTimeRecordTimes'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'

const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
const 記録 = TimeRecord.start('記録', 開始時刻)
const 開始から1時間31分後 = 終了時刻.add({ minutes: 1 })

describe('useTimeRecordTimes', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date(終了時刻.epochMilliseconds))
  })
  afterEach(() => {
    vi.restoreAllMocks()
    vi.useRealTimers()
  })

  it('終了済みの記録を表示するときは現在時刻を取得しません', () => {
    const clock = vi.spyOn(Temporal.Now, 'instant')

    renderHook(() => useTimeRecordTimes(記録.end(終了時刻)))

    clock.should.have.callCount(0)
  })

  describe('記録中の時刻を表示したとき', () => {
    let tested: ReturnType<typeof 記録中の時刻を表示する>

    beforeEach(() => {
      tested = 記録中の時刻を表示する()
    })

    it('記録が終了したら時刻の更新タイマーを解除し終了時点の表示を保ちます', async () => {
      const 終了済みの記録 = 記録.end(終了時刻)

      tested.rerender(終了済みの記録)
      vi.getTimerCount().should.equal(0)

      await act(() => vi.advanceTimersByTimeAsync(60_000))

      tested.result.current.should.deep.equal(formatTimeRecordTimes(終了済みの記録, 終了時刻))
    })

    it('記録画面から離れると、作業時間の更新タイマーを解除します', () => {
      vi.getTimerCount().should.equal(1)

      tested.unmount()

      vi.getTimerCount().should.equal(0)
    })
  })

  it('記録中は一秒後の現在時刻を使って整形した時刻と作業時間を更新します', async () => {
    const 更新前 = 開始から1時間31分後.subtract({ seconds: 1 })
    vi.setSystemTime(更新前.epochMilliseconds)
    const { result: tested } = renderHook(() => useTimeRecordTimes(記録))
    tested.current.should.deep.equal(formatTimeRecordTimes(記録, 更新前))

    await act(() => vi.advanceTimersByTimeAsync(1_000))

    tested.current.should.deep.equal(formatTimeRecordTimes(記録, 開始から1時間31分後))
  })
})

function 記録中の時刻を表示する() {
  return renderHook(useTimeRecordTimes, { initialProps: 記録 })
}
