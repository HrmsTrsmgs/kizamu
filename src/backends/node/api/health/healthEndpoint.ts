import type { FastifyInstance } from 'fastify'

const healthyResponse = { status: 'ok' } as const

export function registerHealthEndpoint(app: FastifyInstance): void {
  app.get<{ Reply: typeof healthyResponse }>('/api/health', async () => healthyResponse)
}
