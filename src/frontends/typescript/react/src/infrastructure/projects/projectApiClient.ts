import type { ProjectRegistrationRequest, ProjectResponse } from 'kizamu-api-typescript'
import { Project } from 'kizamu-domain-typescript'
import type { ProjectGateway } from '../../presentation/projects/projectGateway'
import { requestAuthenticatedJson } from '../authentication/authenticatedJsonApiClient'

/**
 * 指定したトークンの利用者に対するプロジェクト一覧取得・登録の接続先を作ります。
 * @param token 認証結果として Google から受け取る ID トークン。
 */
export function createProjectApiClient(token: string): ProjectGateway {
  return {
    /** 応答の順序を保ってプロジェクトを返します。不正な一覧や要素はエラーとして扱います。 */
    async getProjects() {
      /** 配列かどうかを検証する前の一覧応答。 */
      const body = await requestAuthenticatedJson('/api/projects', token)
      if (!Array.isArray(body)) throw new Error()
      return body.map(readProjectResponse)
    },
    /**
     * 入力した名前を送信し、応答が返した名前と識別子からプロジェクトを作ります。
     * @param name 登録または入力するプロジェクト名。
     */
    async registerProject(name: string): Promise<Project> {
      /** 登録後にサーバーが返したプロジェクトの JSON。 */
      const body = await requestAuthenticatedJson('/api/projects', token, {
        method: 'POST',
        headers: {
          /** プロジェクト名を JSON で送ることを示すメディアタイプ。 */
          'Content-Type': 'application/json'
        },
        body: JSON.stringify({
          /** この要求または応答で扱うプロジェクト名。 */
          name
        } satisfies ProjectRegistrationRequest),
      })
      return readProjectResponse(body)
    },
  }
}

/**
 * 文字列の名前と識別子を持つ応答からプロジェクトを復元します。不正な応答はエラーになります。
 * @param body 応答の形式を検査する前の JSON 値。
 */
function readProjectResponse(body: unknown): Project {
  assertProject(body)
  return new Project(body.name, body.id)
}

/**
 * 応答に文字列のプロジェクト名と識別子があることを確認します。
 * @param body プロジェクト応答として検査する JSON の値。
 */
function assertProject(body: unknown): asserts body is ProjectResponse & { id: string } {
  if (
    typeof body !== 'object' ||
    body === null ||
    !('name' in body) ||
    typeof body.name !== 'string' ||
    !('id' in body) ||
    typeof body.id !== 'string'
  ) {
    throw new Error()
  }
}
