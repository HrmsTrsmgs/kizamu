import type { HealthGateway } from './healthGateway'

/**
 * 接続確認の結果を返し、応答が得られなかった場合は失敗として扱います。
 * @param health API の稼働状態を問い合わせるゲートウェイ。
 * @returns 正常であれば true、確認先が失敗を返した場合や確認自体が失敗した場合は false。
 */
export async function checkHealthStatus(health: HealthGateway): Promise<boolean> {
  try {
    return await health.checkHealth()
  } catch {
    return false
  }
}
