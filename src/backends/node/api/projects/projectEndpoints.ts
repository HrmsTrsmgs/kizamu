import type { ProjectRegistrationRequest } from 'kizamu-api-typescript'
import { constants as HttpStatus } from 'node:http2'
import type { FastifyInstance } from 'fastify'
import type { ProjectOperationsFactory } from '../../application/projects/projectOperationsFactory.js'
import type { IdTokenVerifier } from '../authentication/bearerAuthentication.js'
import { withAuthenticatedUser } from '../authentication/withAuthenticatedUser.js'
import { requireSameOrigin } from '../authentication/sameOrigin.js'
import { toProjectResponse } from './projectResponse.js'

/**
 * 認証した利用者のプロジェクトの一覧取得・登録・名前変更の経路を設定します。各経路で同一オリジンの要求を受け付けます。
 * @param app エンドポイントを登録する Fastify インスタンス。
 * @param projects 認証した利用者に対応するプロジェクト操作を取得するファクトリー。
 * @param verifier Bearer トークンから利用者を特定する検証器。
 */
export function registerProjectEndpoints(app: FastifyInstance, projects: ProjectOperationsFactory, verifier: IdTokenVerifier): void {
  app.get('/api/projects', { preHandler: requireSameOrigin }, async (
    /** 認証ヘッダーを読み取る要求。 */
    request,
    /** 認証の成否に応じたステータスと結果を返す Fastify の応答。 */
    reply
  ) =>
    withAuthenticatedUser(request.headers.authorization, reply, verifier,
      /** @param user 一覧の取得先を決める認証済みの利用者。 */
      user => reply.code(HttpStatus.HTTP_STATUS_OK).send(projects.for(user).getProjects().map(toProjectResponse))),
  )

  app.post<{
    /** プロジェクト登録の要求本文。 */
    Body: ProjectRegistrationRequest
  }>('/api/projects', { preHandler: requireSameOrigin }, async (
    /** 認証ヘッダーを読み取る要求。本文に登録するプロジェクト名を含みます。 */
    request,
    /** 認証の成否に応じたステータスと結果を返す Fastify の応答。 */
    reply
  ) =>
    withAuthenticatedUser(request.headers.authorization, reply, verifier,
      /** @param user プロジェクトの登録先を決める認証済みの利用者。 */
      user => reply.code(HttpStatus.HTTP_STATUS_CREATED).send(toProjectResponse(projects.for(user).register(request.body.name)))),
  )

  app.patch<{
    /** 名前を変更する保存済みプロジェクトの識別子。 */
    Params: { id: string },
    /** 変更後のプロジェクト名。 */
    Body: ProjectRegistrationRequest
  }>('/api/projects/:id', { preHandler: requireSameOrigin }, async (
    /** 名前を変更するプロジェクトの識別子と変更後の名前を含む要求。 */
    request,
    /** 認証後の操作結果に応じてHTTPステータスを返す応答。 */
    reply
  ) =>
    withAuthenticatedUser(request.headers.authorization, reply, verifier, /** @param user 保存先を決める認証済み利用者。 */ user => {
      const wasRenamed = projects.for(user).rename(request.params.id, request.body.name)
      if (!wasRenamed) return reply.code(HttpStatus.HTTP_STATUS_NOT_FOUND).send()
      return reply.code(HttpStatus.HTTP_STATUS_NO_CONTENT).send()
    }),
  )
}
