import { useEffect, useState } from 'react'
import { Temporal } from 'temporal-polyfill'
import type { TimeRecord } from 'kizamu-domain-typescript'
import { formatTimeRecordTimes } from './formatTimeRecordTimes'

/**
 * 記録の日時と作業時間の表示を返します。進行中だけ毎秒更新し、終了・画面の取り外し後は更新を停止します。
 * @param record 処理の対象となる一件の時間記録。
 * @returns 現在の表示基準時刻に対応する開始・終了日時と作業時間の文字列。記録中の終了日時は null。
 */
export function useTimeRecordTimes(record: TimeRecord) {
  /** 初期の表示基準となる終了時刻と、時刻を更新し続けるかの判定。 */
  const { endedAt, isRecording } = record
  /** 進行中の作業時間の計算に使う時点とその更新関数。 */
  const [currentTime, setCurrentTime] = useState(() => endedAt ?? Temporal.Now.instant())

  useEffect(() => {
    if (!isRecording) return
    /** 記録の終了時や画面から離れたときに解除する、毎秒の更新タイマー。 */
    const intervalId = setInterval(() => setCurrentTime(Temporal.Now.instant()), 1_000)
    return () => clearInterval(intervalId)
  }, [isRecording])

  return formatTimeRecordTimes(record, currentTime)
}
