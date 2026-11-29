import type { Project } from 'kizamu-domain-typescript'

export type ProjectGateway = {
  registerProject: (name: string) => Promise<Project>
}
