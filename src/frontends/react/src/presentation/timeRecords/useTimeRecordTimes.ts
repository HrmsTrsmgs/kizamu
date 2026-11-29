import { useEffect, useState } from 'react'
import { Temporal } from 'temporal-polyfill'
import type { TimeRecord } from 'kizamu-domain-typescript'
import { formatTimeRecordTimes } from './formatTimeRecordTimes'

export function useTimeRecordTimes(record: TimeRecord) {
  const { endedAt, isRecording } = record
  const [currentTime, setCurrentTime] = useState(() => endedAt ?? Temporal.Now.instant())

  useEffect(() => {
    if (!isRecording) return
    const intervalId = setInterval(() => setCurrentTime(Temporal.Now.instant()), 1_000)
    return () => clearInterval(intervalId)
  }, [isRecording])

  return formatTimeRecordTimes(record, endedAt ?? currentTime)
}
