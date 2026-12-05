import { useEffect, useState } from 'react'
import { checkHealthStatus } from './checkHealthStatus'
import type { HealthGateway } from './healthGateway'

/**
 * 初回の接続確認中は null、確認後は成否を返します。接続先が変わると再確認します。
 * @param health API の稼働状態を問い合わせるゲートウェイ。
 */
export function useHealthStatus(health: HealthGateway) {
  /** 通知欄に反映する確認結果と、その更新関数。 */
  const [isHealthy, setIsHealthy] = useState<boolean | null>(null)

  useEffect(() => {
    /** この確認が有効な間だけ応答を反映し、破棄後の上書きを防ぎます。 */
    let active = true

    /** 接続確認を実行し、現在も有効な確認の結果を画面に反映します。 */
    async function refreshHealthStatus() {
      /** この接続先の確認結果。待機中にコンポーネントが破棄される場合があります。 */
      const result = await checkHealthStatus(health)
      if (active) setIsHealthy(result)
    }

    void refreshHealthStatus()
    return () => { active = false }
  }, [health])

  return isHealthy
}
