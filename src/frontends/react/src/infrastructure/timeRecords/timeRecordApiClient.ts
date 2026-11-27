import type { TimeRecordGateway } from '../../presentation/timeRecords/timeRecordGateway'
import { readTimeRecordListResponse, readTimeRecordResponse } from './timeRecordResponse'

export const timeRecordApiClient = createTimeRecordApiClient()

export function createTimeRecordApiClient(token?: string): TimeRecordGateway {
  const headers = token === undefined ? undefined : { Authorization: `Bearer ${token}` }
  return {
    async getTimeRecords() {
      const body = await requestJson('/api/time-records', headers ? { headers } : undefined)
      return readTimeRecordListResponse(body)
    },
    startTimeRecord() {
      return postTimeRecord('/api/time-records/start', headers)
    },
    async endTimeRecord(target) {
      const record = await postTimeRecord(`/api/time-records/${target.id}/end`, headers)
      if (record.record.id !== target.id || record.record.isRecording) {
        throw new Error()
      }
      return record
    },
  }
}

async function postTimeRecord(path: string, headers: Record<string, string> | undefined) {
  const body = await requestJson(path, headers ? { method: 'POST', headers } : { method: 'POST' })
  return readTimeRecordResponse(body)
}

async function requestJson(path: string, options?: RequestInit): Promise<unknown> {
  const response = options ? await fetch(path, options) : await fetch(path)
  if (!response.ok) {
    throw new Error()
  }
  return response.json()
}
