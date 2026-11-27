import { vi } from 'vitest'
import type { TimeRecord } from 'kizamu-domain-typescript'
import { createTimeRecordGatewayStub } from './createTimeRecordGatewayStub'

/** 指定された応答を返すStubから、呼び出しの検証と応答の差し替えができる独立したモックを作ります。 */
export function createTimeRecordGatewayMock(
  startResponse: TimeRecord,
  endResponse: TimeRecord,
) {
  const stub = createTimeRecordGatewayStub({
    startTimeRecord: async () => startResponse,
    endTimeRecord: async () => endResponse,
  })

  return {
    getTimeRecords: vi.fn(stub.getTimeRecords),
    startTimeRecord: vi.fn(stub.startTimeRecord),
    endTimeRecord: vi.fn(stub.endTimeRecord),
  }
}
