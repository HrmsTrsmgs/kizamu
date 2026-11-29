import { Project } from 'kizamu-domain-typescript'
import type { ProjectGateway } from '../../../../src/frontends/react/src/presentation/projects/projectGateway'

export function createProjectGatewayStub(): ProjectGateway {
  return { getProjects: async () => [], registerProject: async name => new Project(name) }
}
