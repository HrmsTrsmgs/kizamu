import { randomUUID } from 'node:crypto'
import { Project } from 'kizamu-domain-typescript'
import type { ProjectRepository } from './projectRepository.js'

export class ProjectOperations {
  constructor(private readonly repository: ProjectRepository) {}

  register(name: string): Project {
    const project = new Project(name, randomUUID())
    this.repository.add(project)
    return project
  }

  getProjects(): readonly Project[] {
    return this.repository.all()
  }
}
