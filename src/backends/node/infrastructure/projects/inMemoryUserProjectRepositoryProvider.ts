import type { Project, User } from 'kizamu-domain-typescript'
import type { ProjectRepository } from '../../application/projectRepository.js'
import type { UserProjectRepositoryProvider } from '../../application/userProjectRepositoryProvider.js'

export class InMemoryUserProjectRepositoryProvider implements UserProjectRepositoryProvider {
  private readonly repositories = new Map<string, ProjectRepository>()

  for(user: User): ProjectRepository {
    let repository = this.repositories.get(user.id)
    if (!repository) {
      const projects: Project[] = []
      repository = {
        add: (project) => { projects.push(project) },
        all: () => [...projects],
      }
      this.repositories.set(user.id, repository)
    }
    return repository
  }
}
