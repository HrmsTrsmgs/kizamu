import type { HealthResponse } from 'kizamu-api-typescript'
import type { HealthGateway } from '../../presentation/health/healthGateway'

/** 稼働中のAPIが応答に含める状態。 */
const healthyStatus: HealthResponse['status'] = 'ok'

/** ブラウザーから同一オリジンの正常性確認 API を呼ぶ接続先。 */
export const healthApiClient: HealthGateway = {
  /**
   * HTTP 応答が成功し、本文の status が ok のときに正常と判定します。
   * @returns 正常性の確認結果。通信や JSON の読み取りに失敗した場合は Promise が拒否されます。
   */
  async checkHealth() {
    /** ステータスと JSON の両方を調べる正常性確認 API の応答。 */
    const response = await fetch('/api/health')
    if (!response.ok) return false
    return hasHealthyStatus(await response.json())
  },
}

/**
 * 読み取った JSON に正常を示す文字列 status があるか判定します。
 * @param body 応答の形式を検査する前の JSON 値。
 * @returns status 項目があり、正常を示す文字列に一致する場合は true。
 */
function hasHealthyStatus(body: unknown): boolean {
  return typeof body === 'object' && body !== null && 'status' in body && body.status === healthyStatus
}
