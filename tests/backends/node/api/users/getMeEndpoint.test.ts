import { constants as HttpStatus } from 'node:http2'
import type { FastifyInstance } from 'fastify'
import { afterEach, beforeEach, test } from 'vitest'
import { createApp } from '../../../../../src/backends/node/app.js'
import { arrangeNextUnidentifiedUser, authorization, createTokenVerifierMock, 同一オリジンを示さないヘッダー値 } from '../authentication/endpointAuthenticationTestSupport.js'

/** 各ケースで本人の認証とプロジェクトの保存先を独立させた業務API。 */
let tested: FastifyInstance
/** 本人確認の結果と呼び出しをケースごとに観測する検証器。 */
let verifyToken: ReturnType<typeof createTokenVerifierMock>

beforeEach(() => {
  verifyToken = createTokenVerifierMock()
  tested = createApp({ verify: verifyToken })
})

afterEach(async () => {
  await tested.close()
})

test('プロジェクトを登録した利用者が本人情報を要求すると本人の全プロジェクトだけが識別子と名前を含むJSONのprojects配列で返ります', async () => {
  /** 本人が登録した開発プロジェクトの識別子。 */
  const 開発ID = await arrangeRegisteredProject('first-user', '開発')
  /** 本人が登録した確認プロジェクトの識別子。 */
  const 確認ID = await arrangeRegisteredProject('first-user', '確認')
  await arrangeRegisteredProject('second-user', '調査')

  /** 二件のプロジェクトを登録した本人の情報を要求した応答。 */
  const response = await tested.inject({
    method: 'GET', url: '/api/me',
    headers: { authorization: authorization('first-user'), 'sec-fetch-site': 'same-origin' },
  })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json().should.be.an('object').and.have.property('projects').that.is.an('array').and.have.deep.members([
    { id: 開発ID, name: '開発' },
    { id: 確認ID, name: '確認' },
  ])
})

test('プロジェクトを登録していない利用者が本人情報を要求するとHTTP OKとprojectsが空配列のJSONが返ります', async () => {
  await arrangeRegisteredProject('second-user', '調査')

  /** プロジェクトをまだ登録していない本人の情報を要求した応答。 */
  const response = await tested.inject({
    method: 'GET', url: '/api/me',
    headers: { authorization: authorization('first-user'), 'sec-fetch-site': 'same-origin' },
  })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json().should.be.an('object').and.have.property('projects').that.deep.equals([])
})

test('認証済み利用者が本人情報を要求するとJSONのルートには本人識別子を含めずprojectsだけが返ります', async () => {
  /** 認証済み利用者の本人情報を要求した応答。 */
  const response = await tested.inject({
    method: 'GET', url: '/api/me',
    headers: { authorization: authorization('first-user'), 'sec-fetch-site': 'same-origin' },
  })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json().should.be.an('object').and.have.all.keys('projects')
})

test('認証済みでもsame-siteの要求元から本人情報を要求するとHTTP Forbiddenが返ります', async () => {
  /** 有効な資格情報とsame-siteの要求元による応答。 */
  const response = await tested.inject({ method: 'GET', url: '/api/me', headers: {
    authorization: authorization(), 'sec-fetch-site': 'same-site',
  } })
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
})

test('認証済みでもcross-siteの要求元から本人情報を要求するとHTTP Forbiddenが返ります', async () => {
  /** 有効な資格情報とcross-siteの要求元による応答。 */
  const response = await tested.inject({ method: 'GET', url: '/api/me', headers: {
    authorization: authorization(), 'sec-fetch-site': 'cross-site',
  } })
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
})

test('認証済みでもSec-Fetch-Siteがnoneの本人情報要求にはHTTP Forbiddenが返ります', async () => {
  /** 有効な資格情報とSec-Fetch-Siteがnoneの要求による応答。 */
  const response = await tested.inject({ method: 'GET', url: '/api/me', headers: {
    authorization: authorization(), 'sec-fetch-site': 'none',
  } })
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
})

