import { Project } from 'kizamu-domain-typescript'
import { requestAuthenticatedJson } from '../authentication/authenticatedJsonApiClient'

export function createProjectApiClient(token: string) {
  return {
    async registerProject(name: string): Promise<Project> {
      const body = await requestAuthenticatedJson('/api/projects', {
        method: 'POST',
        headers: { Authorization: `Bearer ${token}`, 'Content-Type': 'application/json' },
        body: JSON.stringify({ name }),
      })
      if (typeof body !== 'object' || body === null || !('name' in body) || typeof body.name !== 'string') {
        throw new Error()
      }
      return new Project(body.name)
    },
  }
}
