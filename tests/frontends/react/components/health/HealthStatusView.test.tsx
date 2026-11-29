import { render, screen } from '@testing-library/react'
import { describe, it, vi } from 'vitest'
import HealthStatusView from '../../../../../src/frontends/react/src/components/health/HealthStatusView'
import { useHealthStatus } from '../../../../../src/frontends/react/src/presentation/health/useHealthStatus'

vi.mock('../../../../../src/frontends/react/src/presentation/health/useHealthStatus')

describe('HealthStatusView', () => {
  it.each([
    { isHealthy: null, status: '確認中' },
    { isHealthy: true, status: '正常' },
    { isHealthy: false, status: '失敗' },
  ])('接続状態に応じて通知欄に「サーバー接続: $status」と表示します', ({ isHealthy, status }) => {
    vi.mocked(useHealthStatus).mockClear().mockReturnValue(isHealthy)
    const health = { checkHealth: vi.fn() }

    render(<HealthStatusView health={health} />)

    vi.mocked(useHealthStatus).should.have.been.calledOnceWith(health)
    screen.getByText(`サーバー接続: ${status}`).should.toHaveAttribute('aria-live', 'polite')
  })
})
