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

function readProjectResponse(body: unknown): Project {
  if (typeof body !== 'object' || body === null || !('name' in body) || typeof body.name !== 'string') {
    throw new Error()
  }
  return new Project(body.name)
}
