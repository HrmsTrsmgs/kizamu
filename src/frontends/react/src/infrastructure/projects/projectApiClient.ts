import { Project } from 'kizamu-domain-typescript'
import type { ProjectGateway } from '../../presentation/projects/projectGateway'
import { requestAuthenticatedJson } from '../authentication/authenticatedJsonApiClient'

export function createProjectApiClient(token: string): ProjectGateway {
  return {
    async getProjects() {
      const body = await requestAuthenticatedJson('/api/projects', token)
      if (!Array.isArray(body)) throw new Error()
      return body.map(readProjectResponse)
    },
    async registerProject(name: string): Promise<Project> {
      const body = await requestAuthenticatedJson('/api/projects', token, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ name }),
      })
      return readProjectResponse(body)
    },
  }
}

/** APIのプロジェクト応答をプロジェクトへ変換します。 */
function readProjectResponse(body: unknown): Project {
  assertProject(body)
  return new Project(body.name, body.id)
}

/** 応答に文字列のプロジェクト名と識別子があることを確認します。 */
function assertProject(body: unknown): asserts body is { name: string; id: string } {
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
