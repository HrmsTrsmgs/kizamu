import type { Project } from 'kizamu-domain-typescript'

export type ProjectGateway = {
  getProjects: () => Promise<readonly Project[]>
  registerProject: (name: string) => Promise<Project>
}
