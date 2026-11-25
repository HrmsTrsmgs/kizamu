import { Temporal } from 'temporal-polyfill'
import { TimeRecord } from 'kizamu-domain-typescript'
import type { TimeRecordPresentation } from '../../presentation/timeRecords/timeRecordPresentation'

type TimeRecordResponse = {
  id: string
  startedAt: string
  endedAt: string | null
}

export function readTimeRecordListResponse(body: unknown): TimeRecordPresentation[] {
  if (!Array.isArray(body) || !body.every(isTimeRecordResponse)) {
    throw new Error()
  }
  return body.map(toTimeRecord)
}

export function readTimeRecordResponse(body: unknown): TimeRecordPresentation {
  if (!isTimeRecordResponse(body)) {
    throw new Error()
  }
  return toTimeRecord(body)
}

function isTimeRecordResponse(value: unknown): value is TimeRecordResponse {
  return typeof value === 'object'
    && value !== null
    && 'id' in value
    && typeof value.id === 'string'
    && 'startedAt' in value
    && typeof value.startedAt === 'string'
    && 'endedAt' in value
    && (typeof value.endedAt === 'string' || value.endedAt === null)
}

function toTimeRecord({ id, startedAt, endedAt }: TimeRecordResponse): TimeRecordPresentation {
  return {
    record: new TimeRecord(
      id,
      Temporal.Instant.from(startedAt),
      endedAt === null ? null : Temporal.Instant.from(endedAt),
    ),
    isoText: { startedAt, endedAt },
  }
}
