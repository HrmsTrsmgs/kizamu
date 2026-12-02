import { constants as HttpStatus } from 'node:http2'
import Fastify, { type FastifyInstance } from 'fastify'
import { User } from 'kizamu-domain-typescript'
import { afterEach, beforeEach, expect, test, vi, type Mock } from 'vitest'
import type { IdTokenVerifier } from '../../../../../src/backends/node/api/authentication/bearerAuthentication.js'
import { withAuthenticatedUser } from '../../../../../src/backends/node/api/authentication/withAuthenticatedUser.js'

/** 共通処理を実際のHTTP応答に接続し、各ケースで閉じるためのサーバー。 */
let app: FastifyInstance
/** 認証に成功・失敗したときの本人情報を指定する検証器。 */
let verifyToken: Mock<IdTokenVerifier['verify']>
/** 本人確認後に呼ばれる処理の代役。渡された利用者と処理結果を確認します。 */
let operation: Mock<(/** 本人確認で特定された利用者。 */ user: User) => string>
/** 共通処理からFastifyに伝わった障害。 */
let observedError: Error | undefined

beforeEach(() => {
  app = Fastify()
  verifyToken = vi.fn()
  operation = vi.fn()
  observedError = undefined
  app.get('/',
    /**
     * @param request 共通処理に認証情報を渡すHTTP要求。
     * @param reply 共通処理の応答を確認するHTTP応答。
     */
    (request, reply) =>
      withAuthenticatedUser(request.headers.authorization, reply, { verify: verifyToken }, operation))
  app.addHook('onError',
    /**
     * @param _request 障害が伝わったHTTP要求。代役では参照しません。
     * @param _reply 障害へのHTTP応答。代役では参照しません。
     * @param error 共通処理からそのまま伝わった例外。
     * @param done 例外の観測後にFastify側の処理を再開します。
     */
    (_request, _reply, error, done) => {
      observedError = error
      done()
    })
})

afterEach(async () => {
  await app.close()
})

test('本人を確認できるとその利用者を処理へ渡して処理の結果を返します', async () => {
  /** 検証器が本人として返した利用者。 */
  const user = new User('verified-user')
  verifyToken.mockResolvedValue(user)
  operation.mockReturnValue('操作結果')

  /** 認証を経由して実行した操作の応答。 */
  const response = await 要求を送る('Bearer valid-token')

  verifyToken.should.toHaveBeenCalledWith('valid-token')
  operation.should.have.callCount(1)
  expect(operation.mock.calls[0]?.[0]).toBe(user)
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.body.should.equal('操作結果')
})

test.each([undefined, 'Bearer invalid'])('本人を確認できない場合（%s）は処理を呼ばずHTTP Unauthorizedを返します', async (
  /** 認証情報の省略または検証できないBearer資格情報。 */
  authorization
) => {
  verifyToken.mockResolvedValue(null)

  /** 本人が特定できない要求に対する応答。 */
  const response = await 要求を送る(authorization)

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
  response.body.should.equal('')
  operation.should.not.toHaveBeenCalled()
})

test('検証器で障害が発生すると処理を呼ばず元の例外をFastifyへ伝えます', async () => {
  /** 認証処理からそのまま伝わることを照合する障害。 */
  const failure = new Error('verification failure')
  verifyToken.mockRejectedValue(failure)

  /** 検証器の障害で中断された要求への応答。 */
  const response = await 要求を送る('Bearer valid-token')

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_INTERNAL_SERVER_ERROR)
  expect(observedError).toBe(failure)
  operation.should.not.toHaveBeenCalled()
})

test('本人用の処理で障害が発生すると元の例外をFastifyへ伝えます', async () => {
  verifyToken.mockResolvedValue(new User('verified-user'))
  /** 認証後の処理からそのまま伝わることを照合する障害。 */
  const failure = new Error('operation failure')
  operation.mockImplementation(() => { throw failure })

  /** 本人用の処理で起きた障害への応答。 */
  const response = await 要求を送る('Bearer valid-token')

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_INTERNAL_SERVER_ERROR)
  expect(observedError).toBe(failure)
})

/**
 * Authorizationの値や欠落だけを変えて共通処理を登録した経路に要求します。
 * @param authorization HTTP要求に付ける認証ヘッダー。undefinedの場合は省略します。
 */
function 要求を送る(authorization: string | undefined) {
  return app.inject({
    method: 'GET', url: '/',
    headers: authorization === undefined ? {} : { authorization },
  })
}
