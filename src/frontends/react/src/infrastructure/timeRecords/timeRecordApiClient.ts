import { requestAuthenticatedJson } from '../authentication/authenticatedJsonApiClient'
import type { TimeRecordGateway } from '../../presentation/timeRecords/timeRecordGateway'
import { readTimeRecordListResponse, readTimeRecordResponse } from './timeRecordResponse'

export function createTimeRecordApiClient(token: string): TimeRecordGateway {
  return {
    async getTimeRecords() {
      const body = await requestAuthenticatedJson('/api/time-records', token)
      return readTimeRecordListResponse(body)
    },
    startTimeRecord() {
      return postTimeRecord('/api/time-records/start', token)
    },
    async endTimeRecord(target) {
      const record = await postTimeRecord(`/api/time-records/${target.id}/end`, token)
      if (record.id !== target.id || record.isRecording) {
        throw new Error()
      }
      return record
    },
  }
}

async function postTimeRecord(path: string, token: string) {
  const body = await requestAuthenticatedJson(path, token, { method: 'POST' })
  return readTimeRecordResponse(body)
}
