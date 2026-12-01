import { constants as HttpStatus } from 'node:http2'
import type { FastifyInstance, FastifyReply, FastifyRequest } from 'fastify'
import type { User } from 'kizamu-domain-typescript'
import { TimeRecordAlreadyEndedError, type TimeRecordOperations } from '../../application/timeRecordOperations.js'
import { TimeRecordNotFoundError } from '../../application/timeRecordRepository.js'
import type { TimeRecordOperationsFactory } from '../../application/timeRecordOperationsFactory.js'
import type { ProjectOperationsFactory } from '../../application/projectOperationsFactory.js'
import { getAuthenticatedUser, type IdTokenVerifier } from '../authentication/bearerAuthentication.js'
import { requireSameOrigin } from '../authentication/sameOrigin.js'
import { toTimeRecordResponse } from './timeRecordResponse.js'

/** 利用者認証・同一オリジン制約の下で作業記録APIを登録します。 */
export function registerTimeRecordEndpoints(app: FastifyInstance, timeRecords: TimeRecordOperationsFactory, projects: ProjectOperationsFactory, verifier: IdTokenVerifier): void {
  app.register(async (timeRecordApp) => {
    registerRecordList(timeRecordApp)
    timeRecordApp.register(registerRecordingOperations)
  }, { prefix: '/api/time-records' })

  /** 認証済み利用者本人の作業記録一覧APIを登録します。 */
  function registerRecordList(timeRecordApp: FastifyInstance) {
    timeRecordApp.get('/', { prefixTrailingSlash: 'no-slash' }, (request, reply) =>
      withAuthenticatedRecords(request, reply, (operations) =>
        operations.getRecords().map(toTimeRecordResponse),
      ),
    )
  }

  /** 同一オリジンを確認する作業記録の開始・終了APIを登録します。 */
  async function registerRecordingOperations(sameOriginApp: FastifyInstance) {
    sameOriginApp.addHook('preHandler', requireSameOrigin)
    sameOriginApp.post<{ Body?: { projectId?: string } }>('/start', (request, reply) =>
      withAuthenticatedRecords(request, reply, (operations, user) => {
        const projectId = request.body?.projectId
        const project = projectId === undefined
          ? undefined
          : projects.for(user).getProjects().find((candidate) => candidate.id === projectId)
        if (projectId !== undefined && project === undefined) throw new Error('指定されたプロジェクトが本人の登録一覧にありません。')
        const startedRecord = operations.start(project)
        return reply.code(HttpStatus.HTTP_STATUS_CREATED).send({
          ...toTimeRecordResponse(startedRecord),
          projectId: startedRecord.project?.id,
        })
      }),
    )
    sameOriginApp.post<{ Params: { id: string } }>('/:id/end', (request, reply) =>
      withAuthenticatedRecords(request, reply, (operations) => endRecord(operations, request.params.id, reply)),
    )
  }

  /** 認証済み利用者の記録操作をAPI処理へ渡します。 */
  async function withAuthenticatedRecords<TResult>(
    request: FastifyRequest, reply: FastifyReply, operation: (records: TimeRecordOperations, user: User) => TResult,
  ) {
    const user = await getAuthenticatedUser(request.headers.authorization, verifier)
    if (user === null) return reply.code(HttpStatus.HTTP_STATUS_UNAUTHORIZED).send()
    return operation(timeRecords.for(user), user)
  }
}

/** 記録を終了し、既知の失敗を対応するHTTP状態へ変換します。 */
function endRecord(operations: TimeRecordOperations, id: string, reply: FastifyReply) {
  try {
    return toTimeRecordResponse(operations.end(id))
  } catch (error) {
    if (error instanceof TimeRecordNotFoundError) return reply.code(HttpStatus.HTTP_STATUS_NOT_FOUND).send()
    if (error instanceof TimeRecordAlreadyEndedError) return reply.code(HttpStatus.HTTP_STATUS_CONFLICT).send()
    throw error
  }
}
