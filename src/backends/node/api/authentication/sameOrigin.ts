import { constants as HttpStatus } from 'node:http2'
import type { FastifyReply, FastifyRequest } from 'fastify'

/**
 * Sec-Fetch-Site が same-origin の要求を通します。ヘッダーが欠けている場合や別の値の場合は HTTP 403 を返します。
 * @param request クライアントから受け取った HTTP 要求。
 * @param reply ハンドラーがステータスと応答本文を返すための Fastify の応答。
 * @returns 同一オリジンの確認、または HTTP 403 応答の送信が完了する Promise。
 */
export async function requireSameOrigin(request: FastifyRequest, reply: FastifyReply) {
  if (request.headers['sec-fetch-site'] !== 'same-origin') return reply.code(HttpStatus.HTTP_STATUS_FORBIDDEN).send()
}
