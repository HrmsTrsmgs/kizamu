import { constants as HttpStatus } from 'node:http2'
import type { FastifyInstance, FastifyReply } from 'fastify'
import type { ProjectOperationsFactory } from '../../application/projects/projectOperationsFactory.js'
import { TimeRecordAlreadyEndedError, TimeRecordAlreadyRecordingError, type TimeRecordOperations } from '../../application/timeRecords/timeRecordOperations.js'
import { TimeRecordNotFoundError } from '../../application/timeRecords/timeRecordRepository.js'
import type { TimeRecordOperationsFactory } from '../../application/timeRecords/timeRecordOperationsFactory.js'
import type { IdTokenVerifier } from '../authentication/bearerAuthentication.js'
import { withAuthenticatedUser } from '../authentication/withAuthenticatedUser.js'
import { requireSameOrigin } from '../authentication/sameOrigin.js'
import { toTimeRecordListResponse, toTimeRecordResponse } from './timeRecordResponse.js'

/**
 * 記録の一覧・開始・終了を利用者ごとに扱う経路を登録します。
 * @param app エンドポイントを登録する Fastify インスタンス。
 * @param timeRecords 認証した利用者に対応する記録操作を取得するファクトリー。
 * @param projects 認証した利用者のプロジェクト操作を取得するファクトリー。
 * @param verifier Bearer トークンから利用者を特定する検証器。
 */
export function registerTimeRecordEndpoints(app: FastifyInstance, timeRecords: TimeRecordOperationsFactory, projects: ProjectOperationsFactory, verifier: IdTokenVerifier): void {
  app.register(async (
    /** 時間記録 API のプレフィックスを引き継ぐ Fastify インスタンス。 */
    timeRecordApp
  ) => {
    registerRecordList(timeRecordApp)
    timeRecordApp.register(registerRecordingOperations)
  }, {
    /** 配下の記録 API に共通する URL の先頭部分。 */
    prefix: '/api/time-records'
  })

  /**
   * 末尾にスラッシュを付けない一覧経路を登録します。
   * @param timeRecordApp 時間記録 API のプレフィックスを引き継ぐ Fastify インスタンス。
   */
  function registerRecordList(timeRecordApp: FastifyInstance) {
    timeRecordApp.get('/', { prefixTrailingSlash: 'no-slash' }, (
      /** クライアントから受け取った HTTP 要求。 */
      request,
      /** ハンドラーがステータスと応答本文を返すための Fastify の応答。 */
      reply
    ) =>
      withAuthenticatedUser(request.headers.authorization, reply, verifier,
        /** @param user 一覧の取得先を決める認証済みの利用者。 */
        async user => (await timeRecords.for(user).getRecords()).map(toTimeRecordListResponse)),
    )
  }

  /**
   * 記録を変更する経路に同一オリジンの検査を設定し、開始と終了を登録します。
   * @param sameOriginApp 同一オリジンの要求を受け付ける記録操作の登録先。
   */
  async function registerRecordingOperations(sameOriginApp: FastifyInstance) {
    sameOriginApp.addHook('preHandler', requireSameOrigin)
    sameOriginApp.post<{ Body?: { projectId?: string } }>('/start', (
      /** クライアントから受け取った HTTP 要求。 */
      request,
      /** ハンドラーがステータスと応答本文を返すための Fastify の応答。 */
      reply
    ) =>
      withAuthenticatedUser(request.headers.authorization, reply, verifier,
        /** @param user 記録とプロジェクトの保存先を決める認証済みの利用者。 */
        async user => {
          /** 要求本文で指定された記録先。 */
          const projectId = request.body?.projectId
          /** 本人の保存先で識別子が一致したプロジェクト。 */
          const project = projectId === undefined
            ? undefined
            : (await projects.for(user).getProjects()).find(candidate => candidate.id === projectId)
          if (projectId !== undefined && project === undefined) return reply.code(HttpStatus.HTTP_STATUS_NOT_FOUND).send()
          /** 指定された所属を含めて保存した記録。 */
          let startedRecord
          try {
            startedRecord = await timeRecords.for(user).start(project)
          } catch (/** 同じプロジェクトの記録が進行中の場合だけ HTTP 応答に対応付けます。 */ error) {
            if (error instanceof TimeRecordAlreadyRecordingError) return reply.code(HttpStatus.HTTP_STATUS_CONFLICT).send()
            throw error
          }
          return reply.code(HttpStatus.HTTP_STATUS_CREATED).send({
            ...toTimeRecordResponse(startedRecord),
            projectId: startedRecord.project?.id,
          })
        }),
    )
    sameOriginApp.post<{
      /** 終了対象をURLから読み取るための経路パラメーター。 */
      Params: {
        /** 終了する作業記録の識別子。 */
        id: string
      }
    }>('/:id/end', (
      /** クライアントから受け取った HTTP 要求。 */
      request,
      /** ハンドラーがステータスと応答本文を返すための Fastify の応答。 */
      reply
    ) =>
      withAuthenticatedUser(request.headers.authorization, reply, verifier,
        /** @param user 終了する記録の保存先を決める認証済みの利用者。 */
        user => endRecord(timeRecords.for(user), request.params.id, reply)),
    )
  }
}

/**
 * 終了した記録を応答に変換します。対象がなければ 404、終了済みなら 409 を返します。
 * @param operations 認証した利用者の保存先に結び付いた記録操作。
 * @param id 時間記録を特定する識別子。
 * @param reply ハンドラーがステータスと応答本文を返すための Fastify の応答。
 */
async function endRecord(operations: TimeRecordOperations, id: string, reply: FastifyReply) {
  try {
    return toTimeRecordResponse(await operations.end(id))
  } catch (/** 不在・終了済みを HTTP 応答に対応付けるための例外。その他の例外は呼び出し元に伝えます。 */ error) {
    if (error instanceof TimeRecordNotFoundError) return reply.code(HttpStatus.HTTP_STATUS_NOT_FOUND).send()
    if (error instanceof TimeRecordAlreadyEndedError) return reply.code(HttpStatus.HTTP_STATUS_CONFLICT).send()
    throw error
  }
}
