import { constants as HttpStatus } from 'node:http2'
import Fastify, { type FastifyInstance } from 'fastify'
import { Project, TimeRecord, User } from 'kizamu-domain-typescript'
import { afterEach, beforeEach, describe, test } from 'vitest'
import { registerProjectEndpoints } from '../../../../../src/backends/node/api/projects/projectEndpoints.js'
import { ProjectOperationsFactory } from '../../../../../src/backends/node/application/projects/projectOperationsFactory.js'
import { InMemoryUserProjectRepositoryProvider } from '../../../../../src/backends/node/infrastructure/projects/inMemoryUserProjectRepositoryProvider.js'
import { arrangeNextUnidentifiedUser, authorization, createTokenVerifierMock, defaultUser, 同一オリジンを示さないヘッダー値 } from '../authentication/endpointAuthenticationTestSupport.js'

import { registerTimeRecordEndpoints } from '../../../../../src/backends/node/api/timeRecords/timeRecordEndpoints.js'
import { TimeRecordOperationsFactory } from '../../../../../src/backends/node/application/timeRecords/timeRecordOperationsFactory.js'
import { InMemoryUserTimeRecordRepositoryProvider } from '../../../../../src/backends/node/infrastructure/timeRecords/inMemoryUserTimeRecordRepositoryProvider.js'
import {
  getTimeRecordsResponse, postFromSameOrigin, postWithoutAuthorization, 記録ID,
  開始時刻, 開始時刻のJSON, 終了時刻, 終了時刻のJSON,
} from '../timeRecords/timeRecordEndpointTestSupport.js'

/** 各ケースでプロジェクトのHTTP経路を登録し、記録との接続を確認するときには記録APIも登録するサーバー。 */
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

