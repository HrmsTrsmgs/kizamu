import type { ProjectRegistrationRequest, ProjectResponse } from 'kizamu-api-typescript'
import { Project } from 'kizamu-domain-typescript'
import type { ProjectGateway } from '../../presentation/projects/projectGateway'
import { requestAuthenticatedJson } from '../authentication/authenticatedJsonApiClient'

/**
 * 指定したトークンの利用者に対するプロジェクト一覧取得・登録・名前変更の接続先を作ります。
 * @param token 認証結果として Google から受け取る ID トークン。
 * @returns このトークンでプロジェクト一覧を取得し、新規登録と名前変更を要求する接続先。
 */
export function createProjectApiClient(token: string): ProjectGateway {
  return {
    /**
     * サーバーで登録済みのプロジェクト一覧を取得します。
     * @returns サーバーの応答順のプロジェクト一覧を返す Promise。通信や一覧・要素の応答形式の失敗は拒否で伝えます。
     */
    async getProjects() {
      /** 配列かどうかを検証する前の一覧応答。 */
      const body = await requestAuthenticatedJson('/api/projects', token)
      if (!Array.isArray(body)) throw new Error()
      return body.map(readProjectResponse)
    },
    /**
     * 指定したプロジェクトの名前変更を要求します。
     * @param project 名前を変更する登録済みのプロジェクト。
     * @param name 変更後の名前。
     * @returns 名前変更が完了する Promise。通信に失敗した場合は拒否されます。
     */
    async renameProject(project, name) {
      await requestAuthenticatedJson(`/api/projects/${project.id}`, token, {
        method: 'PATCH',
        headers: {
          /** プロジェクト名を JSON で送ることを示すメディアタイプ。 */
          'Content-Type': 'application/json'
        },
        body: JSON.stringify({
          /** 変更後のプロジェクト名。 */
          name
        } satisfies ProjectRegistrationRequest),
      })
    },
    /**
     * 指定した名前のプロジェクトの新規登録を要求します。
     * @param name 登録または入力するプロジェクト名。
     * @returns サーバーで確定した名前と識別子を持つプロジェクトを返す Promise。通信・応答形式の失敗時は拒否されます。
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
 * @returns 応答に含まれる名前と識別子をもつプロジェクト。
 * @throws {Error} プロジェクト応答の形式を満たさない場合。
 */
function readProjectResponse(body: unknown): Project {
  assertProject(body)
  return new Project(body.name, body.id)
}

/**
 * 応答に文字列のプロジェクト名と識別子があることを確認します。
 * @param body プロジェクト応答として検査する JSON の値。
 * @throws {Error} 登録済みプロジェクトに必要な名前や識別子が存在しないか、文字列でない場合。
 */
function assertProject(body: unknown): asserts body is ProjectResponse & {
  /** 登録済みのプロジェクトを識別するために必須の文字列。 */
  id: string
} {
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
