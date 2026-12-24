import { vi } from 'vitest'
import type { TimeRecord } from 'kizamu-domain-typescript'
import { createTimeRecordGatewayStub } from './createTimeRecordGatewayStub'

/**
 * 指定された開始・終了応答を既定値とし、各要求の観測と応答の指定ができる独立した記録サービスの代役を用意します。
 * @param startResponse 開始要求への応答として返す時間記録。
 * @param endResponse 終了要求への応答として返す時間記録。
 * @returns 一覧、開始、終了、削除、復元の要求履歴と個別の応答を制御できる記録通信の代役。
 */
export function createTimeRecordGatewayMock(
  startResponse: TimeRecord,
  endResponse: TimeRecord,
) {
  /** 指定された開始・終了応答を返す記録サービス。 */
  const stub = createTimeRecordGatewayStub({
    /**
     * 開始の既定応答として指定された記録を返します。
     * @returns 開始要求の確定応答を返すPromise。
     */
    startTimeRecord: async () => startResponse,
    /**
     * 終了の既定応答として指定された記録を返します。
     * @returns 終了要求の確定応答を返すPromise。
     */
    endTimeRecord: async () => endResponse,
  })

  return {
    /** 一覧取得の呼び出しを記録し、用意した一覧を返す。 */
    getTimeRecords: vi.fn(stub.getTimeRecords),
    /** 開始要求を記録し、用意した記録開始の応答を返す。 */
    startTimeRecord: vi.fn(stub.startTimeRecord),
    /** 終了要求を記録し、用意した記録終了の応答を返す。 */
    endTimeRecord: vi.fn(stub.endTimeRecord),
    /** 削除要求を記録し、成功の応答を返す。 */
    deleteTimeRecord: vi.fn(stub.deleteTimeRecord),
    /** 復元要求を記録し、成功の応答を返す。 */
    restoreTimeRecord: vi.fn(stub.restoreTimeRecord),
  }
}
