import type { HealthGateway } from './healthGateway'

/**
 * 接続確認の結果を返し、応答が得られなかった場合は失敗として扱います。
 * @param health API の稼働状態を問い合わせるゲートウェイ。
 */
export async function checkHealthStatus(health: HealthGateway): Promise<boolean> {
  try {
    return await health.checkHealth()
  } catch {
    return false
  }
}
