import type { FastifyInstance } from 'fastify'

/** 起動確認を行うクライアントが正常応答として識別する JSON 本文。 */
const healthyResponse = {
  /** API が稼働していることを示す応答の状態値。 */
  status: 'ok'
} as const

/**
 * GET /api/health に対して HTTP 200 と状態値 ok を返す経路を登録します。
 * @param app エンドポイントを登録する Fastify インスタンス。
 */
export function registerHealthEndpoint(app: FastifyInstance): void {
  app.get<{
    /** 稼働確認で返す、状態値を含むJSONの型。 */
    Reply: typeof healthyResponse
  }>('/api/health', async () => healthyResponse)
}
