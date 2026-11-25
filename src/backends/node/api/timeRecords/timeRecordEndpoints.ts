import type { FastifyInstance } from 'fastify'
import { TimeRecordNotFoundError } from '../../application/timeRecordOperations.js'
import type { TimeRecordService } from '../../application/timeRecordService.js'
import { getAuthenticatedUser, type IdTokenVerifier } from '../authentication/bearerAuthentication.js'
import { toTimeRecordResponse } from './timeRecordResponse.js'

export function registerTimeRecordEndpoints(app: FastifyInstance, timeRecords: TimeRecordService, verifier: IdTokenVerifier): void {
  app.register(async (sameOriginApp) => {
    sameOriginApp.addHook('preHandler', async (request, reply) => {
      if (request.headers['sec-fetch-site'] !== 'same-origin') return reply.code(403).send()
    })
    sameOriginApp.post('/api/time-records/start', async (request, reply) => {
      const user = await getAuthenticatedUser(request.headers.authorization, verifier)
      if (user === null) return reply.code(401).send()
      return reply.code(201).send(toTimeRecordResponse(timeRecords.for(user).start()))
    })
    sameOriginApp.post<{ Params: { id: string } }>('/api/time-records/:id/end', async (request, reply) => {
      const user = await getAuthenticatedUser(request.headers.authorization, verifier)
      if (user === null) return reply.code(401).send()
      try {
        return toTimeRecordResponse(timeRecords.for(user).end(request.params.id))
      } catch (error) {
        if (error instanceof TimeRecordNotFoundError) return reply.code(404).send()
        throw error
      }
    })
  })
  app.get('/api/time-records', async (request, reply) => {
    const user = await getAuthenticatedUser(request.headers.authorization, verifier)
    if (user === null) return reply.code(401).send()
    return timeRecords.for(user).getRecords().map(toTimeRecordResponse)
  })
}
