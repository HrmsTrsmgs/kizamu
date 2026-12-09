import { act, renderHook } from '@testing-library/react'
import { afterEach, beforeEach, describe, it, vi } from 'vitest'
import { useTimeRecordTimes } from '../../../../../../src/frontends/typescript/react/src/presentation/timeRecords/useTimeRecordTimes'
import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'

/** 記録中と終了済みの表示で共用する開始時刻。 */
const 開始時刻 = Temporal.Instant.from('2026-08-01T09:00:00Z')
/** 開始から90分の終了時刻。各テストの時計もこの時点にそろえます。 */
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')
/** 記録中の表示を準備し、同じ記録から終了後の表示も作るための記録。 */
const 記録 = TimeRecord.start('記録', 開始時刻)
/** 1秒のタイマー更新をまたいで、分単位の表示が切り替わる基準時刻。 */
const 開始から1時間31分後 = 終了時刻.add({
  /** テストで基準時刻をずらす分数。 */
  minutes: 1
})

describe('useTimeRecordTimes', () => {
  /** 終了済みの記録を表示するときの対象。 */
  let 終了済みの記録: TimeRecord

  beforeEach(() => {
    vi.useFakeTimers()
    vi.setSystemTime(new Date(終了時刻.epochMilliseconds))
    終了済みの記録 = 記録.end(終了時刻)
  })
  afterEach(() => {
    vi.restoreAllMocks()
    vi.useRealTimers()
  })

  it('終了済みの記録を表示するときは現在時刻を取得しません', () => {
    /** 指定した終了済み記録の表示で現在時刻が取得されたかを観測します。 */
    const clock = arrangeTimesWithObservedClock(終了済みの記録)

    clock.should.have.callCount(0)
  })

  describe('記録中の時刻を表示したとき', () => {
    /** 記録中として表示したフック。再描画・取り外しによるタイマーの寿命を確認します。 */
    let tested: ReturnType<typeof arrangeRecordingTimes>

    beforeEach(() => {
      tested = arrangeRecordingTimes()
    })

    it('記録が終了したら時刻の更新タイマーを解除し終了時点の表示を保ちます', async () => {
      tested.rerender(終了済みの記録)
      vi.getTimerCount().should.equal(0)

      await act(() => vi.advanceTimersByTimeAsync(60_000))

      tested.result.current.should.deep.equal({
        /** 日本時間の開始時刻。 */
        startedAtText: '2026/08/01 18:00',
        /** 終了時点で確定した日本時間の時刻。 */
        endedAtText: '2026/08/01 19:30',
        /** 時計を進めても確定した時間を表示します。 */
        durationText: '1時間30分'
      })
    })

    it('記録画面から離れると、作業時間の更新タイマーを解除します', () => {
      vi.getTimerCount().should.equal(1)

      tested.unmount()

      vi.getTimerCount().should.equal(0)
    })
  })

  it('記録中は一秒後の現在時刻を使って整形した時刻と作業時間を更新します', async () => {
    /** 表示する経過時間の分が切り替わる直前のテスト時刻。 */
    const { result: tested } = arrangeRecordingTimesAt(開始から1時間31分後.subtract({ seconds: 1 }))
    tested.current.should.deep.equal({
      /** 日本時間の開始時刻。 */
      startedAtText: '2026/08/01 18:00',
      /** 記録中は終了時刻を表示しません。 */
      endedAtText: null,
      /** 分未満は表示しません。 */
      durationText: '1時間30分'
    })

    await act(() => vi.advanceTimersByTimeAsync(1_000))

    tested.current.should.deep.equal({
      /** 日本時間の開始時刻。 */
      startedAtText: '2026/08/01 18:00',
      /** 記録中は終了時刻を表示しません。 */
      endedAtText: null,
      /** 一秒後に次の分へ進みます。 */
      durationText: '1時間31分'
    })
  })
})

/**
 * 指定した記録を表示し、現在時刻の参照を観測できるようにします。
 * @param record 時刻と経過時間を表示する作業記録。
 * @returns 現在時刻の取得を観測するスパイ。
 */
function arrangeTimesWithObservedClock(record: TimeRecord) {
  /** 現在時刻の取得を観測するテスト用の時計。 */
  const clock = vi.spyOn(Temporal.Now, 'instant')
  renderHook(() => useTimeRecordTimes(record))
  return clock
}

/**
 * 記録中の作業を初期値に、時刻表示を購読したフックを用意します。
 * @returns 進行中の記録の時刻表示を購読するフックの描画結果。
 */
function arrangeRecordingTimes() {
  return renderHook(useTimeRecordTimes, { initialProps: 記録 })
}

/**
 * 指定の現在時刻で、記録中の作業の時刻表示を観測できる状態を用意します。
 * @param instant フックが現在時刻として参照する基準時点。
 * @returns 指定された時計の時点から時刻表示を取得するフックの描画結果。
 */
function arrangeRecordingTimesAt(instant: Temporal.Instant) {
  vi.setSystemTime(instant.epochMilliseconds)
  return arrangeRecordingTimes()
}
