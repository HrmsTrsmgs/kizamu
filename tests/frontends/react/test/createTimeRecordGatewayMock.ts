import { vi } from 'vitest'
import type { TimeRecord } from 'kizamu-domain-typescript'
import { createTimeRecordGatewayStub } from './createTimeRecordGatewayStub'

/**
 * 指定された応答を返すStubから、呼び出しの検証と応答の差し替えができる独立したモックを作ります。
 * @param startResponse 開始要求への応答として返す時間記録。
 * @param endResponse 終了要求への応答として返す時間記録。
 */
export function createTimeRecordGatewayMock(
  startResponse: TimeRecord,
  endResponse: TimeRecord,
) {
  /** 各操作を個別に観測するモックへ包む前に、開始・終了の既定の応答を設定した代役。 */
  const stub = createTimeRecordGatewayStub({
    startTimeRecord: async () => startResponse,
    endTimeRecord: async () => endResponse,
  })

  return {
    /** 一覧取得の呼び出しを記録し、用意した一覧を返す。 */
    getTimeRecords: vi.fn(stub.getTimeRecords),
    /** 開始要求を記録し、用意した記録開始の応答を返す。 */
    startTimeRecord: vi.fn(stub.startTimeRecord),
    /** 終了要求を記録し、用意した記録終了の応答を返す。 */
    endTimeRecord: vi.fn(stub.endTimeRecord),
  }
}
