import { constants as HttpStatus } from 'node:http2'
import Fastify from 'fastify'
import { test } from 'vitest'
import { registerHealthEndpoint } from '../../../../../src/backends/node/api/health/healthEndpoint.js'

test('GET /api/health は HTTP OK と status が ok の JSON を返します', async () => {
  const app = Fastify()
  registerHealthEndpoint(app)
  try {
    const response = await app.inject({ method: 'GET', url: '/api/health' })

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    response.headers.should.have.property('content-type').that.include('application/json')
    response.json<{ status: string }>().should.deep.equal({ status: 'ok' })
  } finally {
    await app.close()
  }
})
