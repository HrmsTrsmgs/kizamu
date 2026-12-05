import { constants as HttpStatus } from 'node:http2'
import Fastify from 'fastify'
import { test } from 'vitest'
import { registerHealthEndpoint } from '../../../../../src/backends/node/api/health/healthEndpoint.js'

test('GET /api/health は HTTP OK と status が ok の JSON を返します', async () => {
  /** ソケットを開かずに登録済みの経路を呼び出すためのテスト用サーバー。 */
  const app = arrangeHealthApp()
  try {
    /** 状態コード、メディア型、JSON 本文を検証するための GET 応答。 */
    const response = await app.inject({ method: 'GET', url: '/api/health' })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    response.headers.should.have.property('content-type').that.include('application/json')
    response.json<{
      /** 稼働確認に成功したときの状態値。 */
      status: string
    }>().should.deep.equal({
      /** API が稼働していることを示す応答の状態値。 */
      status: 'ok'
    })
  } finally {
    await app.close()
  }
})

/** 稼働確認の経路を呼べるテスト用サーバーを用意します。 */
function arrangeHealthApp() {
  /** 稼働確認の経路を登録して返すFastifyアプリ。 */
  const app = Fastify()
  registerHealthEndpoint(app)
  return app
}
