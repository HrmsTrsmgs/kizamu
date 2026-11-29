import Fastify, { type FastifyInstance } from 'fastify'
import type { IdTokenVerifier } from './api/authentication/bearerAuthentication.js'
import { registerHealthEndpoint } from './api/health/healthEndpoint.js'
import { registerProjectEndpoints } from './api/projects/projectEndpoints.js'
import { registerTimeRecordEndpoints } from './api/timeRecords/timeRecordEndpoints.js'
import { ProjectOperationsFactory } from './application/projectOperationsFactory.js'
import { TimeRecordOperationsFactory } from './application/timeRecordOperationsFactory.js'
import { GoogleIdTokenVerifier } from './infrastructure/authentication/googleIdTokenVerifier.js'
import { InMemoryUserProjectRepositoryProvider } from './infrastructure/projects/inMemoryUserProjectRepositoryProvider.js'
import { timeRecordIdProvider } from './infrastructure/timeRecords/timeRecordIdProvider.js'
import { timeProvider } from './infrastructure/timeRecords/timeProvider.js'
import { InMemoryUserTimeRecordRepositoryProvider } from './infrastructure/timeRecords/inMemoryUserTimeRecordRepositoryProvider.js'

export function createApp(verifier: IdTokenVerifier = new GoogleIdTokenVerifier(process.env.GOOGLE_CLIENT_ID ?? '')): FastifyInstance {
  const app = Fastify()
  const repositories = new InMemoryUserTimeRecordRepositoryProvider()
  const timeRecords = new TimeRecordOperationsFactory(repositories, timeRecordIdProvider, timeProvider)
  const projects = new ProjectOperationsFactory(new InMemoryUserProjectRepositoryProvider())

  registerHealthEndpoint(app)
  registerTimeRecordEndpoints(app, timeRecords, verifier)
  registerProjectEndpoints(app, projects, verifier)
  return app
}
