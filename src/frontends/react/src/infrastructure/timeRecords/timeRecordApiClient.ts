import { requestAuthenticatedJson } from '../authentication/authenticatedJsonApiClient'
import type { TimeRecordGateway } from '../../presentation/timeRecords/timeRecordGateway'
import { readTimeRecordListResponse, readTimeRecordResponse } from './timeRecordResponse'

export function createTimeRecordApiClient(token: string): TimeRecordGateway {
  const headers = { Authorization: `Bearer ${token}` }
  return {
    async getTimeRecords() {
      const body = await requestAuthenticatedJson('/api/time-records', { headers })
      return readTimeRecordListResponse(body)
    },
    startTimeRecord() {
      return postTimeRecord('/api/time-records/start', headers)
    },
    async endTimeRecord(target) {
      const record = await postTimeRecord(`/api/time-records/${target.id}/end`, headers)
      if (record.id !== target.id || record.isRecording) {
        throw new Error()
      }
      return record
    },
  }
}

async function postTimeRecord(path: string, headers: Record<string, string>) {
  const body = await requestAuthenticatedJson(path, { method: 'POST', headers })
  return readTimeRecordResponse(body)
}
