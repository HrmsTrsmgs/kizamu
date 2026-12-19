import { constants as HttpStatus } from 'node:http2'
import type { FastifyInstance } from 'fastify'
import { afterEach, beforeEach, test } from 'vitest'
import { createApp } from '../../../../../src/backends/node/app.js'
import { authorization, createTokenVerifierMock } from '../authentication/endpointAuthenticationTestSupport.js'

/** 各ケースで本人の認証とプロジェクトの保存先を独立させた業務API。 */
let tested: FastifyInstance

beforeEach(() => {
  tested = createApp({ verify: createTokenVerifierMock() })
})

afterEach(async () => {
  await tested.close()
})

// 07-本人取得-02 本人情報取得は未実装です。Nodeで本人のプロジェクトを返すときに解除します。
test.skip('プロジェクトを登録した利用者が本人情報を要求すると本人の全プロジェクトだけが識別子と名前を含むJSONのprojects配列で返ります', async () => {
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

// 07-本人取得-04 プロジェクト未登録の本人情報取得は未検証です。Nodeでプロジェクトが0件のときの応答を確認するときに解除します。
test.skip('プロジェクトを登録していない利用者が本人情報を要求するとHTTP OKとprojectsが空配列のJSONが返ります', async () => {
  await arrangeRegisteredProject('second-user', '調査')

  /** プロジェクトをまだ登録していない本人の情報を要求した応答。 */
  const response = await tested.inject({
    method: 'GET', url: '/api/me',
    headers: { authorization: authorization('first-user'), 'sec-fetch-site': 'same-origin' },
  })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json().should.be.an('object').and.have.property('projects').that.deep.equals([])
})

// 07-本人取得-06 本人情報応答の識別子非公開は未検証です。Nodeで本人情報のJSONルートを確認するときに解除します。
test.skip('認証済み利用者が本人情報を要求するとJSONのルートには本人識別子を含めずprojectsだけが返ります', async () => {
  /** 認証済み利用者の本人情報を要求した応答。 */
  const response = await tested.inject({
    method: 'GET', url: '/api/me',
    headers: { authorization: authorization('first-user'), 'sec-fetch-site': 'same-origin' },
  })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json().should.be.an('object').and.have.all.keys('projects')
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
