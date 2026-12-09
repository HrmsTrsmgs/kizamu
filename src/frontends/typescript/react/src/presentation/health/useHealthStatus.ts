import { useEffect, useState } from 'react'
import { checkHealthStatus } from './checkHealthStatus'
import type { HealthGateway } from './healthGateway'

/**
 * 接続先の初回確認と、接続先が変わったときの再確認を行います。破棄した確認の結果は反映しません。
 * @param health API の稼働状態を問い合わせるゲートウェイ。
 * @returns 初回の確認結果が届くまでは null、以降は最後の確認結果を返します。再確認中も直前の値を維持し、確認に失敗したときは false を返します。
 */
export function useHealthStatus(health: HealthGateway) {
  /** 通知欄に反映する確認結果と、その更新関数。 */
  const [isHealthy, setIsHealthy] = useState<boolean | null>(null)

  useEffect(() => {
    /** この確認が有効な間だけ応答を反映し、破棄後の上書きを防ぎます。 */
    let active = true

    /**
     * 接続確認を実行し、現在も有効な確認ならその結果で表示状態の更新を要求します。
     * @returns 接続確認と、確認が有効な場合の状態更新要求までが完了する Promise。画面への表示反映完了は待ちません。
     */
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
