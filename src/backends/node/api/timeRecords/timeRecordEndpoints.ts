import { constants as HttpStatus } from 'node:http2'
import type { FastifyInstance, FastifyReply, FastifyRequest } from 'fastify'
import { TimeRecordAlreadyEndedError, type TimeRecordOperations } from '../../application/timeRecords/timeRecordOperations.js'
import { TimeRecordNotFoundError } from '../../application/timeRecords/timeRecordRepository.js'
import type { TimeRecordOperationsFactory } from '../../application/timeRecords/timeRecordOperationsFactory.js'
import { getAuthenticatedUser, type IdTokenVerifier } from '../authentication/bearerAuthentication.js'
import { requireSameOrigin } from '../authentication/sameOrigin.js'
import { toTimeRecordResponse } from './timeRecordResponse.js'

/**
 * 記録の一覧・開始・終了を利用者ごとに扱う経路を登録します。
 * @param app エンドポイントを登録する Fastify インスタンス。
 * @param timeRecords 認証した利用者に対応する記録操作を取得するファクトリー。
 * @param verifier Bearer トークンから利用者を特定する検証器。
 */
export function registerTimeRecordEndpoints(app: FastifyInstance, timeRecords: TimeRecordOperationsFactory, verifier: IdTokenVerifier): void {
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
      withAuthenticatedRecords(request, reply, (
        /** 認証した利用者の保存先に結び付いた記録操作。 */
        operations
      ) =>
        operations.getRecords().map(toTimeRecordResponse),
      ),
    )
  }

  /**
   * 記録を変更する経路に同一オリジンの検査を設定し、開始と終了を登録します。
   * @param sameOriginApp 同一オリジンの要求を受け付ける記録操作の登録先。
   */
  async function registerRecordingOperations(sameOriginApp: FastifyInstance) {
    sameOriginApp.addHook('preHandler', requireSameOrigin)
    sameOriginApp.post('/start', (
      /** クライアントから受け取った HTTP 要求。 */
      request,
      /** ハンドラーがステータスと応答本文を返すための Fastify の応答。 */
      reply
    ) =>
      withAuthenticatedRecords(request, reply, (
        /** 認証した利用者の保存先に結び付いた記録操作。 */
        operations
      ) =>
        reply.code(HttpStatus.HTTP_STATUS_CREATED).send(toTimeRecordResponse(operations.start())),
      ),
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
      withAuthenticatedRecords(request, reply,
        /** @param operations 認証した利用者の保存先に結び付いた記録操作。 */
        (operations) => endRecord(operations, request.params.id, reply)),
    )
  }

  /**
   * 本人の保存先に対して操作を実行し、認証できなければHTTP 401を返します。
   * @template TResult 認証が成功したときに各記録操作から返す結果の型。
   * @param request クライアントから受け取った HTTP 要求。
   * @param reply ハンドラーがステータスと応答本文を返すための Fastify の応答。
   * @param operation 本人確認が成功した後、その利用者の記録に対して実行する処理。
   */
  async function withAuthenticatedRecords<TResult>(
    request: FastifyRequest, reply: FastifyReply, operation: (/** 認証した利用者に対する記録操作。 */ records: TimeRecordOperations) => TResult,
  ) {
    /** 保存先を選ぶために Bearer トークンから特定した利用者。 */
    const user = await getAuthenticatedUser(request.headers.authorization, verifier)
    if (user === null) return reply.code(HttpStatus.HTTP_STATUS_UNAUTHORIZED).send()
    return operation(timeRecords.for(user))
  }
}

/**
 * 終了した記録を応答に変換します。対象がなければ 404、終了済みなら 409 を返します。
 * @param operations 認証した利用者の保存先に結び付いた記録操作。
 * @param id 時間記録を特定する識別子。
 * @param reply ハンドラーがステータスと応答本文を返すための Fastify の応答。
 */
function endRecord(operations: TimeRecordOperations, id: string, reply: FastifyReply) {
  try {
    return toTimeRecordResponse(operations.end(id))
  } catch (/** 不在・終了済みを HTTP 応答に対応付けるための例外。その他の例外は呼び出し元に伝えます。 */ error) {
    if (error instanceof TimeRecordNotFoundError) return reply.code(HttpStatus.HTTP_STATUS_NOT_FOUND).send()
    if (error instanceof TimeRecordAlreadyEndedError) return reply.code(HttpStatus.HTTP_STATUS_CONFLICT).send()
    throw error
  }
}
