import { constants as HttpStatus } from 'node:http2'
import type { FastifyReply, FastifyRequest } from 'fastify'

/** 同一オリジン以外からの変更要求を拒否します。 */
export async function requireSameOrigin(request: FastifyRequest, reply: FastifyReply) {
  if (request.headers['sec-fetch-site'] !== 'same-origin') return reply.code(HttpStatus.HTTP_STATUS_FORBIDDEN).send()
}
