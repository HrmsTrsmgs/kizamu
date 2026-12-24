import { TimeRecord } from 'kizamu-domain-typescript'
import { Temporal } from 'temporal-polyfill'
import type { TimeRecordGateway } from '../../../../../src/frontends/typescript/react/src/presentation/timeRecords/timeRecordGateway'

/** 開始要求への既定の応答として返す未終了の記録。 */
const 記録 = TimeRecord.start('record', Temporal.Instant.from('2026-08-01T09:00:00Z'))
/** 既定の終了応答が持つ、開始から90分後の時刻。 */
const 終了時刻 = Temporal.Instant.from('2026-08-01T10:30:00Z')

/**
 * 空の一覧と固定の開始・終了応答を返し、削除・復元に成功する代役を作ります。
 * @param overrides テストの前提に合わせて個別に置き換える操作。
 * @returns 正常な一覧、開始、終了の既定応答を持ち、指定された操作を優先する記録通信。
 */
export function createTimeRecordGatewayStub(
  overrides: Partial<TimeRecordGateway> = {},
): TimeRecordGateway {
  return {
    /**
     * 記録を保存していない場合の正常な空の一覧を返します。
     * @returns 空の一覧で完了するPromise。
     */
    getTimeRecords: async () => [],
    /**
     * 開始要求に対する既定の進行中の作業記録を返します。
     * @returns 既定の進行中の記録で完了するPromise。
     */
    startTimeRecord: async () => 記録,
    /**
     * 既定の記録と終了時刻から確定した終了応答を返します。
     * @returns 既定の終了結果で完了するPromise。
     */
    endTimeRecord: async () => 記録.end(終了時刻),
    /**
     * 削除要求が成功した応答を返します。
     * @returns 値を持たずに完了するPromise。
     */
    deleteTimeRecord: async () => {},
    /**
     * 復元要求が成功した応答を返します。
     * @returns 値を持たずに完了するPromise。
     */
    restoreTimeRecord: async () => {},
    ...overrides,
  }
}
