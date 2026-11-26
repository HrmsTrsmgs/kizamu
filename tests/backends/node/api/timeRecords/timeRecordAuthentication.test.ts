import { constants as HttpStatus } from 'node:http2'
import { test } from 'vitest'
import { setupTimeRecordEndpointTests } from './timeRecordEndpointTestSupport.js'

const api = setupTimeRecordEndpointTests()

test.each([
  { method: 'GET', url: '/api/time-records' },
  { method: 'POST', url: '/api/time-records/start' },
] as const)('記録APIにBasic認証で$method要求を送ると HTTP Unauthorized が返されます', async ({ method, url }) => {
  const response = await api.app.inject({
    method,
    url,
    headers: { authorization: 'Basic token', 'sec-fetch-site': 'same-origin' },
  })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
})
