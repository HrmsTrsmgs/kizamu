import type { Temporal } from 'temporal-polyfill'
import type { TimeRecord } from 'kizamu-domain-typescript'

const dateTimeFormatter = new Intl.DateTimeFormat('ja-JP', {
  timeZone: 'Asia/Tokyo',
  year: 'numeric',
  month: '2-digit',
  day: '2-digit',
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
})

export function formatTimeRecordTimes(record: TimeRecord, asOf: Temporal.Instant) {
  const { startedAt, endedAt } = record
  const duration = record.durationAt(asOf)

  return {
    startedAtText: dateTimeFormatter.format(startedAt.epochMilliseconds),
    endedAtText: endedAt ? dateTimeFormatter.format(endedAt.epochMilliseconds) : null,
    durationText: `${duration.hours}時間${duration.minutes}分`,
  }
}
