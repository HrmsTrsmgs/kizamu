import { constants as HttpStatus } from 'node:http2'
import { test } from 'vitest'
import { setupTimeRecordEndpointTests } from './timeRecordEndpointTestSupport.js'

const api = setupTimeRecordEndpointTests()

test('記録一覧APIにBasic認証で要求を送ると HTTP Unauthorized が返されます', async () => {
  const response = await api.app.inject({
    method: 'GET',
    url: '/api/time-records',
    headers: { authorization: 'Basic token' },
  })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
})
