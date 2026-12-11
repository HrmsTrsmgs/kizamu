// @vitest-environment node
import { beforeEach, describe, it, vi } from 'vitest'
import type { HealthGateway } from '../../../../../../src/frontends/typescript/react/src/presentation/health/healthGateway'
import { checkHealthStatus as tested } from '../../../../../../src/frontends/typescript/react/src/presentation/health/checkHealthStatus'

describe('checkHealthStatus', () => {
  /** 各ケースで確認結果または失敗を指定する接続先。 */
  const health = { checkHealth: vi.fn<HealthGateway['checkHealth']>() }

  beforeEach(() => {
    health.checkHealth.mockReset()
  })

  it.each([true, false])('サーバーの接続確認が完了すると、その結果（%s）を返します', /** @param isHealthy ゲートウェイが返す接続確認の結果。 */ async isHealthy => {
    arrangeCheckResult(isHealthy)

    ;(await tested(health)).should.equal(isHealthy)
  })

  it('接続確認で通信エラーが起きると失敗を表すfalseを返します', async () => {
    arrangeCommunicationFailure()

    ;(await tested(health)).should.equal(false)
  })

  /**
   * 指定した正常または異常の確認結果を返すようにします。
   * @param isHealthy 正常ならtrue、異常ならfalseとして返す接続確認結果。
   */
  function arrangeCheckResult(isHealthy: boolean) {
    health.checkHealth.mockResolvedValue(isHealthy)
  }

  /** 通信できず接続確認が失敗するようにします。 */
  function arrangeCommunicationFailure() {
    health.checkHealth.mockRejectedValue(new Error('offline'))
  }
})
