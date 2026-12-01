import { render, screen } from '@testing-library/react'
import { describe, it, vi } from 'vitest'
import HealthStatusView from '../../../../../src/frontends/react/src/components/health/HealthStatusView'
import { useHealthStatus } from '../../../../../src/frontends/react/src/presentation/health/useHealthStatus'

vi.mock('../../../../../src/frontends/react/src/presentation/health/useHealthStatus')

describe('HealthStatusView', () => {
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
    vi.mocked(useHealthStatus).mockClear().mockReturnValue(isHealthy)
    /** 描画時に接続状態フックへ引き渡されるテスト用サービス。 */
    const health = {
      /** テストで接続確認の応答や失敗を用意する関数。 */
      checkHealth: vi.fn()
    }

    render(<HealthStatusView health={health} />)

    vi.mocked(useHealthStatus).should.have.been.calledOnceWith(health)
    screen.getByText(`サーバー接続: ${status}`).should.toHaveAttribute('aria-live', 'polite')
  })
})
