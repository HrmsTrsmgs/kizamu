import type { Project } from 'kizamu-domain-typescript'

export interface ProjectRepository {
  add(project: Project): void
  all(): readonly Project[]
}
