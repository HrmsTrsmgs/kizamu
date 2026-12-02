import { constants as HttpStatus } from 'node:http2'
import type { FastifyInstance } from 'fastify'
import type { ProjectOperationsFactory } from '../../application/projects/projectOperationsFactory.js'
import { getAuthenticatedUser, type IdTokenVerifier } from '../authentication/bearerAuthentication.js'
import { requireSameOrigin } from '../authentication/sameOrigin.js'

/**
 * 認証した利用者のプロジェクト一覧と登録の経路を設定します。両方で同一オリジンの要求を受け付けます。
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
  ) => {
    /** 一覧の取得先を決める認証済みの利用者。特定できない場合は一覧を返しません。 */
    const user = await getAuthenticatedUser(request.headers.authorization, verifier)
    if (user === null) return reply.code(HttpStatus.HTTP_STATUS_UNAUTHORIZED).send()
    return reply.code(HttpStatus.HTTP_STATUS_OK).send(projects.for(user).getProjects())
  })

  app.post<{
    /** プロジェクト登録の要求本文。 */
    Body: {
      /** 登録するプロジェクトの表示名。 */
      name: string
    }
  }>('/api/projects', { preHandler: requireSameOrigin }, async (
    /** 認証ヘッダーを読み取る要求。本文に登録するプロジェクト名を含みます。 */
    request,
    /** 認証の成否に応じたステータスと結果を返す Fastify の応答。 */
    reply
  ) => {
    /** プロジェクトの登録先を決める利用者。認証に失敗すると登録を中止します。 */
    const user = await getAuthenticatedUser(request.headers.authorization, verifier)
    if (user === null) return reply.code(HttpStatus.HTTP_STATUS_UNAUTHORIZED).send()
    return reply.code(HttpStatus.HTTP_STATUS_CREATED).send(projects.for(user).register(request.body.name))
  })
}