describe('識別子ありと識別子なしのプロジェクトを保存済みのとき', () => {
  /** 保存済みの一覧を登録した本人として取得する、同一オリジンの要求ヘッダー。 */
  let 一覧要求ヘッダー: Record<string, string>

  beforeEach(() => {
    const user = 'first-user'
    arrangeSavedProjects(user, new Project('review', 'second-project'), new Project('development'))
    一覧要求ヘッダー = { authorization: authorization(user), 'sec-fetch-site': 'same-origin' }
  })

  test('プロジェクト一覧JSONは保存順に並びます', async () => {
    const response = await 一覧要求を送る(一覧要求ヘッダー)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    response.json<{ name: string }[]>().map(({ name }) => name).should.toStrictEqual(['review', 'development'])
  })

  test('プロジェクト一覧JSONは識別子がある項目にidを含め、ない項目ではidを省略します', async () => {
    const response = await 一覧要求を送る(一覧要求ヘッダー)

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    response.json().should.have.deep.members([{ name: 'review', id: 'second-project' }, { name: 'development' }])
  })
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

describe('本人が開発プロジェクトを登録済みのとき', () => {
  /** 変更要求の宛先と、変更後の一覧や過去の記録で照合する識別子。 */
  const 開発ID = 'development'
  /** 記録の所属先としても使う、本人の保存済みプロジェクト。 */
  let 開発: Project
  /** 認証情報を省く場合を除いて本人として送る同一オリジンの要求。 */
  let 本人のヘッダー: Record<string, string>

  beforeEach(() => {
    開発 = new Project('開発', 開発ID)
    arrangeSavedProjects(defaultUser, 開発)
    本人のヘッダー = { authorization: authorization(), 'sec-fetch-site': 'same-origin' }
  })

  // 06-HTTP-02 名前変更APIは未実装です。識別子を維持した名前変更を確認するRedで解除します。
  test.skip('本人がプロジェクト名を変更すると一覧JSONでは同じ識別子の名前が変わります', async () => {
    const renamed = await 名前変更を要求する(本人のヘッダー, '製品開発')
    renamed.statusCode.should.be.within(200, 299)

    const response = await 一覧要求を送る(本人のヘッダー)
    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    response.json().should.toStrictEqual([{ id: 開発ID, name: '製品開発' }])
  })

  // 06-HTTP-20 名前変更APIは未実装です。本人以外の変更要求を拒否するRedで解除します。
  test.skip('他の利用者の名前変更要求には HTTP Not Found を返し本人の一覧JSONの識別子と名前は変わりません', async () => {
    const 他の利用者の応答 = await 名前変更を要求する({ ...本人のヘッダー, authorization: authorization('another-user') }, '製品開発')

    他の利用者の応答.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
    const 一覧 = await 一覧要求を送る(本人のヘッダー)
    一覧.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    一覧.json().should.toStrictEqual([{ id: 開発ID, name: '開発' }])

    const 本人の応答 = await 名前変更を要求する(本人のヘッダー, '製品開発')
    本人の応答.statusCode.should.be.within(200, 299)
  })

  // 06-認証-02 名前変更APIは未実装です。未認証の変更を拒否するRedで解除します。
  test.skip('認証情報なしの名前変更要求には HTTP Unauthorized を返し本人の一覧JSONの識別子と名前は変わりません', async () => {
    const response = await 名前変更を要求する({ 'sec-fetch-site': 'same-origin' }, '製品開発')

    response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
    const 一覧 = await 一覧要求を送る(本人のヘッダー)
    一覧.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
    一覧.json().should.toStrictEqual([{ id: 開発ID, name: '開発' }])
  })

  test('本人が指定したプロジェクトのアーカイブを受け付けます', async () => {
    const response = await postFromSameOrigin(tested, アーカイブ先(開発ID))

    response.statusCode.should.be.within(200, 299)
  })

  describe('アーカイブ要求後の作業記録', () => {
    /** 記録APIが本人の完了記録を参照する保存先。 */
    let records: InMemoryUserTimeRecordRepositoryProvider

    beforeEach(() => {
      records = new InMemoryUserTimeRecordRepositoryProvider()
      registerTimeRecordEndpoints(
        tested,
        new TimeRecordOperationsFactory(records, () => 記録ID, () => 開始時刻),
        new ProjectOperationsFactory(repositories),
        { verify: verifyToken },
      )
    })

    // 06-HTTP-22 アーカイブAPIは未実装です。本人以外のアーカイブ要求を拒否するRedで解除します。
    test.skip('他の利用者のアーカイブ要求には HTTP Not Found を返し本人の記録開始は成功し応答JSONの所属は同じプロジェクトです', async () => {
      const 調査ID = 'research'
      arrangeSavedProjects(defaultUser, new Project('調査', 調査ID))

      const 他の利用者の応答 = await postFromSameOrigin(tested, アーカイブ先(開発ID), 'another-user')

      他の利用者の応答.statusCode.should.equal(HttpStatus.HTTP_STATUS_NOT_FOUND)
      const 開始応答 = await 本人が記録の開始を要求する(開発ID)
      開始応答.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
      開始応答.json().should.have.property('projectId', 開発ID)

      const 本人の応答 = await postFromSameOrigin(tested, アーカイブ先(調査ID))
      本人の応答.statusCode.should.be.within(200, 299)
    })

    // 06-認証-04 アーカイブAPIは未実装です。未認証のアーカイブを拒否するRedで解除します。
    test.skip('認証情報なしのアーカイブ要求には HTTP Unauthorized を返し本人の記録開始は成功し応答JSONの所属は同じプロジェクトです', async () => {
      const response = await postWithoutAuthorization(tested, アーカイブ先(開発ID))

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_UNAUTHORIZED)
      const 開始応答 = await 本人が記録の開始を要求する(開発ID)
      開始応答.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
      開始応答.json().should.have.property('projectId', 開発ID)
    })

    test('アーカイブしたプロジェクトへの開始要求には HTTP Conflict を返し記録を作成せず本人の記録一覧JSONは空のままです', async () => {
      await 本人がアーカイブする()

      /** アーカイブ済みの開発への記録開始要求に対する応答。 */
      const response = await 本人が記録の開始を要求する(開発ID)

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CONFLICT)
      /** 開始要求後に取得した本人の記録一覧の応答。 */
      const 一覧 = await getTimeRecordsResponse(tested)
      一覧.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
      一覧.json().should.toStrictEqual([])
    })

    // 06-HTTP-08 アーカイブAPIは未実装です。過去の完了記録と所属を維持するRedで解除します。
    test.skip('プロジェクトをアーカイブしても一覧JSONに以前の完了記録と所属が残ります', async () => {
      arrangeCompletedRecord(開発)

      await 本人がアーカイブする()

      const response = await getTimeRecordsResponse(tested)
      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_OK)
      response.json().should.toStrictEqual([
        { id: 記録ID, startedAt: 開始時刻のJSON, endedAt: 終了時刻のJSON, projectId: 開発ID },
      ])
    })

    test('開発をアーカイブしても調査で記録を開始すると HTTP Created を返し応答JSONの所属は調査です', async () => {
      /** 開始先として登録し、応答の所属と照合する調査の識別子。 */
      const 調査ID = 'research'
      arrangeSavedProjects(defaultUser, new Project('調査', 調査ID))
      arrangeArchivedProject(開発)

      /** 調査への記録開始要求に対する応答。 */
      const response = await 本人が記録の開始を要求する(調査ID)

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CREATED)
      response.json().should.have.property('projectId', 調査ID)
    })

    test('完了記録があるアーカイブ済みのプロジェクトへの開始要求には HTTP Conflict を返します', async () => {
      arrangeCompletedRecord(開発)
      arrangeArchivedProject(開発)

      /** アーカイブ済みの開発への記録開始要求に対する応答。 */
      const response = await 本人が記録の開始を要求する(開発ID)

      response.statusCode.should.equal(HttpStatus.HTTP_STATUS_CONFLICT)
    })

    /**
     * 本人の保存先にあるプロジェクトをアーカイブ済みに置き換えます。
     * @param project 本人の保存先に登録済みのプロジェクト。
     */
    function arrangeArchivedProject(project: Project) {
      repositories.for(new User(defaultUser)).replace(project.archive())
    }

    /**
     * 本人の作業記録に、指定のプロジェクトで完了した一件を保存します。
     * @param project 記録時点の所属先。
     */
    function arrangeCompletedRecord(project: Project) {
      records.for(new User(defaultUser)).add(new TimeRecord(記録ID, 開始時刻, 終了時刻, project))
    }

    /**
     * 本人の資格情報で指定のプロジェクトに記録の開始を要求します。
     * @param projectId 新規記録の所属先の識別子。
     * @returns 記録の開始要求に対するHTTP応答の待機処理。
     */
    function 本人が記録の開始を要求する(projectId: string) {
      return tested.inject({
        method: 'POST', url: '/api/time-records/start', headers: 本人のヘッダー, payload: { projectId },
      })
    }

    /**
     * 本人が開発プロジェクトをアーカイブし、成功を確認してから後続の操作に進みます。
     * @returns アーカイブの成功を確認するまでの待機処理。
     */
    async function 本人がアーカイブする() {
      /** 本人の開発プロジェクトへのアーカイブ要求に対する応答。 */
      const response = await postFromSameOrigin(tested, アーカイブ先(開発ID))
      response.statusCode.should.be.within(200, 299)
    }
  })

  /**
   * 登録済みプロジェクトのアーカイブ要求先を返します。
   * @param projectId アーカイブするプロジェクトの識別子。
   * @returns 指定したプロジェクトのアーカイブAPIの相対URL。
   */
  function アーカイブ先(projectId: string) {
    return '/api/projects/' + projectId + '/archive'
  }

  /**
   * 保存済みの開発プロジェクトの名前変更を要求します。
   * @param headers 認証情報と要求元を指定するHTTPヘッダー。
   * @param name 変更後のプロジェクト名。
   * @returns 名前変更要求に対するHTTP応答の待機処理。
   */
  function 名前変更を要求する(headers: Record<string, string>, name: string) {
    return tested.inject({ method: 'PATCH', url: '/api/projects/' + 開発ID, headers, payload: { name } })
  }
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
