import Fastify, { type FastifyInstance } from 'fastify'
import { registerHealthEndpoint } from './api/health/healthEndpoint.js'
import { registerTimeRecordEndpoints } from './api/timeRecords/timeRecordEndpoints.js'
import { TimeRecordService } from './application/timeRecordService.js'
import { GoogleIdTokenVerifier } from './infrastructure/authentication/googleIdTokenVerifier.js'
import { timeRecordSources } from './infrastructure/timeRecords/timeRecordSources.js'
import { InMemoryTimeRecordState } from './infrastructure/timeRecords/timeRecordState.js'

export function createApp(verifier = new GoogleIdTokenVerifier(process.env.GOOGLE_CLIENT_ID ?? '')): FastifyInstance {
  const app = Fastify()
  const timeRecords = new TimeRecordService(() => new InMemoryTimeRecordState(), timeRecordSources)

  registerHealthEndpoint(app)
  registerTimeRecordEndpoints(app, timeRecords, verifier)
  return app
}
