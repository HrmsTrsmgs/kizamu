import type { User } from 'kizamu-domain-typescript'
import type { ProjectRepository } from './projectRepository.js'

export interface UserProjectRepositoryProvider {
  for(user: User): ProjectRepository
}