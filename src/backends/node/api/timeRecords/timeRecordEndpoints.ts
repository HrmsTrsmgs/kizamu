import { constants as HttpStatus } from 'node:http2'
import type { FastifyInstance, FastifyReply, FastifyRequest } from 'fastify'
import { TimeRecordAlreadyEndedError, type TimeRecordOperations } from '../../application/timeRecordOperations.js'
import { TimeRecordNotFoundError } from '../../application/timeRecordRepository.js'
import type { TimeRecordOperationsFactory } from '../../application/timeRecordOperationsFactory.js'
import { getAuthenticatedUser, type IdTokenVerifier } from '../authentication/bearerAuthentication.js'
import { toTimeRecordResponse } from './timeRecordResponse.js'

export function registerTimeRecordEndpoints(app: FastifyInstance, timeRecords: TimeRecordOperationsFactory, verifier: IdTokenVerifier): void {
  async function withAuthenticatedRecords<TResult>(
    request: FastifyRequest, reply: FastifyReply, operation: (records: TimeRecordOperations) => TResult,
  ) {
    const user = await getAuthenticatedUser(request.headers.authorization, verifier)
    if (user === null) return reply.code(HttpStatus.HTTP_STATUS_UNAUTHORIZED).send()
    return operation(timeRecords.for(user))
  }

  app.register(async (sameOriginApp) => {
    sameOriginApp.addHook('preHandler', async (request, reply) => {
      if (request.headers['sec-fetch-site'] !== 'same-origin') return reply.code(HttpStatus.HTTP_STATUS_FORBIDDEN).send()
    })
    sameOriginApp.post('/api/time-records/start', (request, reply) =>
      withAuthenticatedRecords(request, reply, (operations) =>
        reply.code(HttpStatus.HTTP_STATUS_CREATED).send(toTimeRecordResponse(operations.start())),
      ),
    )
    sameOriginApp.post<{ Params: { id: string } }>('/api/time-records/:id/end', (request, reply) =>
      withAuthenticatedRecords(request, reply, (operations) => {
        try {
          return toTimeRecordResponse(operations.end(request.params.id))
        } catch (error) {
          if (error instanceof TimeRecordNotFoundError) return reply.code(HttpStatus.HTTP_STATUS_NOT_FOUND).send()
          if (error instanceof TimeRecordAlreadyEndedError) return reply.code(HttpStatus.HTTP_STATUS_CONFLICT).send()
          throw error
        }
      }),
    )
  })
  app.get('/api/time-records', (request, reply) =>
    withAuthenticatedRecords(request, reply, (operations) =>
      operations.getRecords().map(toTimeRecordResponse),
    ),
  )
}
