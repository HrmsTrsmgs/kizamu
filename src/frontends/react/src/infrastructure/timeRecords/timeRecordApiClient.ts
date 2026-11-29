import { AuthenticationRequiredError } from '../../presentation/authentication/authenticationRequiredError'
import type { TimeRecordGateway } from '../../presentation/timeRecords/timeRecordGateway'
import { readTimeRecordListResponse, readTimeRecordResponse } from './timeRecordResponse'

const unauthorizedStatus = 401

export function createTimeRecordApiClient(token: string): TimeRecordGateway {
  const headers = { Authorization: `Bearer ${token}` }
  return {
    async getTimeRecords() {
      const body = await requestJson('/api/time-records', { headers })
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
  const body = await requestJson(path, { method: 'POST', headers })
  return readTimeRecordResponse(body)
}

async function requestJson(path: string, options: RequestInit): Promise<unknown> {
  const response = await fetch(path, options)
  if (response.status === unauthorizedStatus) {
    throw new AuthenticationRequiredError()
  }
  if (!response.ok) {
    throw new Error()
  }
  return response.json()
}
