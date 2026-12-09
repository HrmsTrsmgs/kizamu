import { constants as HttpStatus } from 'node:http2'
import Fastify, { type FastifyInstance } from 'fastify'
import { afterEach, beforeEach, test } from 'vitest'
import { registerHealthEndpoint } from '../../../../../src/backends/node/api/health/healthEndpoint.js'

/** ソケットを開かずに登録済みの経路を呼び出すためのテスト用サーバー。 */
let tested: FastifyInstance

beforeEach(() => {
  tested = Fastify()
  registerHealthEndpoint(tested)
})

afterEach(async () => {
  await tested.close()
})

test('GET /api/health は HTTP OK と status が ok の JSON を返します', async () => {
  /** 状態コード、メディア型、JSON 本文を検証するための GET 応答。 */
  const response = await tested.inject({ method: 'GET', url: '/api/health' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.headers.should.have.property('content-type').that.include('application/json')
  response.json<{
    /** 稼働確認に成功したときの状態値。 */
    status: string
  }>().should.deep.equal({
    /** API が稼働していることを示す応答の状態値。 */
    status: 'ok'
  })
})
