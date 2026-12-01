import { useEffect, useState } from 'react'
import { checkHealthStatus } from './checkHealthStatus'
import type { HealthGateway } from './healthGateway'

export function useHealthStatus(health: HealthGateway) {
  const [isHealthy, setIsHealthy] = useState<boolean | null>(null)

  useEffect(() => {
    let active = true

    async function refreshHealthStatus() {
      const result = await checkHealthStatus(health)
      if (active) setIsHealthy(result)
    }

    void refreshHealthStatus()
    return () => { active = false }
  }, [health])

  return isHealthy
}
