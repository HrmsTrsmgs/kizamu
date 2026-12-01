import type { User } from 'kizamu-domain-typescript'
import { ProjectOperations } from './projectOperations.js'
import type { UserProjectRepositoryProvider } from './userProjectRepositoryProvider.js'

export class ProjectOperationsFactory {
  constructor(private readonly repositoryProvider: UserProjectRepositoryProvider) {}

  for(user: User): ProjectOperations {
    return new ProjectOperations(this.repositoryProvider.for(user))
  }
}