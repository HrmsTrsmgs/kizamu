import type { HealthGateway } from '../../presentation/health/healthGateway'
import { useHealthStatus } from '../../presentation/health/useHealthStatus'

/** 接続状態の通知欄が使用する確認先。 */
type HealthStatusViewProps = {
  /** 初回表示時と確認先が変わったときに問い合わせる接続先。 */
  health: HealthGateway
}

/**
 * 接続の確認中・正常・失敗を、支援技術にも更新が伝わる通知欄に表示します。
 * @param props 接続状態の確認を行うサービス。
 * @returns 確認結果に応じた状態名を表示する通知欄。
 */
export default function HealthStatusView({ health }: HealthStatusViewProps) {
  /** 確認中を null で区別した接続結果。 */
  const isHealthy = useHealthStatus(health)

  /** 接続結果に応じて通知欄に表示する日本語の状態名。 */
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
