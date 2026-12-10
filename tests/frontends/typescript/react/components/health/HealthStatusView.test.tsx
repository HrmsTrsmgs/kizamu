import { render, screen } from '@testing-library/react'
import { beforeEach, describe, it, vi } from 'vitest'
import HealthStatusView from '../../../../../../src/frontends/typescript/react/src/components/health/HealthStatusView'
import { useHealthStatus } from '../../../../../../src/frontends/typescript/react/src/presentation/health/useHealthStatus'

vi.mock('../../../../../../src/frontends/typescript/react/src/presentation/health/useHealthStatus')

describe('HealthStatusView', () => {
  /** 描画時に接続状態フックへ引き渡されるテスト用サービス。 */
  const health = { checkHealth: vi.fn() }

  beforeEach(() => {
    vi.mocked(useHealthStatus).mockClear()
    health.checkHealth.mockClear()
  })

  describe('接続確認の結果を受け取る画面', () => {
    beforeEach(() => {
      arrangeHealthStatus(true)
    })

    it('接続状態フックへ指定された接続先を渡します', () => {
      render(<HealthStatusView health={health} />)

      vi.mocked(useHealthStatus).should.have.been.calledOnceWith(health)
    })
  })

  it.each([
    {
      /** 接続確認の結果。応答を待っている間は null。 */
      isHealthy: null,
      /** この条件で画面に表示される状態名。 */
      status: '確認中'
    },
    {
      /** 接続確認の結果。応答を待っている間は null。 */
      isHealthy: true,
      /** この条件で画面に表示される状態名。 */
      status: '正常'
    },
    { isHealthy: false, status: '失敗' },
  ])('接続状態に応じて通知欄に「サーバー接続: $status」と表示します', ({ isHealthy, status }) => {
    arrangeHealthStatus(isHealthy)

    render(<HealthStatusView health={health} />)

    screen.getByText(`サーバー接続: ${status}`).should.toHaveAttribute('aria-live', 'polite')
  })

  /**
   * テストする接続確認の結果を用意します。
   * @param isHealthy 接続確認の結果。まだ確認中ならnull。
   */
  function arrangeHealthStatus(isHealthy: boolean | null) {
    vi.mocked(useHealthStatus).mockReturnValue(isHealthy)
  }
})
