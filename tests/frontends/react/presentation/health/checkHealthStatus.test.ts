// @vitest-environment node
import { describe, it, vi } from 'vitest'
import { checkHealthStatus as tested } from '../../../../../src/frontends/react/src/presentation/health/checkHealthStatus'

describe('checkHealthStatus', () => {
  it.each([true, false])('サーバーの接続確認が完了すると、その結果（%s）を返します', async isHealthy => {
    const health = { checkHealth: vi.fn().mockResolvedValue(isHealthy) }

    ;(await tested(health)).should.equal(isHealthy)
  })

  it('接続確認で通信エラーが起きると失敗を表すfalseを返します', async () => {
    const health = { checkHealth: vi.fn().mockRejectedValue(new Error('offline')) }

    ;(await tested(health)).should.equal(false)
  })
})
