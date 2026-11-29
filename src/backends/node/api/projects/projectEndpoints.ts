import { constants as HttpStatus } from 'node:http2'
import type { FastifyInstance } from 'fastify'
import type { ProjectOperationsFactory } from '../../application/projectOperationsFactory.js'
import { getAuthenticatedUser, type IdTokenVerifier } from '../authentication/bearerAuthentication.js'
import { requireSameOrigin } from '../authentication/sameOrigin.js'

export function registerProjectEndpoints(app: FastifyInstance, projects: ProjectOperationsFactory, verifier: IdTokenVerifier): void {
  app.post<{ Body: { name: string } }>('/api/projects', { preHandler: requireSameOrigin }, async (request, reply) => {
    const user = await getAuthenticatedUser(request.headers.authorization, verifier)
    if (user === null) return reply.code(HttpStatus.HTTP_STATUS_UNAUTHORIZED).send()
    return reply.code(HttpStatus.HTTP_STATUS_CREATED).send(projects.for(user).register(request.body.name))
  })
}
