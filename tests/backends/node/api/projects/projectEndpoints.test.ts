import { constants as HttpStatus } from 'node:http2'
import Fastify, { type FastifyInstance } from 'fastify'
import { Project, User } from 'kizamu-domain-typescript'
import { afterEach, beforeEach, describe, test } from 'vitest'
import { registerProjectEndpoints } from '../../../../../src/backends/node/api/projects/projectEndpoints.js'
import { ProjectOperationsFactory } from '../../../../../src/backends/node/application/projects/projectOperationsFactory.js'
import { InMemoryUserProjectRepositoryProvider } from '../../../../../src/backends/node/infrastructure/projects/inMemoryUserProjectRepositoryProvider.js'
import { arrangeNextUnidentifiedUser, authorization, createTokenVerifierMock, 同一オリジンを示さないヘッダー値 } from '../authentication/endpointAuthenticationTestSupport.js'

/** 各ケースでプロジェクトのHTTP経路だけを登録するサーバー。 */
let tested: FastifyInstance
/** HTTP登録を経由せず、利用者ごとに保存済みの前提を用意する保存先。 */
let repositories: InMemoryUserProjectRepositoryProvider
/** 各ケースで本人の特定の成否を指定する検証器。 */
let verifyToken: ReturnType<typeof createTokenVerifierMock>

beforeEach(() => {
  repositories = new InMemoryUserProjectRepositoryProvider()
  verifyToken = createTokenVerifierMock()
  tested = Fastify()
  registerProjectEndpoints(tested, new ProjectOperationsFactory(repositories), { verify: verifyToken })
})

afterEach(async () => {
  await tested.close()
})

test('認証済み利用者がプロジェクトを登録すると HTTP Created と識別子付きのJSONが返されます', async () => {
  /** 有効な本人の資格情報で指定した名前を登録した応答。 */
  const response = await 登録要求を送る({ authorization: authorization(), 'sec-fetch-site': 'same-origin' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
  /** 登録応答から検証する名前と識別子。 */
  const project = response.json<{
    /** APIから返ったプロジェクト名。 */
    name: string,
    /** 文字列の識別子であることを確かめる応答値。 */
    id: unknown
  }>()
  Object.keys(project).sort().should.toStrictEqual(['id', 'name'])
  project.should.have.property('name', '開発')
  project.should.have.property('id').that.is.a('string').and.matches(/\S/)
})

test('認証情報なしでプロジェクト登録を要求すると HTTP Unauthorized が返ります', async () => {
  /** 同一オリジンだが資格情報を欠く登録要求への応答。 */
  const response = await 登録要求を送る({ 'sec-fetch-site': 'same-origin' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
})

test('無効なBearer認証情報でプロジェクト登録を要求すると HTTP Unauthorized が返ります', async () => {
  arrangeNextUnidentifiedUser(verifyToken)

  /** 無効なBearer資格情報で登録を要求した応答。 */
  const response = await 登録要求を送る({ authorization: 'Bearer invalid', 'sec-fetch-site': 'same-origin' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
})

test.each(同一オリジンを示さないヘッダー値)('同一オリジンを示さずにプロジェクト登録を要求すると本人確認の前に HTTP Forbidden が返ります (%s)', async (
  /** 要求元の条件を指定するSec-Fetch-Siteヘッダーの値。 */
  origin
) => {
  /** 有効な本人の資格情報を持ち、要求元の条件だけを変えた登録応答。 */
  const response = await 登録要求を送る({
    authorization: authorization(),
    ...(origin === undefined ? {} : { 'sec-fetch-site': origin }),
  })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
  verifyToken.should.not.toHaveBeenCalled()
})

test('プロジェクトを登録した利用者が一覧を要求すると本人が登録したプロジェクトだけがJSON配列で返ります', async () => {
  arrangeSavedProjects('first-user', new Project('開発', 'first-project'))
  arrangeSavedProjects('second-user', new Project('調査', 'second-project'))

  /** 保存済みの二人のうち一人目の資格情報で取得した一覧応答。 */
  const response = await 一覧要求を送る({ authorization: authorization('first-user'), 'sec-fetch-site': 'same-origin' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
  response.json().should.toStrictEqual([{ name: '開発', id: 'first-project' }])
})

describe('識別子付きのプロジェクトを保存済みのとき', () => {
  /** 保存済みの一覧を登録した本人として取得する、同一オリジンの要求ヘッダー。 */
  let 一覧要求ヘッダー: Record<string, string>

  beforeEach(() => {
    const user = 'first-user'
    arrangeSavedProjects(user, new Project('review', 'second-project'), new Project('development', 'first-project'))
    一覧要求ヘッダー = { authorization: authorization(user), 'sec-fetch-site': 'same-origin' }
  })

  test('プロジェクト一覧JSONは名前と識別子を保存順に返します', async () => {
    const response = await 一覧要求を送る(一覧要求ヘッダー)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    response.json().should.toStrictEqual([{ name: 'review', id: 'second-project' }, { name: 'development', id: 'first-project' }])
  })
})

test('識別子のないプロジェクトを含む一覧の要求は HTTP Internal Server Error を返し一覧の名前を含みません', async () => {
  arrangeSavedProjects('first-user', new Project('review', 'second-project'), new Project('development'))

  const response = await 一覧要求を送る({ authorization: authorization('first-user'), 'sec-fetch-site': 'same-origin' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_INTERNAL_SERVER_ERROR)
  response.body.should.not.contain('review')
  response.body.should.not.contain('development')
})

test('認証情報なしでプロジェクト一覧を要求すると HTTP Unauthorized が返ります', async () => {
  /** 同一オリジンだが資格情報を欠く一覧要求への応答。 */
  const response = await 一覧要求を送る({ 'sec-fetch-site': 'same-origin' })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
})

test('同一オリジンを示さないプロジェクト一覧要求は本人確認の前にHTTP Forbiddenを返します', async () => {
  /** 本人の資格情報は有効ですが同一オリジンを示していない一覧要求の応答。 */
  const response = await 一覧要求を送る({ authorization: authorization() })

  response.statusCode.should.equal(HttpStatus.HTTP_STATUS_FORBIDDEN)
  verifyToken.should.not.toHaveBeenCalled()
})

/**
 * 指定した利用者の保存先にプロジェクトを引数の順で登録します。
 * @param user 保存した利用者の識別子。
 * @param projects 保存済みとして扱うプロジェクト。
 */
function arrangeSavedProjects(user: string, ...projects: Project[]) {
  /** 指定された利用者の保存先。 */
  const repository = repositories.for(new User(user))
  for (const project of projects) repository.add(project)
}

/**
 * 指定された認証・要求元の条件で既定のプロジェクト名の登録を要求します。
 * @param headers 認証と要求元の条件をケースごとに指定するHTTPヘッダー。
 * @returns 既定のプロジェクト名を登録した要求へのHTTP応答の待機処理。
 */
function 登録要求を送る(headers: Record<string, string>) {
  return tested.inject({ method: 'POST', url: '/api/projects', headers, payload: { name: '開発' } })
}

/**
 * プロジェクト一覧を要求します。
 * @param headers 認証と要求元の条件をケースごとに指定するHTTPヘッダー。
 * @returns 指定した要求条件に対する一覧APIのHTTP応答の待機処理。
 */
function 一覧要求を送る(headers: Record<string, string>) {
  return tested.inject({ method: 'GET', url: '/api/projects', headers })
}
