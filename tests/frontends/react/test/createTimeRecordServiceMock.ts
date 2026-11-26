import { vi } from 'vitest'
import type { TimeRecordPresentation } from '../../../../src/frontends/react/src/presentation/timeRecords/timeRecordPresentation'
import { createTimeRecordServiceStub } from './createTimeRecordServiceStub'

/** 指定された応答を返すStubから、呼び出しの検証と応答の差し替えができる独立したモックを作ります。 */
export function createTimeRecordServiceMock(
  startResponse: TimeRecordPresentation,
  endResponse: TimeRecordPresentation,
) {
  const stub = createTimeRecordServiceStub({
    startTimeRecord: async () => startResponse,
    endTimeRecord: async () => endResponse,
  })

  return {
    getTimeRecords: vi.fn(stub.getTimeRecords),
    startTimeRecord: vi.fn(stub.startTimeRecord),
    endTimeRecord: vi.fn(stub.endTimeRecord),
  }
}
