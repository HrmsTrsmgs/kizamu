import { constants as HttpStatus } from 'node:http2'
import { test } from 'vitest'
import { setupTimeRecordEndpointTests } from './timeRecordEndpointTestSupport.js'

/** Bearer以外の資格情報の扱いを一覧ルートで確認する環境。 */
const api = setupTimeRecordEndpointTests()

test('記録一覧APIにBasic認証で要求を送ると HTTP Unauthorized が返されます', async () => {
  /** Basic方式のヘッダーで記録一覧を要求したときの応答。 */
  const response = await api.app.inject({
    method: 'GET',
    url: '/api/time-records',
    headers: {
      /** 要求に付ける Authorization ヘッダーの値。 */
      authorization: 'Basic token'
    },
  })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
})
