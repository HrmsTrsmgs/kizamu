import Fastify, { type FastifyInstance } from 'fastify'
import { registerHealthEndpoint } from './api/health/healthEndpoint.js'
import { registerTimeRecordEndpoints } from './api/timeRecords/timeRecordEndpoints.js'
import { TimeRecordOperationsFactory } from './application/timeRecordOperationsFactory.js'
import { GoogleIdTokenVerifier } from './infrastructure/authentication/googleIdTokenVerifier.js'
import { timeRecordIdAndTimeProvider } from './infrastructure/timeRecords/timeRecordIdAndTimeProvider.js'
import { InMemoryTimeRecordRepository } from './infrastructure/timeRecords/inMemoryTimeRecordRepository.js'

export function createApp(verifier = new GoogleIdTokenVerifier(process.env.GOOGLE_CLIENT_ID ?? '')): FastifyInstance {
  const app = Fastify()
  const timeRecords = new TimeRecordOperationsFactory(() => new InMemoryTimeRecordRepository(), timeRecordIdAndTimeProvider)

  registerHealthEndpoint(app)
  registerTimeRecordEndpoints(app, timeRecords, verifier)
  return app
}
