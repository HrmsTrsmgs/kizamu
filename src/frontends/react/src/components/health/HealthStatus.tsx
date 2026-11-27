import type { HealthGateway } from '../../presentation/health/healthGateway'
import { useHealthStatus } from '../../presentation/health/useHealthStatus'

type HealthStatusProps = {
  health: HealthGateway
}

export default function HealthStatus({ health }: HealthStatusProps) {
  const isHealthy = useHealthStatus(health)

  let statusText: string
  switch (isHealthy) {
    case true:
      statusText = '正常'
      break
    case false:
      statusText = '失敗'
      break
    default:
      statusText = '確認中'
  }

  return <p aria-live="polite">サーバー接続: {statusText}</p>
}
