import { vi } from 'vitest'
import type { TimeRecordViewData } from '../../../../src/frontends/react/src/presentation/timeRecords/timeRecordViewData'
import { createTimeRecordGatewayStub } from './createTimeRecordGatewayStub'

/** 指定された応答を返すStubから、呼び出しの検証と応答の差し替えができる独立したモックを作ります。 */
export function createTimeRecordGatewayMock(
  startResponse: TimeRecordViewData,
  endResponse: TimeRecordViewData,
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
