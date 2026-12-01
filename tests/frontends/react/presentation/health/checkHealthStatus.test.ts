// @vitest-environment node
import { describe, it, vi } from 'vitest'
import { checkHealthStatus as tested } from '../../../../../src/frontends/react/src/presentation/health/checkHealthStatus'

describe('checkHealthStatus', () => {
  it.each([true, false])('サーバーの接続確認が完了すると、その結果（%s）を返します', /** @param isHealthy ゲートウェイが返す接続確認の結果。 */ async isHealthy => {
    /** 指定した正常または異常の確認結果を返すテスト用サービス。 */
    const health = {
      /** テストで接続確認の応答や失敗を用意する関数。 */
      checkHealth: vi.fn().mockResolvedValue(isHealthy)
    }

    ;(await tested(health)).should.equal(isHealthy)
  })

  it('接続確認で通信エラーが起きると失敗を表すfalseを返します', async () => {
    /** 通信できず Promise が拒否される状況を再現する接続先。 */
    const health = {
      /** テストで接続確認の応答や失敗を用意する関数。 */
      checkHealth: vi.fn().mockRejectedValue(new Error('offline'))
    }

    ;(await tested(health)).should.equal(false)
  })
})
