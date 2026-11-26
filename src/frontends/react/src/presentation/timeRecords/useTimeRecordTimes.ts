import { useEffect, useReducer } from 'react'
import { Temporal } from 'temporal-polyfill'
import type { TimeRecord } from 'kizamu-domain-typescript'
import { formatTimeRecordTimes } from './formatTimeRecordTimes'

export function useTimeRecordTimes(record: TimeRecord) {
  const { endedAt, isRecording } = record
  const [, updateCurrentTime] = useReducer(count => count + 1, 0)

  useEffect(() => {
    if (!isRecording) return
    const intervalId = setInterval(() => updateCurrentTime(), 1_000)
    return () => clearInterval(intervalId)
  }, [isRecording])

  return formatTimeRecordTimes(record, endedAt ?? Temporal.Now.instant())
}
