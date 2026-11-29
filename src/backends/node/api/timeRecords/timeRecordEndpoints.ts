import { constants as HttpStatus } from 'node:http2'
import type { FastifyInstance, FastifyReply, FastifyRequest } from 'fastify'
import { TimeRecordAlreadyEndedError, type TimeRecordOperations } from '../../application/timeRecordOperations.js'
import { TimeRecordNotFoundError } from '../../application/timeRecordRepository.js'
import type { TimeRecordOperationsFactory } from '../../application/timeRecordOperationsFactory.js'
import { getAuthenticatedUser, type IdTokenVerifier } from '../authentication/bearerAuthentication.js'
import { toTimeRecordResponse } from './timeRecordResponse.js'

export function registerTimeRecordEndpoints(app: FastifyInstance, timeRecords: TimeRecordOperationsFactory, verifier: IdTokenVerifier): void {
  app.register(async (timeRecordApp) => {
    registerRecordList(timeRecordApp)
    timeRecordApp.register(registerRecordingOperations)
  }, { prefix: '/api/time-records' })

  function registerRecordList(timeRecordApp: FastifyInstance) {
    timeRecordApp.get('/', { prefixTrailingSlash: 'no-slash' }, (request, reply) =>
      withAuthenticatedRecords(request, reply, (operations) =>
        operations.getRecords().map(toTimeRecordResponse),
      ),
    )
  }

  async function registerRecordingOperations(sameOriginApp: FastifyInstance) {
    sameOriginApp.addHook('preHandler', requireSameOrigin)
    sameOriginApp.post('/start', (request, reply) =>
      withAuthenticatedRecords(request, reply, (operations) =>
        reply.code(HttpStatus.HTTP_STATUS_CREATED).send(toTimeRecordResponse(operations.start())),
      ),
    )
    sameOriginApp.post<{ Params: { id: string } }>('/:id/end', (request, reply) =>
      withAuthenticatedRecords(request, reply, (operations) => endRecord(operations, request.params.id, reply)),
    )
  }

  async function withAuthenticatedRecords<TResult>(
    request: FastifyRequest, reply: FastifyReply, operation: (records: TimeRecordOperations) => TResult,
  ) {
    const user = await getAuthenticatedUser(request.headers.authorization, verifier)
    if (user === null) return reply.code(HttpStatus.HTTP_STATUS_UNAUTHORIZED).send()
    return operation(timeRecords.for(user))
  }
}

async function requireSameOrigin(request: FastifyRequest, reply: FastifyReply) {
  if (request.headers['sec-fetch-site'] !== 'same-origin') return reply.code(HttpStatus.HTTP_STATUS_FORBIDDEN).send()
}

function endRecord(operations: TimeRecordOperations, id: string, reply: FastifyReply) {
  try {
    return toTimeRecordResponse(operations.end(id))
  } catch (error) {
    if (error instanceof TimeRecordNotFoundError) return reply.code(HttpStatus.HTTP_STATUS_NOT_FOUND).send()
    if (error instanceof TimeRecordAlreadyEndedError) return reply.code(HttpStatus.HTTP_STATUS_CONFLICT).send()
    throw error
  }
}
