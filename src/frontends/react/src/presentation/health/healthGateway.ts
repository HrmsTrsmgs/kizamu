export type HealthGateway = {
  checkHealth: () => Promise<boolean>
}