test('認証済みでもSec-Fetch-Siteがunknownの本人情報要求にはHTTP Forbiddenが返ります', async () => {
  /** 有効な資格情報とSec-Fetch-Siteがunknownの要求による応答。 */
  const response = await tested.inject({ method: 'GET', url: '/api/me', headers: {
    authorization: authorization(), 'sec-fetch-site': 'unknown',
  } })
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
})

test('認証済みでもSec-Fetch-Siteを省略した本人情報要求にはHTTP Forbiddenが返ります', async () => {
  /** 有効な資格情報を持ち、Sec-Fetch-Siteを省略した要求の応答。 */
  const response = await tested.inject({ method: 'GET', url: '/api/me', headers: { authorization: authorization() } })
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
})

// 07-本人取得-14 要求元の検証は未実装です。Nodeで同一オリジンを示さない要求を確認するときに解除します。
test.skip.each(同一オリジンを示さないヘッダー値)('認証済みでも同一オリジンを示さずに本人情報を要求するとHTTP Forbiddenが返ります (%s)', async (
  /** Sec-Fetch-Siteの値。 */
  origin
) => {
  /** 有効な資格情報と指定した要求元による応答。 */
  const response = await tested.inject({ method: 'GET', url: '/api/me', headers: {
    authorization: authorization(), ...(origin === undefined ? {} : { 'sec-fetch-site': origin }),
  } })
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
})

// 07-本人取得-16 要求元と認証の優先順は未検証です。Nodeで両条件を満たさない要求を確認するときに解除します。
test.skip('認証情報と同一オリジンを欠く本人情報要求にはHTTP Forbiddenが返ります', async () => {
  /** 認証情報と要求元のヘッダーを欠く要求の応答。 */
  const response = await tested.inject({ method: 'GET', url: '/api/me' })
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
})

// 07-本人取得-18 認証失敗は未検証です。Nodeで認証情報の欠落を確認するときに解除します。
test.skip('同一オリジンでも認証情報なしで本人情報を要求するとHTTP Unauthorizedが返ります', async () => {
  /** 同一オリジンで認証情報を欠く要求の応答。 */
  const response = await tested.inject({ method: 'GET', url: '/api/me', headers: { 'sec-fetch-site': 'same-origin' } })
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
})

// 07-本人取得-20 認証失敗は未検証です。Nodeで無効な認証情報を確認するときに解除します。
test.skip('同一オリジンでも無効なBearer認証情報で本人情報を要求するとHTTP Unauthorizedが返ります', async () => {
  arrangeNextUnidentifiedUser(verifyToken)

  /** 同一オリジンで無効な認証情報を渡した要求の応答。 */
  const response = await tested.inject({ method: 'GET', url: '/api/me', headers: {
    authorization: 'Bearer invalid', 'sec-fetch-site': 'same-origin',
  } })
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
})

// 07-本人取得-21 要求元の検証と本人確認の処理順は未検証です。Nodeで同一オリジンを示さない要求時の検証器呼び出しを確認するときに解除します。
test.skip('同一オリジンを示さない本人情報要求では本人確認の検証器を呼び出しません', async () => {
  /** 有効な資格情報を持ち、要求元を示さない本人情報要求の応答。 */
  const response = await tested.inject({ method: 'GET', url: '/api/me', headers: { authorization: authorization() } })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
  verifyToken.should.not.toHaveBeenCalled()
})

/**
 * 指定した利用者のプロジェクトを登録し、登録に成功したことを確認します。
 * @param user プロジェクトを登録する利用者の識別子。
 * @param name 登録するプロジェクトの名前。
 * @returns 登録時に発行された識別子。
 */
async function arrangeRegisteredProject(user: string, name: string): Promise<string> {
  /** 指定した利用者の登録APIから返る応答。 */
  const response = await tested.inject({
    method: 'POST', url: '/api/projects',
    headers: { authorization: authorization(user), 'sec-fetch-site': 'same-origin' },
    payload: { name },
  })
  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
  /** 登録時に発行された識別子。 */
  const { id } = response.json<{ id: string }>()
  id.should.be.a('string').and.matches(/\S/)
  return id
}
